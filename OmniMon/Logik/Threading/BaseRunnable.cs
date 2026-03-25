using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OmniMon.Model;

namespace OmniMon.Logik.Threading
{
    /// <summary>
    /// Abstrakte Basisklasse für asynchrone Server-Überwachungsthreads.
    /// Definiert das gemeinsame Interface und die Lifecycle-Verwaltung (Start, Stop) für alle Prüf-Thread-Implementierungen (TCP, HTTP, ICMP, SMB).
    /// Mit Thread-sichercherCancellation durch CancellationTokenSource und gemeinsamen Ergebniscache.
    /// </summary>
    public abstract class BaseRunnable
    {
        /// <summary>Cancellation-Token-Source zur sauberen Beendigung des Prüf-Loops und aller ausstehenden Operationen.</summary>
        protected CancellationTokenSource _cts;
        
        /// <summary>Der zu überwachende Server mit Host, Port, Protokoll und Prüf-Intervall.</summary>
        public Server target { get; protected set; }
        
        /// <summary>Gemeinsamer Thread-sicherer Cache für Prüf-Ergebnisse (Server-Verfügbarkeit: true/false).</summary>
        protected ThreadSafeCache<Server, bool> _cache;

        /// <summary>
        /// Initialisiert einen neuen Überwachungs-Thread für den angegebenen Server.
        /// Erstellt den Cancellation-Token und registriert den gemeinsamen Cache.
        /// </summary>
        /// <param name="target">Der Server, der überwacht werden soll.</param>
        public BaseRunnable(Server target)
        {
            this.target = target;
            this._cache = ThreadSafeCache<Server, bool>.Instance;
            this._cts = new CancellationTokenSource();
        }

        /// <summary>
        /// Führt die Protokoll-spezifische Überwachungslogik aus.
        /// Diese abstrakte Methode muss von allen Subklassen implementiert werden, um Checks für verschiedene Protokolle durchzuführen.
        /// </summary>
        /// <param name="runOnce">Wenn true: Nur eine Prüfung durchführen und zurückehren. 
        /// Wenn false: Endlosschleife mit Intervallen bis Stop() aufgerufen wird.</param>
        /// <remarks>Ergebnisse müssen in _cache.AddOrUpdate() gespeichert werden für Prometheus/API-Abfragen.</remarks>

        public abstract Task Run(bool runOnce = false);

        /// <summary>
        /// Fordert die Beendigung des Überwachungs-Threads an, indem das Cancellation-Token ausgelöst wird.
        /// Dies bewirkt, dass laufende Operationen graceful abgebrochen werden (OperationCanceledException).
        /// </summary>
        public void Stop()
        {
            _cts.Cancel();
        }
    }
}
