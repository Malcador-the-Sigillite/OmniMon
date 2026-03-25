using System;
using System.Net;
using OmniMon.Model;

namespace OmniMon.Logik.Parser
{
	/// <summary>
	/// Generates Prometheus exposition-format output from cached check results.
	/// </summary>
	internal class PrometheusParser : IParser
	{
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(PrometheusParser));
		private static readonly bool RedactSensitiveLabels =
			string.Equals(Environment.GetEnvironmentVariable("HOST_CHECKER_REDACT_METRICS"), "true", StringComparison.OrdinalIgnoreCase);

		/// <summary>
		/// Renders monitor results in Prometheus text format.
		/// </summary>
		/// <returns>Prometheus metric body.</returns>
		public string Parse()
		{
			try
			{
				string result = "";
				ThreadSafeCache<Server, bool> _cache = ThreadSafeCache<Server, bool>.Instance;

				if (_cache.Count == 0)
				{
					log.Warn("Cache is empty, no metrics to generate");
					return "# No servers checked yet";
				}

				foreach (var entry in _cache)
				{
					try
					{
						string hostName = Dns.GetHostName();
						result += $"server_up{{job=\"OmniMon\",agent=\"{EscapeLabel(hostName)}\",system=\"{EscapeLabel(GetLabelValue(entry.Key.System, true))}\",umgebung=\"{EscapeLabel(GetLabelValue(entry.Key.Umgebung, true))}\",typ=\"{EscapeLabel(GetLabelValue(entry.Key.Typ, true))}\",host=\"{EscapeLabel(GetLabelValue(entry.Key.Host, true))}\",port=\"{entry.Key.Port}\",protocol=\"{entry.Key.Protokoll}\"}} {Convert.ToInt32(entry.Value)}\n";
					}
					catch (Exception ex)
					{
						log.Error($"Error parsing entry for {entry.Key.Host}: {ex.Message}", ex);
						continue;
					}
				}

				return result.Trim().TrimEnd('\n');
			}
			catch (OutOfMemoryException ex)
			{
				log.Error($"OutOfMemory during Prometheus parsing: {ex.Message}", ex);
				return "# ERROR: Out of memory";
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while parsing server statuses: {ex.Message}", ex);
				return "# ERROR: Failed to generate metrics";
			}
		}

		/// <summary>
		/// Legacy helper to parse a list of servers from the old cache format.
		/// </summary>
		/// <param name="servers">Unused server list parameter kept for compatibility.</param>
		/// <returns>Prometheus metric body.</returns>
		public string ParseServers(List<Server> servers)
		{
			try
			{
				string result = "";
				ThreadSafeCache<string, TargetStatus> tsc = ThreadSafeCache<string, TargetStatus>.Instance;

				if (tsc.Count == 0)
				{
					return "# No servers in cache";
				}

				foreach (var kvp in tsc)
				{
					try
					{
						result += ParseTarget(kvp.Value);
					}
					catch (Exception ex)
					{
						log.Error($"Error parsing target {kvp.Key}: {ex.Message}", ex);
						continue;
					}
				}

				return result;
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while parsing servers: {ex.Message}", ex);
				return "# ERROR: Failed to parse servers";
			}
		}

		/// <summary>
		/// Converts one target status record into a Prometheus metric line.
		/// </summary>
		/// <param name="target">Target status entry.</param>
		/// <returns>Single metric line or empty string on invalid input.</returns>
		public string ParseTarget(TargetStatus target)
		{
			try
			{
				if (target == null)
				{
					log.Warn("Null target status provided to ParseTarget");
					return "";
				}

				string serverUpMetric = $"server_up{{host=\"{target.Host}\",port=\"{target.Port}\",protocol=\"{target.Protokoll}\"}} {Convert.ToInt32(target.IsUp)}";
				return $"{serverUpMetric}\n";
			}
			catch (NullReferenceException ex)
			{
				log.Error($"NullReferenceException while parsing target status: {ex.Message}", ex);
				return "";
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while parsing target status: {ex.Message}", ex);
				return "";
			}
		}

		/// <summary>
		/// Resolves label values and optionally redacts sensitive content.
		/// </summary>
		/// <param name="value">Raw label value.</param>
		/// <param name="isSensitive">True when the label should be redacted in protected mode.</param>
		/// <returns>Normalized label value.</returns>
		private static string GetLabelValue(string? value, bool isSensitive)
		{
			if (isSensitive && RedactSensitiveLabels)
			{
				return "redacted";
			}

			return string.IsNullOrWhiteSpace(value) ? "n/a" : value;
		}

		/// <summary>
		/// Escapes Prometheus label values according to exposition format rules.
		/// </summary>
		/// <param name="labelValue">Raw label value.</param>
		/// <returns>Escaped label value.</returns>
		private static string EscapeLabel(string labelValue)
		{
			return labelValue
				.Replace("\\", "\\\\", StringComparison.Ordinal)
				.Replace("\"", "\\\"", StringComparison.Ordinal)
				.Replace("\n", "\\n", StringComparison.Ordinal);
		}
	}
}
