using System;
using OmniMon.Model;

namespace OmniMon.Logik.Parser
{
	internal class CLIParser : IParser
	{
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(CLIParser));

		public string Parse()
		{
			try
			{
				string result = "";
				ThreadSafeCache<Server, bool> _cache = ThreadSafeCache<Server, bool>.Instance;

				if (_cache.Count == 0)
				{
					log.Warn("Cache is empty, no entries to parse");
					return "No servers checked yet";
				}

				foreach (var entry in _cache)
				{
					try
					{
						string isUp = entry.Value ? "Up" : "Down";
						result += $"Host:{entry.Key.Host}\tPort:{entry.Key.Port}\tProtokoll:{entry.Key.Protokoll}\tStatus:{isUp}\n";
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
				log.Error($"OutOfMemory during CLI parsing: {ex.Message}", ex);
				return "ERROR: Out of memory";
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while parsing server statuses: {ex.Message}", ex);
				return "ERROR: Failed to parse server statuses";
			}
		}

		public void PrintServers(List<Server> servers)
		{
			try
			{
				ThreadSafeCache<string, TargetStatus> tsc = ThreadSafeCache<string, TargetStatus>.Instance;
				foreach (var kvp in tsc)
				{
					try
					{
						string isUp = kvp.Value.IsUp ? "Up" : "Down";
						ConsoleColor color = kvp.Value.IsUp ? ConsoleColor.Green : ConsoleColor.Red;
						Console.Write($"Status: ");
						Console.ForegroundColor = color;
						Console.Write(isUp);
						Console.ResetColor();
						Console.Write($"\tHost: {kvp.Value.Host}\tPort: {kvp.Value.Port}\tProtokoll: {kvp.Value.Protokoll}\n");
					}
					catch (Exception ex)
					{
						log.Error($"Error printing server entry: {ex.Message}", ex);
						continue;
					}
				}
			}
			catch (OutOfMemoryException ex)
			{
				log.Error($"OutOfMemory during print: {ex.Message}", ex);
				Console.WriteLine("ERROR: Out of memory");
			}
			catch (Exception ex)
			{
				log.Error($"An error occurred while printing servers: {ex.Message}", ex);
			}
		}
	}
}
