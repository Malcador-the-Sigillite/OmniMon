using System.Linq.Expressions;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using OmniMon.Model;

namespace OmniMon.Logik.Threading
{
	/// <summary>
	/// Überprüft periodisch oder einmalig, ob ein TCP-Port auf einem Host erreichbar ist.
	/// Verwendet asynchrone UDP-Verbindungen mit konfigurierbarem Timeout und Cancellation-Token-Unterstützung.
	/// Speichert die Ergebnisse im gemeinsamen Cache ab.
	/// </summary>
	internal class TCPClientThread : BaseRunnable
	{
		/// <summary>Logger für Debug- und Fehlermeldungen dieser Klasse.</summary>
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(TCPClientThread));

		/// <summary>Initialisiert einen neuen TCP-Check-Thread für den übergebenen Server.</summary>
		/// <param name="target">Der zu überwachende Server mit Host, Port und Intervall.</param>
		public TCPClientThread(Server target) : base(target)
		{
		}

		/// <summary>
		/// Führt TCP-Port-Checks periodisch oder einmalig durch und speichert die Ergebnisse im Cache.
		/// </summary>
		/// <param name="runOnce">Wenn true, wird nur einmal geprüft und die Methode beendet; 
		/// wenn false, läuft eine Endlosschleife mit Intervallen bis Cancellation erfolgt.</param>
		public override async Task Run(bool runOnce = false)
		{
			try
			{
				do
				{
					// TCP-Verbindung mit Timeout versuchen
					bool result = await IsPortOpenAsync(this.target.Host, this.target.Port, 1000, _cts.Token);
					// Ergebnis (true/false) im Cache speichern für Prometheus/API-Abfragen
					this._cache.AddOrUpdate(this.target, result);
					log.Debug($"TCP Check on {this.target.Host}:{this.target.Port} - {(result ? "1" : "0")}");

					if (runOnce)
					{
						break;
					}

					// Warten bis zur nächsten Prüfung (respektiert Cancellation)
					await Task.Delay(this.target.Intervall, _cts.Token);
				} while (!_cts.Token.IsCancellationRequested);
			}
			catch (OperationCanceledException)
			{
				// Expected wenn Stop() aufgerufen wird oder Timeout abläuft
				log.Debug($"TCP Check on {this.target.Host}:{this.target.Port} cancelled");
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while running TCP client thread: {ex.Message}", ex);
			}
		}

		/// <summary>
		/// Versucht, eine TCP-Verbindung zu einem Host und Port herzustellen, um zu testen, ob der Port offen ist.
		/// </summary>
		/// <param name="host">Der Hostname oder die IP-Adresse des Ziel-Hosts.</param>
		/// <param name="port">Der zu testende Port.</param>
		/// <param name="timeoutMilliseconds">Das Timeout in Millisekunden für die Verbindung (Standard: 1000ms).</param>
		/// <param name="ct">Ein Cancellation-Token zur Unterbrechung des Vorgangs.</param>
		/// <returns>True, wenn die Verbindung erfolgreich hergestellt wurde; ansonsten false.</returns>
		private async Task<bool> IsPortOpenAsync(string host, int port, int timeoutMilliseconds = 1000, CancellationToken ct = default)
		{
			try
			{
				using (var client = new TcpClient())
				using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
				{
					// Kombiniere übergebenes Token mit lokalem Timeout-Token
					cts.CancelAfter(timeoutMilliseconds);
					// Versuche Verbindung, bricht ab wenn Timeout oder Token cancelled wird
					await client.ConnectAsync(host, port, cts.Token);
					return client.Connected;
				}
			}
			catch (OperationCanceledException)
			{
				// Timeout oder Cancellation: Port als nicht erreichbar markieren
				log.Debug($"TCP port check timeout for {host}:{port}");
				return false;
			}
			catch (Exception ex)
			{
				// Netzwerkfehler (unreachable, refused, etc.): Port nicht erreichbar
				log.Error($"An error occurred while checking if port is open: {ex.Message}", ex);
				return false;
			}
		}
	}
}
