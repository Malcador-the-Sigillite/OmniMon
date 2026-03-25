using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OmniMon.Model;

namespace OmniMon.Logik.Threading
{
	/// <summary>
	/// Performs periodic SMB share availability checks for a target UNC path.
	/// </summary>
	internal class SMBClientThread : BaseRunnable
	{
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(SMBClientThread));

		// PInvoke declarations for network credential management
		[DllImport("mpr.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern int WNetAddConnection2(NetResource netResource, string? password, string? username, int flags);

		[DllImport("mpr.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern int WNetCancelConnection2(string name, int flags, bool force);

		[StructLayout(LayoutKind.Sequential)]
		private struct NetResource
		{
			public int dwScope;
			public int dwType;
			public int dwDisplayType;
			public int dwUsage;
			[MarshalAs(UnmanagedType.LPWStr)]
			public string lpLocalName;
			[MarshalAs(UnmanagedType.LPWStr)]
			public string lpRemoteName;
			[MarshalAs(UnmanagedType.LPWStr)]
			public string lpComment;
			[MarshalAs(UnmanagedType.LPWStr)]
			public string lpProvider;
		}

		private const int RESOURCETYPE_DISK = 1;
		private const int CONNECT_UPDATE_PROFILE = 1;

		/// <summary>
		/// Creates an SMB monitor runnable for the provided target.
		/// </summary>
		/// <param name="target">SMB target configuration.</param>
		public SMBClientThread(Server target) : base(target)
		{}

		/// <summary>
		/// Executes one-shot or periodic SMB checks until cancellation is requested.
		/// </summary>
		/// <param name="runOnce">If true, executes exactly one check.</param>
		public override async Task Run(bool runOnce = false)
		{
			try
			{
				do
				{
					bool result = await IsSmbShareAvailableAsync(this.target.Host, 10000, _cts.Token);
					this._cache.AddOrUpdate(this.target, result);
					log.Debug($"SMB Check on {this.target.Host} - {(result ? "1" : "0")}");

					if (runOnce)
					{
						break;
					}

					await Task.Delay(this.target.Intervall, _cts.Token);
				} while (!_cts.Token.IsCancellationRequested);
			}
			catch (OperationCanceledException)
			{
				log.Debug($"SMB Check on {this.target.Host} cancelled");
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while running SMB client thread: {ex.Message}", ex);
			}
		}

		/// <summary>
		/// Verifies that the SMB share can be reached within the given timeout.
		/// </summary>
		/// <param name="smbPath">UNC path in the format \\host\share.</param>
		/// <param name="timeoutMilliseconds">Maximum check duration in milliseconds.</param>
		/// <param name="ct">External cancellation token.</param>
		/// <returns>True when the share exists and is reachable; otherwise false.</returns>
		private async Task<bool> IsSmbShareAvailableAsync(string smbPath, int timeoutMilliseconds = 10000, CancellationToken ct = default)
		{
			bool mountedWithCredentials = false;

			try
			{
				if (!IsValidUncPath(smbPath))
				{
					log.Warn($"Invalid UNC path format: {smbPath}. Expected format: \\\\host\\share");
					return false;
				}

				if (!String.IsNullOrEmpty(this.target.SmbUsername) && !String.IsNullOrEmpty(this.target.SmbPassword))
				{
					mountedWithCredentials = await MountSmbShareAsync(smbPath);
					if (!mountedWithCredentials)
					{
						return false;
					}
				}

				using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
				{
					cts.CancelAfter(timeoutMilliseconds);

					bool result = await Task.Run(() =>
					{
						try
						{
							return Directory.Exists(smbPath);
						}
						catch (UnauthorizedAccessException)
						{
							log.Warn($"Access denied to SMB share: {smbPath}");
							return false;
						}
						catch (System.IO.PathTooLongException)
						{
							log.Warn($"SMB path too long: {smbPath}");
							return false;
						}
					}, cts.Token);

					return result;
				}
			}
			catch (OperationCanceledException)
			{
				log.Debug($"SMB share check timeout for {smbPath}");
				return false;
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while checking SMB share availability: {ex.Message}", ex);
				return false;
			}
			finally
			{
				// Ensure temporary credential mapping is removed on every exit path.
				if (mountedWithCredentials)
				{
					await UnmountSmbShareAsync(smbPath);
				}
			}
		}

		/// <summary>
		/// Mounts the SMB share with configured credentials.
		/// </summary>
		/// <param name="smbPath">UNC path to mount.</param>
		/// <returns>True when mount succeeded, otherwise false.</returns>
		private Task<bool> MountSmbShareAsync(string smbPath)
		{
			return Task.Run(() =>
			{
				try
				{
					NetResource netResource = new NetResource
					{
						dwScope = 2,  // RESOURCE_GLOBALNET
						dwType = RESOURCETYPE_DISK,
						dwDisplayType = 3,  // RESOURCEDISPLAYTYPE_SHARE
						dwUsage = 1,  // RESOURCEUSAGE_CONNECTABLE
						lpRemoteName = smbPath
					};

					int result = WNetAddConnection2(netResource, this.target.SmbPassword, this.target.SmbUsername, CONNECT_UPDATE_PROFILE);
					if (result != 0)
					{
						log.Warn($"WNetAddConnection2 returned error code {result} for {smbPath}");
						return false;
					}

					return true;
				}
				catch (Exception ex)
				{
					log.Warn($"Error mounting SMB share {smbPath}: {ex.Message}");
					return false;
				}
			});
		}

		/// <summary>
		/// Unmounts a previously mounted SMB share.
		/// </summary>
		/// <param name="smbPath">UNC path to unmount.</param>
		private Task UnmountSmbShareAsync(string smbPath)
		{
			return Task.Run(() =>
			{
				try
				{
					WNetCancelConnection2(smbPath, 0, true);
				}
				catch (Exception ex)
				{
					log.Debug($"Error unmounting SMB share {smbPath}: {ex.Message}");
				}
			});
		}

		/// <summary>
		/// Validates UNC path syntax for SMB checks.
		/// </summary>
		/// <param name="path">Candidate SMB path.</param>
		/// <returns>True for syntactically valid UNC paths (\\host\share).</returns>
		private bool IsValidUncPath(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return false;
			}

			if (!path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			string[] segments = path.Trim('\\').Split('\\', StringSplitOptions.RemoveEmptyEntries);
			return segments.Length >= 2;
		}
	}
}
