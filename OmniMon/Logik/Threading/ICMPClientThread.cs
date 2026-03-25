using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OmniMon.Model;

namespace OmniMon.Logik.Threading
{
	/// <summary>
	/// Performs periodic ICMP reachability checks for one target.
	/// </summary>
	internal class ICMPClientThread : BaseRunnable
	{
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(ICMPClientThread));

		/// <summary>
		/// Creates an ICMP monitor runnable for the provided target.
		/// </summary>
		/// <param name="target">ICMP target configuration.</param>
		public ICMPClientThread(Server target) : base(target)
		{
		}

		/// <summary>
		/// Executes one-shot or periodic ICMP checks until cancellation is requested.
		/// </summary>
		/// <param name="runOnce">If true, executes exactly one check.</param>
		public override async Task Run(bool runOnce = false)
		{
			try
			{
				do
				{
					bool result = await IsReachableAsync(this.target.Host, 5000, _cts.Token);
					this._cache.AddOrUpdate(this.target, result);
					log.Debug($"ICMP Check on {this.target.Host} - {(result ? "1" : "0")}");

					if (runOnce)
					{
						break;
					}

					await Task.Delay(this.target.Intervall, _cts.Token);
				} while (!_cts.Token.IsCancellationRequested);
			}
			catch (OperationCanceledException)
			{
				log.Debug($"ICMP Check on {this.target.Host} cancelled");
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while running ICMP client thread: {ex.Message}", ex);
			}
		}

		/// <summary>
		/// Checks ICMP reachability for a host with timeout and cooperative cancellation.
		/// </summary>
		/// <param name="host">Hostname or IP address to ping.</param>
		/// <param name="timeoutMilliseconds">Maximum time in milliseconds for one ping attempt.</param>
		/// <param name="ct">External cancellation token.</param>
		/// <returns>True when the host responds successfully; otherwise false.</returns>
		private async Task<bool> IsReachableAsync(string host, int timeoutMilliseconds = 5000, CancellationToken ct = default)
		{
			try
			{
				using (var ping = new Ping())
				using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
				{
					cts.CancelAfter(timeoutMilliseconds);
					PingReply reply = await ping.SendPingAsync(host, timeoutMilliseconds).WaitAsync(cts.Token);
					return reply.Status == IPStatus.Success;
				}
			}
			catch (OperationCanceledException)
			{
				log.Debug($"ICMP ping timeout for {host}");
				return false;
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while pinging {host}: {ex.Message}", ex);
				return false;
			}
		}
	}
}
