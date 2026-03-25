using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OmniMon.Model
{
	/// <summary>
	/// Beschreibt ein einzelnes Monitoring-Ziel aus CLI oder Konfigurationsdatei.
	/// </summary>
	public class Server
	{
		/// <summary>
		/// Hostname oder IP-Adresse des Zielsystems.
		/// </summary>
		public readonly string Host;
		/// <summary>
		/// Zielport fuer portbasierte Protokolle; bei ICMP immer 0.
		/// </summary>
		public readonly int Port;
		/// <summary>
		/// Gibt an, mit welchem Protokoll das Ziel geprueft wird.
		/// </summary>
		public readonly Protokoll Protokoll;
		/// <summary>
		/// Pruefintervall in Millisekunden.
		/// </summary>
		public readonly int Intervall;
		/// <summary>
		/// Fachliche Zuordnung des Zielsystems.
		/// </summary>
		public readonly string? System;
		/// <summary>
		/// Freitext fuer Hinweise zum Ziel.
		/// </summary>
		public readonly string? Bemerkung;
		/// <summary>
		/// Umgebung wie Produktion, Test oder Entwicklung.
		/// </summary>
		public readonly string? Umgebung;
		/// <summary>
		/// Typisierung des Zielsystems, zum Beispiel Dienst oder Host.
		/// </summary>
		public readonly string? Typ;
		/// <summary>
		/// Optionaler Benutzername fuer SMB-Pruefungen.
		/// </summary>
		public readonly string? SmbUsername;
		/// <summary>
		/// Optionales Kennwort fuer SMB-Pruefungen oder dessen aufgeloeste Umgebungsvariable.
		/// </summary>
		public readonly string? SmbPassword;

		/// <summary>
		/// Erstellt ein Ziel direkt aus einzelnen, bereits typisierten Parametern.
		/// </summary>
		/// <param name="host">Hostname oder IP-Adresse des Ziels.</param>
		/// <param name="port">Zielport; bei ICMP wird der Wert ignoriert.</param>
		/// <param name="protokoll">Zu verwendendes Pruefprotokoll.</param>
		/// <param name="intervall">Pruefintervall in Sekunden.</param>
		public Server(string host, int port, Protokoll protokoll = Protokoll.TCP, int intervall = 1)
		{
			this.Host = ValidateHost(host);
			this.Protokoll = protokoll;
			this.Port = NormalizePort(port, protokoll);
			this.Intervall = NormalizeIntervall(intervall);
			this.System = null;
			this.Bemerkung = null;
			this.Umgebung = null;
			this.Typ = null;
			this.SmbUsername = null;
			this.SmbPassword = null;
		}

		/// <summary>
		/// Erstellt ein Ziel aus Werten der JSON-Konfiguration und normalisiert optionale Angaben.
		/// </summary>
		/// <param name="host">Hostname oder IP-Adresse des Ziels.</param>
		/// <param name="port">Optionaler Zielport; bei ICMP nicht erforderlich.</param>
		/// <param name="protokoll">Protokollname aus der Konfiguration.</param>
		/// <param name="intervall">Pruefintervall in Sekunden.</param>
		/// <param name="system">Optionale fachliche Zuordnung.</param>
		/// <param name="bemerkung">Optionale Zusatzinformation.</param>
		/// <param name="umgebung">Optionale Umgebungsbezeichnung.</param>
		/// <param name="typ">Optionale Typbezeichnung.</param>
		/// <param name="smbUsername">Optionaler SMB-Benutzername.</param>
		/// <param name="smbPassword">Optionales SMB-Kennwort oder Name einer Umgebungsvariable.</param>
		[JsonConstructor]
		public Server(string host, int? port, string protokoll, int intervall = 1, string system = "", string bemerkung = "", string umgebung = "", string typ = "", string smbUsername = "", string smbPassword = "")
		{
			try
			{
				if (String.IsNullOrWhiteSpace(protokoll))
				{
					protokoll = "TCP";
				}

				if (!Enum.TryParse<Protokoll>(protokoll, true, out Protokoll parsedProtocol))
				{
					throw new ArgumentException($"Protokoll '{protokoll}' could not be parsed.", nameof(protokoll));
				}

				this.Host = ValidateHost(host);
				this.Protokoll = parsedProtocol;
				this.Port = NormalizePort(port ?? 0, parsedProtocol);
				this.Intervall = NormalizeIntervall(intervall);
				this.System = NormalizeOptionalValue(system);
				this.Bemerkung = bemerkung;
				this.Umgebung = umgebung;
				this.Typ = typ;
				this.SmbUsername = NormalizeOptionalValue(smbUsername);
				this.SmbPassword = ResolveSmbPassword(smbPassword);
			}
			catch (Exception ex)
			{
				Logger.Error($"Fehler beim Initialisieren des Servers mit Host '{host}', Port '{port}' und Protokoll '{protokoll}': {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Validiert und bereinigt den Hostwert.
		/// </summary>
		/// <param name="host">Hostwert aus CLI oder Konfiguration.</param>
		/// <returns>Getrimmter Hostname.</returns>
		private static string ValidateHost(string host)
		{
			if (string.IsNullOrWhiteSpace(host))
			{
				throw new ArgumentException("Host cannot be empty.", nameof(host));
			}

			return host.Trim();
		}

		/// <summary>
		/// Erzwingt protokollspezifische Regeln fuer den Port.
		/// </summary>
		/// <param name="port">Zu pruefender Portwert.</param>
		/// <param name="protokoll">Protokoll des Ziels.</param>
		/// <returns>Normalisierter Portwert.</returns>
		private static int NormalizePort(int port, Protokoll protokoll)
		{
			if (protokoll == Protokoll.ICMP)
			{
				return 0;
			}

			if (port < 1 || port > 65535)
			{
				throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 1 and 65535 for non-ICMP protocols.");
			}

			return port;
		}

		/// <summary>
		/// Wandelt das Intervall von Sekunden in Millisekunden um.
		/// </summary>
		/// <param name="intervall">Intervall in Sekunden.</param>
		/// <returns>Intervall in Millisekunden.</returns>
		private static int NormalizeIntervall(int intervall)
		{
			if (intervall < 1)
			{
				intervall = 1;
			}

			return intervall * 1000;
		}

		/// <summary>
		/// Wandelt leere optionale Texte in <c>null</c> um.
		/// </summary>
		/// <param name="value">Optionaler Textwert.</param>
		/// <returns>Getrimmter Text oder <c>null</c>.</returns>
		private static string? NormalizeOptionalValue(string value)
		{
			return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
		}

		/// <summary>
		/// Loest SMB-Kennwoerter aus Umgebungsvariablen auf, wenn ein Platzhalter uebergeben wurde.
		/// </summary>
		/// <param name="smbPassword">Konfiguriertes Kennwort oder Platzhaltername.</param>
		/// <returns>Aufgeloestes Kennwort oder <c>null</c>.</returns>
		private static string? ResolveSmbPassword(string smbPassword)
		{
			string? normalized = NormalizeOptionalValue(smbPassword);
			if (normalized == null)
			{
				return null;
			}

			if (!normalized.StartsWith("EnvVarName_", StringComparison.OrdinalIgnoreCase))
			{
				return normalized;
			}

			string? resolved = Environment.GetEnvironmentVariable(normalized);
			if (string.IsNullOrWhiteSpace(resolved))
			{
				Logger.Warn($"SMB password environment variable '{normalized}' is not set.");
			}

			return resolved;
		}
	}
}
