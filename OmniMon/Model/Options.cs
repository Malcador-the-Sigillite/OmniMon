using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OmniMon.Model
{
    /// <summary>
    /// Beschreibt die per Kommandozeile verfügbaren Startoptionen der Anwendung.
    /// </summary>
    public class Options
    {
        /// <summary>
        /// Startet den HTTP-Server anstelle einer einzelnen Zielpruefung.
        /// </summary>
        [Option('s', "server", HelpText = "Start the server.")]
        public bool Server { get; set; }

        /// <summary>
        /// Legt den Zielhost fuer einen direkten Aufruf ohne Konfigurationsdatei fest.
        /// </summary>
        [Option('h', "host", HelpText = "Set server host.")]
        public string Host { get; set; } = "";

        /// <summary>
        /// Ueberschreibt den Zielport fuer Protokolle, die einen Port benoetigen.
        /// </summary>
        [Option('p', "port", HelpText = "Set server port.")]
        public int? Port { get; set; }

        /// <summary>
        /// Gibt das fuer die Pruefung zu verwendende Protokoll an.
        /// </summary>
        [Option('r', "protokoll", Default = "HTTP")]
        public string Protokoll { get; set; } = "";

        /// <summary>
        /// Verweist auf eine JSON-Datei mit mehreren zu pruefenden Zielen.
        /// </summary>
        [Option('c', "config", HelpText = "Pfad zur JSON Datei mit der Konfiguration.")]
        public string ConfigPath { get; set; } = "";

        /// <summary>
        /// Bestimmt das Ausgabeformat fuer die Pruefergebnisse.
        /// </summary>
        [Option('o', "output", Required = false, Default = "CLI", HelpText = "Ausgabeformat wählen (CLI oder Prometheus)")]
        public string Output { get; set; } = "";

        /// <summary>
        /// Gibt eine Erklaerung zum Aufbau der Konfigurationsdatei aus.
        /// </summary>
        [Option('e', "explain-config", Required = false, Default = false, HelpText = "Erklärt Inhalt und Format für die Konfigurationsdatei")]
        public bool ExplainConfig { get; set; }

    }

}
