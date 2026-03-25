using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OmniMon.Model;
using OmniMon.Logik.Parser;
using OmniMon.Logik.Threading;
using EmbedIO;
using EmbedIO.WebApi;
using System.Formats.Asn1;

namespace OmniMon.Logik

{
	/// <summary>
	/// Koordiniert das Laden der Konfiguration, die Zielpruefungen und optional den Web-API-Betrieb.
	/// </summary>
	internal class Orchestrator
	{
		private readonly Model.Options optionen;
		private ConfigHandler configHandler;

		/// <summary>
		/// Initialisiert den Orchestrator mit den uebergebenen Kommandozeilenoptionen.
		/// </summary>
		/// <param name="opts">Optionen, die das Laufzeitverhalten steuern.</param>
		public Orchestrator(Model.Options opts)
		{
			this.optionen = opts;
			this.configHandler = new ConfigHandler();
		}

		/// <summary>
		/// Startet OmniMon entweder als einmaligen CLI-Lauf oder im dauerhaften Servermodus.
		/// </summary>
		public async Task Run()
		{

			Model.Options opts = this.optionen;

			// Bei --explain-config nur die Feldbeschreibung ausgeben.
			if (opts.ExplainConfig)
			{
				this.printJSONDescription();
			}
			else
			{
				// Konfiguration aus CLI-Parametern oder Konfigurationsdatei laden.
				bool isManualConfig = !String.IsNullOrEmpty(this.optionen.Host) && opts.Port != null && !String.IsNullOrEmpty(opts.Protokoll);
				if (isManualConfig)
				{
					// Nutze Werte direkt aus den CLI-Parametern.
					configHandler = new ConfigHandler(opts.Host, (int)opts.Port!, opts.Protokoll);
				}
				else
				{

					if (String.IsNullOrEmpty(opts.ConfigPath))
					{
						// Suche Standardpfad: Umgebungsvariable HOST_CHECKER_CONFIG, sonst config.json neben der EXE.
						configHandler = new ConfigHandler();
					}
					else
					{
						// Nutze explizit uebergebenen Pfad zur Konfigurationsdatei.
						configHandler = new ConfigHandler(opts.ConfigPath);
					}
				}

				// Parser anhand des Ausgabeformats waehlen (Standard: Prometheus).
				if (!String.IsNullOrEmpty(opts.Output))
				{
					switch (opts.Output.ToLower())
					{
						case "cli":
							configHandler.Parser = new CLIParser();
							break;
						case "prometheus":
							configHandler.Parser = new PrometheusParser();
							break;
						case "html":
							configHandler.Parser = new HTMLParser();
							break;
						default:
							configHandler.Parser = new PrometheusParser();
							break;
					}
				}
				else
				{
					configHandler.Parser = new PrometheusParser();
				}


				// Entweder Servermodus starten oder einmalig pruefen und Ausgabe erzeugen.
				if (opts.Server)
				{
					await this.RunServer();
				}
				else
				{
					await this.RunOnce();
					Console.WriteLine(configHandler.Parser.Parse());
					Console.ReadLine();
				}
			}
		}

		/// <summary>
		/// Gibt eine Beispielkonfiguration und Feldbeschreibungen in der Konsole aus.
		/// </summary>
		private void printJSONDescription()
		{
			Console.ForegroundColor = ConsoleColor.Blue;
			Console.WriteLine("Beispiel Aufbau:");
			Console.ForegroundColor = ConsoleColor.Yellow;
			Console.WriteLine("{");
			Console.WriteLine("  \"MonitoredServers\": [");
			Console.WriteLine("    {");
			Console.WriteLine("      \"Host\": \"www.sample1.com");
			Console.WriteLine("      \"Port\": 40,");
			Console.WriteLine("      \"Protokoll\": \"HTTP\",");
			Console.WriteLine("      \"Intervall\": 60,");
			Console.WriteLine("      \"System\": \"Beispielsystem\",");
			Console.WriteLine("      \"Bemerkung\": \"\",");
			Console.WriteLine("      \"Umgebung\": \"Dev\",");
			Console.WriteLine("      \"Typ\": \"Webseite\"");
			Console.WriteLine("    },");
			Console.WriteLine("    {...}");
			Console.WriteLine("  ],");
			Console.WriteLine("  \"ApplicationServer\": {");
			Console.WriteLine("    \"Host\": \"localhost\",");
			Console.WriteLine("    \"Port\": 8080");
			Console.WriteLine("  }");
			Console.WriteLine("}");
			Console.WriteLine();

			Console.ForegroundColor = ConsoleColor.Blue;
			Console.WriteLine("Erklärung der Felder:");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tHost: ");
			Console.ResetColor();
			Console.WriteLine("Hostname des Ziels");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tPort: ");
			Console.ResetColor();
			Console.WriteLine("Zu prüfender Port");
			Console.WriteLine("\t\t- Default Ports:");
			Console.WriteLine("\t\t--> 80 : HTTP");
			Console.WriteLine("\t\t--> 443 : HTTPS");
			Console.WriteLine("\t\t--> 445 : SMB");
			Console.WriteLine("\t\t--> 1433 : MSSQL Server");
			Console.WriteLine("\t\t--> 3389: RDP");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tProtokoll: ");
			Console.ResetColor();
			Console.WriteLine("Zu testendes Protokoll");
			Console.WriteLine("\t\t- Optionen:");
			Console.WriteLine("\t\t--> HTTP (default)");
			Console.WriteLine("\t\t--> TCP");
			Console.WriteLine("\t\t--> ICMP");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tIntervall: ");
			Console.ForegroundColor = ConsoleColor.DarkYellow;
			Console.Write("[Optional] ");
			Console.ResetColor();
			Console.WriteLine("Sekunden zwischen den Prüfungen");
			Console.Write("\t\t- Wird nur genutzt wenn mit ");
			Console.ForegroundColor = ConsoleColor.Cyan;
			Console.Write("-s");
			Console.ResetColor();
			Console.Write(" oder ");
			Console.ForegroundColor = ConsoleColor.Cyan;
			Console.Write("--server");
			Console.ResetColor();
			Console.WriteLine(" gestartet wurde");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tSystem:    ");
			Console.ForegroundColor = ConsoleColor.DarkYellow;
			Console.Write("[Optional] ");
			Console.ResetColor();
			Console.WriteLine("System, zu dem der Server gehört");
			Console.WriteLine("\t\t-Bspw. AdGuard oder Jellyfin");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tBemerkung: ");
			Console.ForegroundColor = ConsoleColor.DarkYellow;
			Console.Write("[Optional] ");
			Console.ResetColor();
			Console.WriteLine("Zusätzliche Informationen oder Bemerkungen");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tUmgebung:  ");
			Console.ForegroundColor = ConsoleColor.DarkYellow;
			Console.Write("[Optional] ");
			Console.ResetColor();
			Console.WriteLine("Die Umgebung, in der der Server betrieben wird");
			Console.WriteLine("\t\t-Dev, Test, Int, Prod");


			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tTyp:       ");
			Console.ForegroundColor = ConsoleColor.DarkYellow;
			Console.Write("[Optional] ");
			Console.ResetColor();
			Console.WriteLine("Typ oder Verwendungszweck des Servers");
			Console.WriteLine("\t\t-Bspw. Website, Datenbank, ...");


			Console.WriteLine();
			Console.ForegroundColor = ConsoleColor.Blue;
			Console.WriteLine("\tApplicationServer: ");
			Console.ResetColor();
			Console.WriteLine("\t\t- Server der Anwendung z.B. Prometheus");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tHost: ");
			Console.ResetColor();
			Console.WriteLine("Hostname des Anwendungsservers");

			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write("\tPort: ");
			Console.ResetColor();
			Console.WriteLine("Port des Anwendungsservers");
		}

		/// <summary>
		/// Fuehrt alle konfigurierten Pruefungen einmal aus und schreibt die Ergebnisse in den Cache.
		/// </summary>
		public async Task RunOnce()
		{
			foreach (Server entry in configHandler.Servers)
			{
				try
				{
					BaseRunnable runnable;
					switch (entry.Protokoll)
					{
						case Protokoll.TCP:
							runnable = new TCPClientThread(entry);
							break;
						case Protokoll.HTTP:
							runnable = new HTTPClientThread(entry);
							break;
						case Protokoll.ICMP:
							runnable = new ICMPClientThread(entry);
							break;
						case Protokoll.SMB:
							runnable = new SMBClientThread(entry);
							break;
						default:
							Logger.Warn($"Unsupported protocol '{entry.Protokoll}' for {entry.Host}, skipping.");
							//runnable = null;
							continue;

					}

					await runnable.Run(true);
				}
				catch (Exception ex)
				{
					Logger.Error($"Error running check for {entry.Host}: {ex.Message}", ex);
					continue;
				}
			}
		}

		/// <summary>
		/// Startet Monitoring-Threads und die Web-API bis eine Beendigung angefordert wird.
		/// </summary>
		public async Task RunServer()
		{
			ThreadScheduler ts = new ThreadScheduler(configHandler.Servers);

			try
			{
				Task schedulerTask = ts.StartThreadsAsync();
				Task webServerTask = this.runWebServer();

				Task completedTask = await Task.WhenAny(schedulerTask, webServerTask);
				if (completedTask == schedulerTask)
				{
					if (schedulerTask.IsFaulted && schedulerTask.Exception != null)
					{
						ts.StopThreads();
						throw schedulerTask.Exception.GetBaseException();
					}

					await webServerTask;
				}
				else
				{
					ts.StopThreads();
					await schedulerTask;
				}
			}
			catch (Exception ex)
			{
				Logger.Error($"Error in server run: {ex.Message}", ex);
				ts.StopThreads();
				throw;
			}
		}

		/// <summary>
		/// Startet den EmbedIO-Webserver und wartet bis Strg+C empfangen wird.
		/// </summary>
		private async Task runWebServer()
		{
			string url = $"http://{configHandler.appServer.Host}:{configHandler.appServer.Port}";
			if (!IsValidUrl(url))
			{
				Logger.Warn($"Invalid web server URL '{url}', falling back to http://localhost:8080/");
				url = "http://localhost:8080/";
			}

			var server = new WebServer(o => o
				.WithUrlPrefix(url)
				.WithMode(HttpListenerMode.EmbedIO));

			server
				.WithLocalSessionManager()
				.WithWebApi("/", m => m.WithController(() => new WebController(configHandler)));

			Task serverTask = server.RunAsync();
			Console.WriteLine($"Webserver läuft auf {url}");
			Console.WriteLine("Drücke Strg+C, um den Webserver zu beenden.");

			var shutdownSignal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			ConsoleCancelEventHandler? cancelHandler = null;
			cancelHandler = (_, eventArgs) =>
			{
				eventArgs.Cancel = true;
				shutdownSignal.TrySetResult(true);
			};

			Console.CancelKeyPress += cancelHandler;

			try
			{
				Task completedTask = await Task.WhenAny(serverTask, shutdownSignal.Task);
				if (completedTask == serverTask && serverTask.IsFaulted && serverTask.Exception != null)
				{
					throw serverTask.Exception.GetBaseException();
				}
			}
			finally
			{
				Console.CancelKeyPress -= cancelHandler;
				server.Dispose();
				try
				{
					await serverTask;
				}
				catch (ObjectDisposedException)
				{
					// Erwartet beim Herunterfahren nach dem Dispose des Servers.
				}
				catch (OperationCanceledException)
				{
					// Erwartet, wenn laufende Serveroperationen beim Herunterfahren abgebrochen werden.
				}
			}
		}

		/// <summary>
		/// Prueft, ob die angegebene URL als HTTP/HTTPS-Endpunkt verwendbar ist.
		/// </summary>
		/// <param name="url">Zu validierende URL.</param>
		/// <returns>True, wenn die URL absolut ist und HTTP oder HTTPS verwendet.</returns>
		private static bool IsValidUrl(string url)
		{
			return Uri.TryCreate(url, UriKind.Absolute, out Uri? uriResult) && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
		}
	}
}
