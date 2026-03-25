using log4net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OmniMon.Model;

namespace OmniMon.Logik.Parser
{
	/// <summary>
	/// Renders cached monitor results as a compact HTML table.
	/// </summary>
	internal class HTMLParser : IParser
	{

		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(HTMLParser));

		/// <summary>
		/// Generates an HTML table containing all cached server states.
		/// </summary>
		/// <returns>HTML output for browser rendering.</returns>
		public string Parse()
		{
			try
			{
				string result = "<table border='1' style='border-collapse:collapse;'>";
				result += "<tr><th>Host</th><th>Port</th><th>Protokoll</th><th>Status</th><th>System</th><th>Umgebung</th><th>Typ</th><th>Bemerkung</th></tr>";

				ThreadSafeCache<Server, bool> _cache = ThreadSafeCache<Server, bool>.Instance;

				if (_cache.Count == 0)
				{
					log.Warn("Cache is empty, no entries to render");
					result += "<tr><td colspan='8'>No servers checked yet</td></tr>";
				}
				else
				{
					foreach (var entry in _cache)
					{
						try
						{
							string status = entry.Value ? "Up" : "Down";
							string color = entry.Value ? "green" : "red";
							result += $"<tr>";
							result += $"<td>{HtmlEncode(entry.Key.Host ?? "")}</td>";
							result += $"<td>{entry.Key.Port}</td>";
							result += $"<td>{entry.Key.Protokoll}</td>";
							result += $"<td style='background-color:{color};color:white;'>{status}</td>";
							result += $"<td>{HtmlEncode(entry.Key.System ?? "")}</td>";
							result += $"<td>{HtmlEncode(entry.Key.Umgebung ?? "")}</td>";
							result += $"<td>{HtmlEncode(entry.Key.Typ ?? "")}</td>";
							result += $"<td>{HtmlEncode(entry.Key.Bemerkung ?? "")}</td>";
							result += $"</tr>";
						}
						catch (Exception ex)
						{
							log.Error($"Error rendering entry for {entry.Key.Host}: {ex.Message}", ex);
							continue;
						}
					}
				}

				result += "</table>";
				return result;
			}
			catch (OutOfMemoryException ex)
			{
				log.Error($"OutOfMemory during HTML parsing: {ex.Message}", ex);
				return "<html><body>ERROR: Out of memory</body></html>";
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while parsing server statuses: {ex.Message}", ex);
				return "<html><body>ERROR: Failed to generate HTML</body></html>";
			}
		}

		/// <summary>
		/// Encodes text for safe HTML output.
		/// </summary>
		/// <param name="text">Raw text value from cache/config.</param>
		/// <returns>HTML-encoded text.</returns>
		private string HtmlEncode(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return "";
			}

			try
			{
				return System.Web.HttpUtility.HtmlEncode(text);
			}
			catch
			{
				// Keep a local fallback for environments where System.Web is unavailable.
				return text
					.Replace("&", "&amp;")
					.Replace("<", "&lt;")
					.Replace(">", "&gt;")
					.Replace("\"", "&quot;")
					.Replace("'", "&#39;");
			}
		}
	}
}
 