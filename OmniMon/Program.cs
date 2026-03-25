using CommandLine;
using log4net;
using log4net.Config;
using OmniMon.Logik;
using OmniMon.Model;

/// <summary>
/// Entry point for OmniMon CLI and server mode.
/// </summary>
class Program
{
	private static readonly ILog log = LogManager.GetLogger(typeof(Program));

	/// <summary>
	/// Parses command-line arguments and executes the selected run mode.
	/// </summary>
	/// <param name="args">Command-line arguments passed to the application.</param>
	/// <returns>Process exit code (0 = success, 1 = runtime error, 2 = parse error).</returns>
	static async Task<int> Main(string[] args)
	{
		try
		{
			FileInfo fi = new FileInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log4net.config"));
			XmlConfigurator.Configure(fi);

			var parsed = await Parser.Default.ParseArguments<Options>(args)
				.WithParsedAsync(RunOptions);

			parsed.WithNotParsed(HandleParseError);
			return parsed.Tag == ParserResultType.NotParsed ? 2 : 0;
		}
		catch (Exception ex)
		{
			log.Error($"Fatal error while running OmniMon: {ex.Message}", ex);
			return 1;
		}
	}


	#region InputParsing
	/// <summary>
	/// Executes the orchestration flow for parsed options.
	/// </summary>
	/// <param name="opts">Validated command-line options.</param>
	public static async Task RunOptions(Options opts)
	{
		Orchestrator o = new Orchestrator(opts);
		await o.Run();
	}

	/// <summary>
	/// Prints parsing errors emitted by the command-line parser.
	/// </summary>
	/// <param name="errs">Parser errors.</param>
	public static void HandleParseError(IEnumerable<Error> errs)
	{
		foreach (Error e in errs)
		{
			Console.WriteLine(e.ToString());
			
		}
		Console.WriteLine("Fehler beim Parsen der Argumente.");
	}
	#endregion
}