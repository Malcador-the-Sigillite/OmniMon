using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OmniMon.Model
{
    /// <summary>
    /// Haelt das Ergebnis einer einzelnen Zielpruefung fuer die Ausgabe bereit.
    /// </summary>
    public class TargetStatus
    {
        private string host;
        private int port;
        private string protocol;
        private bool isUp;

        /// <summary>
        /// Hostname oder IP-Adresse des geprueften Ziels.
        /// </summary>
        public string Host
        {
            get { return host; }
            set { host = value; }
        }

        /// <summary>
        /// Gepruefter Port; bei ICMP in der Regel 0.
        /// </summary>
        public int Port
        {
            get { return port; }
            set { port = value; }
        }

        /// <summary>
        /// Bezeichnung des fuer die Pruefung verwendeten Protokolls.
        /// </summary>
        public string Protokoll
        {
            get { return protocol; }
            set { protocol = value; }
        }

        /// <summary>
        /// Kennzeichnet, ob das Ziel bei der letzten Pruefung erreichbar war.
        /// </summary>
        public bool IsUp
        {
            get { return isUp; }
            set { isUp = value; }
        }

        /// <summary>
        /// Erstellt einen neuen Statusdatensatz fuer ein pruefbares Ziel.
        /// </summary>
        /// <param name="host">Hostname oder IP-Adresse des Ziels.</param>
        /// <param name="port">Port des Ziels.</param>
        /// <param name="protocol">Name des verwendeten Protokolls.</param>
        /// <param name="isUp"><c>true</c>, wenn das Ziel erreichbar war.</param>
        public TargetStatus(string host, int port, string protocol, bool isUp)
        {
            this.host = host;
            this.port = port;
            this.protocol = protocol;
            this.isUp = isUp;
        }
    }
}
