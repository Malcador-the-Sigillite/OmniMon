using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OmniMon.Model;

namespace OmniMon.Logik.Threading
{
	/// <summary>
	/// Creates and controls runnable monitor tasks for configured targets.
	/// </summary>
	internal class ThreadScheduler
	{
		private List<BaseRunnable> tasks = new List<BaseRunnable>();
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(ThreadScheduler));

		/// <summary>
		/// Builds a scheduler for all monitored servers.
		/// </summary>
		/// <param name="targets">Configured monitor targets.</param>
		public ThreadScheduler(List<Server> targets)
		{
			try
			{
				foreach (Server t in targets)
				{
					BaseRunnable task = this.GetRunnable(t)!;
					this.tasks.Add(task);
				}
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while initializing ThreadScheduler: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Starts all configured monitor runnables and waits for completion.
		/// </summary>
		/// <exception cref="AggregateException">Thrown when one or more runnables fail to start.</exception>
		public async Task StartThreadsAsync()
		{
			try
			{
				var taskList = new List<Task>();
				var startupErrors = new List<Exception>();

				foreach (BaseRunnable br in tasks)
				{
					try
					{
						taskList.Add(br.Run());
					}
					catch (Exception ex)
					{
						log.Error($"An error occurred while starting thread for {br.target.Host}:{br.target.Port}: {ex.Message}", ex);
						startupErrors.Add(ex);
					}
				}

				if (startupErrors.Count > 0)
				{
					throw new AggregateException("One or more monitor threads failed to start.", startupErrors);
				}

				await Task.WhenAll(taskList);
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while starting threads: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Requests cooperative stop for all running monitor runnables.
		/// </summary>
		public void StopThreads()
		{
			try
			{
				foreach (BaseRunnable br in tasks)
				{
					br.Stop();
				}
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while stopping threads: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Creates a runnable implementation for the given protocol.
		/// </summary>
		/// <param name="s">Target server configuration.</param>
		/// <returns>Runnable implementation, or null for unsupported protocols.</returns>
		public BaseRunnable? GetRunnable(Server s)
		{
			try
			{
				switch (s.Protokoll)
				{
					case Protokoll.HTTP:
						return new HTTPClientThread(s);
					case Protokoll.TCP:
						return new TCPClientThread(s);
					case Protokoll.SMB:
						return new SMBClientThread(s);
					case Protokoll.ICMP:
						return new ICMPClientThread(s);
					default:
						return null;
				}
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while getting runnable: {ex.Message}", ex);
				throw;
			}
		}
	}
}
