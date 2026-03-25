using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.IO;
using OmniMon.Logik.Parser;
using OmniMon.Model;

namespace OmniMon.Logik
{
	/// <summary>
	/// Loads OmniMon configuration from CLI input or JSON files.
	/// </summary>
	internal class ConfigHandler
	{
		/// <summary>
		/// Environment variable used to override the config file location.
		/// </summary>
		public const string EnvVariableName = "HOST_CHECKER_CONFIG";
		public List<Server> Servers;
		public Server appServer;
		public IParser Parser;
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(ConfigHandler));

		/// <summary>
		/// Creates a config handler from a file path or auto-discovery.
		/// </summary>
		/// <param name="configPath">Optional explicit config file path.</param>
		public ConfigHandler(string configPath = "")
		{
			try
			{
				Config c;
				if (!String.IsNullOrEmpty(configPath))
				{
					c = this.loadConfig(configPath);
				}
				else
				{
					FileInfo fi = this.findConfig();
					c = this.loadConfig(fi);
				}

					this.Servers = c.MonitoredServers!;
					this.appServer = c.ApplicationServer!;

				this.Parser = new CLIParser();
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while initializing ConfigHandler: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Creates a one-target configuration from CLI values.
		/// </summary>
		/// <param name="host">Target host.</param>
		/// <param name="port">Target port.</param>
		/// <param name="protokoll">Target protocol.</param>
		public ConfigHandler(string host, int port, string protokoll)
		{
			try
			{
				this.Servers = new List<Server>();
				Server t = new Server(host, port, protokoll);
				this.Servers.Add(t);

				this.appServer = new Server("localhost", 8080);
				this.Parser = new CLIParser();
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while initializing ConfigHandler: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Resolves configuration file path from environment variable or current directory.
		/// </summary>
		/// <returns>Existing config file information.</returns>
		private FileInfo findConfig()
		{
			try
			{
				FileInfo? fi;
				string? variableValue = Environment.GetEnvironmentVariable(EnvVariableName);
				if (!String.IsNullOrEmpty(variableValue))
				{
					fi = new FileInfo(variableValue);
					if (fi.Exists)
					{
						return fi;
					}

					log.Warn($"Environment variable {EnvVariableName} points to missing file '{variableValue}'. Falling back to local config.json.");
				}

				string currentDirectory = Directory.GetCurrentDirectory();
				string configFilePath = Path.Combine(currentDirectory, "config.json");
				fi = new FileInfo(configFilePath);
				if (fi.Exists)
				{
					return fi;
				}

				throw new FileNotFoundException("Konfigurationsdatei konnte nicht gefunden werden.");
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while finding config file: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Loads configuration from an explicit file path.
		/// </summary>
		/// <param name="configFilePath">Path to the config JSON file.</param>
		/// <returns>Validated config object.</returns>
		private Config loadConfig(string configFilePath)
		{
			try
			{
				FileInfo configFile = new FileInfo(configFilePath);
				if (configFile.Exists)
				{
					return this.loadConfig(configFile);
				}
				else
				{
					throw new FileNotFoundException("Konfigurationsdatei nicht gefunden", configFilePath);
				}
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while loading config from file: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Loads configuration from file and validates required sections.
		/// </summary>
		/// <param name="configFilePath">Config file descriptor.</param>
		/// <returns>Validated config object.</returns>
		private Config loadConfig(FileInfo configFilePath)
		{
			try
			{
				if (configFilePath.Exists)
				{
					string jsonContent = File.ReadAllText(configFilePath.FullName);
					var jsonSettings = new JsonSerializerSettings();
					jsonSettings.Converters.Add(new StringEnumConverter());

					Config? config = JsonConvert.DeserializeObject<Config>(jsonContent, jsonSettings);
					this.ValidateConfig(config, configFilePath.FullName);

					return config!;
				}
				else
				{
					throw new FileNotFoundException("File not found.", configFilePath.FullName);
				}
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while loading config from file: {ex.Message}", ex);
				throw;
			}
		}

		/// <summary>
		/// Validates that the deserialized config contains all required sections.
		/// </summary>
		/// <param name="config">Deserialized config object.</param>
		/// <param name="source">Source file path for diagnostics.</param>
		private void ValidateConfig(Config? config, string source)
		{
			if (config == null)
			{
				throw new InvalidDataException($"Configuration file '{source}' could not be parsed.");
			}

			if (config.MonitoredServers == null || config.MonitoredServers.Count == 0)
			{
				throw new InvalidDataException($"Configuration file '{source}' must contain at least one MonitoredServer entry.");
			}

			if (config.ApplicationServer == null)
			{
				throw new InvalidDataException($"Configuration file '{source}' must contain an ApplicationServer section.");
			}
		}

	}
	public class Config
	{
		public List<Server>? MonitoredServers { get; set; }
		public Server? ApplicationServer { get; set; }
	}
}
