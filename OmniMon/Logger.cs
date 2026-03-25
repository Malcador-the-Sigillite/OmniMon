using log4net;
using System;

namespace OmniMon
{
	/// <summary>Statischer Wrapper für log4net-Logger mit Standard-Logging-Methoden.</summary>
	public static class Logger
	{
		/// <summary>Zentrale log4net-Instanz für diese Anwendung.</summary>
		private static readonly ILog log = LogManager.GetLogger(typeof(Logger));

		/// <summary>Protokolliert einen Fehler mit Exception.</summary>
		public static void Error(string message, Exception ex)
		{
			log.Error(message, ex);
		}

		/// <summary>Protokolliert eine Warnung.</summary>
		public static void Warn(string message)
		{
			log.Warn(message);
		}

		/// <summary>Protokolliert eine Informationsmeldung.</summary>
		public static void Info(string message)
		{
			log.Info(message);
		}

		/// <summary>Protokolliert eine Debug-Meldung.</summary>
		public static void Debug(string message)
		{
			log.Debug(message);
		}
	}
}
