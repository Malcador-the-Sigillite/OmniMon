using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using OmniMon.Model;

namespace OmniMon.Logik.Threading
{
	/// <summary>
	/// Überprüft periodisch oder einmalig, ob ein HTTP-Port auf einem Host erreichbar ist.
	/// Verbindet sich auf TCP-Ebene zum HTTP/HTTPS-Port mit konfigurierbarem Timeout und Cancellation-Token-Unterstützung.
	/// Speichert die Ergebnisse im gemeinsamen Cache ab.
	/// </summary>
	internal class HTTPClientThread : BaseRunnable
	{
		/// <summary>Logger für Debug- und Fehlermeldungen dieser Klasse.</summary>
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(HTTPClientThread));

		/// <summary>Initialisiert einen neuen HTTP-Check-Thread für den übergebenen Server.</summary>
		/// <param name="target">Der zu überwachende Server mit Host, Port und Intervall.</param>
		public HTTPClientThread(Server target) : base(target)
		{
		}

		/// <summary>
		/// Führt HTTP-Port-Checks periodisch oder einmalig durch und speichert die Ergebnisse im Cache.
		/// </summary>
		/// <param name="runOnce">Wenn true, wird nur einmal geprüft und die Methode beendet; 
		/// wenn false, läuft eine Endlosschleife mit Intervallen bis Cancellation erfolgt.</param>
		public override async Task Run(bool runOnce = false)
		{
			try
			{
				do
				{
					// HTTP-Port-Verbindung mit Timeout versuchen
					bool result = await IsPortOpenHttpAsync(this.target.Host, this.target.Port, 1000, _cts.Token);
					// Ergebnis (true/false) im Cache speichern für Prometheus/API-Abfragen
					this._cache.AddOrUpdate(this.target, result);
					log.Debug($"HTTP Check on {this.target.Host}:{this.target.Port} - {(result ? "1" : "0")}");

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
				log.Debug($"HTTP Check on {this.target.Host}:{this.target.Port} cancelled");
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while running HTTP client thread: {ex.Message}", ex);
			}
		}

		/// <summary>
		/// Versucht, eine TCP-Verbindung zu einem HTTP/HTTPS-Port herzustellen, um zu testen, ob der Port erreichbar ist.
		/// Testet nur die TCP-Verbindung, nicht das HTTP-Protokoll selbst (kein GET-Request).
		/// </summary>
		/// <param name="host">Der Hostname oder die IP-Adresse des Ziel-Hosts.</param>
		/// <param name="port">Der zu testende HTTP/HTTPS-Port.</param>
		/// <param name="timeoutMilliseconds">Das Timeout in Millisekunden für die Verbindung (Standard: 1000ms).</param>
		/// <param name="ct">Ein Cancellation-Token zur Unterbrechung des Vorgangs.</param>
		/// <returns>True, wenn die TCP-Verbindung erfolgreich hergestellt wurde; ansonsten false.</returns>
		private async Task<bool> IsPortOpenHttpAsync(string host, int port, int timeoutMilliseconds = 1000, CancellationToken ct = default)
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
				// Timeout oder Cancellation: HTTP-Port als nicht erreichbar markieren
				log.Debug($"HTTP port check timeout for {host}:{port}");
				return false;
			}
			catch (Exception ex)
			{
				// Netzwerkfehler (unreachable, refused, etc.): HTTP-Port nicht erreichbar
				log.Error($"An error occurred while checking if HTTP port is open: {ex.Message}", ex);
				return false;
			}
		}
	}
}
