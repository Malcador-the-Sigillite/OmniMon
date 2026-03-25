using EmbedIO.Routing;
using EmbedIO;
using EmbedIO.WebApi;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OmniMon.Logik.Parser;
using System.Net;

namespace OmniMon.Logik
{
	/// <summary>
	/// Exposes status outputs in text, Prometheus and HTML formats.
	/// </summary>
	internal class WebController : WebApiController
	{
		private readonly ConfigHandler ch;

		/// <summary>
		/// Creates a controller instance bound to the active runtime configuration.
		/// </summary>
		/// <param name="ch">Shared runtime config and parser selection.</param>
		public WebController(ConfigHandler ch)
		{
			this.ch = ch;
		}

		/// <summary>
		/// Returns the current parser output as plain text.
		/// </summary>
		/// <returns>HTTP response task.</returns>
		[Route(HttpVerbs.Get, "/")]
		public Task GetStatus()
		{
			return this.SendParserResponse("text/plain", Encoding.UTF8, () => ch.Parser.Parse());
		}

		/// <summary>
		/// Returns server metrics in Prometheus exposition format.
		/// </summary>
		/// <returns>HTTP response task.</returns>
		[Route(HttpVerbs.Get, "/metrics")]
		public Task GetMetrics()
		{
			return this.SendParserResponse("text/plain; version=0.0.4", Encoding.ASCII, () => ch.Parser.Parse());
		}

		/// <summary>
		/// Returns status output as HTML table.
		/// </summary>
		/// <returns>HTTP response task.</returns>
		[Route(HttpVerbs.Get, "/html")]
		public Task GetHTML()
		{
			return this.SendParserResponse("text/html", Encoding.UTF8, () =>
			{
				if (ch.Parser is HTMLParser)
				{
					return ch.Parser.Parse();
				}

				return new HTMLParser().Parse();
			});
		}

		/// <summary>
		/// Sends parser output with consistent exception handling.
		/// </summary>
		/// <param name="contentType">HTTP content type.</param>
		/// <param name="encoding">Response encoding.</param>
		/// <param name="payloadFactory">Factory used to create response content.</param>
		/// <returns>HTTP response task.</returns>
		private Task SendParserResponse(string contentType, Encoding encoding, Func<string> payloadFactory)
		{
			try
			{
				string output = payloadFactory();
				HttpContext.Response.ContentType = contentType;
				return HttpContext.SendStringAsync(output, contentType, encoding);
			}
			catch (Exception ex)
			{
				Logger.Error($"Error rendering '{contentType}' response: {ex.Message}", ex);
				HttpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
				return HttpContext.SendStringAsync("Internal Server Error", "text/plain", Encoding.UTF8);
			}

		}
	}
}
