using log4net;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OmniMon.Logik
{
	/// <summary>
	/// Thread-sichere, generische Singleton-Cache-Implementierung mit automatischer Kapazitätsfestverwaltung.
	/// Speichert Schlüssel-Wert-Paare in einem ConcurrentDictionary für sichere parallele Zugriffe ohne explizite Locks.
	/// Bei Überschreitung der maximalen Kapazität werden automatisch die ältesten Einträge entfernt.
	/// </summary>
	/// <typeparam name="TKey">Der Typ des Schlüssels (darf nicht null sein).</typeparam>
	/// <typeparam name="TValue">Der Typ des gespeicherten Wertes.</typeparam>
	public class ThreadSafeCache<TKey, TValue> : IEnumerable<KeyValuePair<TKey, TValue>> where TKey : notnull
	{
		/// <summary>Lazy-Initialisierung für das Singleton-Pattern, garantiert Thread-Sicherheit beim ersten Zugriff.</summary>
		private static readonly Lazy<ThreadSafeCache<TKey, TValue>> instance = new Lazy<ThreadSafeCache<TKey, TValue>>(() => new ThreadSafeCache<TKey, TValue>());
		
		/// <summary>Der eigentliche Thread-sichere Wörterbuch für den Cachespeicher.</summary>
		private ConcurrentDictionary<TKey, TValue> _cache;
		
		/// <summary>Logger für Fehlerbehandlung und Kapazitätswarnungen.</summary>
		private static readonly ILog log = LogManager.GetLogger(typeof(ThreadSafeCache<TKey, TValue>));

		/// <summary>Maximale Anzahl von Einträgen im Cache. Bei Überschreitung werden die ältesten Einträge automatisch gelöscht.</summary>
		private const int MAX_CAPACITY = 10000;

		/// <summary>Privater Konstruktor verhindert direkte Instantiierung außerhalb des Singleton-Musters.</summary>
		private ThreadSafeCache()
		{
			_cache = new ConcurrentDictionary<TKey, TValue>();
		}

		/// <summary>Gibt die Singleton-Instanz des Caches zurück. Thread-sicher initialisiert beim ersten Zugriff.</summary>
		public static ThreadSafeCache<TKey, TValue> Instance
		{
			get { return instance.Value; }
		}

		/// <summary>
		/// Fügt einen neuen Eintrag zum Cache hinzu oder aktualisiert diesen, falls der Schlüssel bereits existiert.
		/// Verwaltet die Kapazität automatisch durch Entfernen ältester Einträge, falls die Obergrenze erreicht ist.
		/// </summary>
		/// <param name="key">Der Schlüssel des Eintrags (darf nicht null sein).</param>
		/// <param name="value">Der zu speichernde Wert.</param>
		public void AddOrUpdate(TKey key, TValue value)
		{
			if (key == null)
			{
				log.Warn("Attempted to add null key to cache");
				return;
			}

			try
			{
				// Wenn Kapazität erreicht ist, lösche die ältesten 20% der Einträge
				if (_cache.Count >= MAX_CAPACITY)
				{
					log.Warn($"Cache is at capacity ({MAX_CAPACITY}). Clearing old entries.");
					ClearOldestEntries(MAX_CAPACITY / 5);
				}

				// Aktualisiere oder füge den Eintrag hinzu
				_cache.AddOrUpdate(key, value, (oldKey, oldValue) => value);
			}
			catch (OutOfMemoryException ex)
			{
				// Bei Speichermangel Cache komplett löschen und fehler loggen
				log.Error($"OutOfMemory while adding to cache: {ex.Message}", ex);
				_cache.Clear();
			}
			catch (Exception ex)
			{
				// Alle anderen Fehler werden geloggt, Hinzufügen wird stillschweigend abgebrochen
				log.Error($"Error occurred while adding or updating key with value: {ex.Message}", ex);
			}
		}

		/// <summary>
		/// Versucht, den dem Schlüssel zugeordneten Wert aus dem Cache zu holen.
		/// </summary>
		/// <param name="key">Der zu suchende Schlüssel.</param>
		/// <param name="value">Der gefundene Wert oder Standardwert, falls Schlüssel nicht existiert.</param>
		/// <returns>True, wenn der Schlüssel existiert und der Wert zurückgegeben wurde; ansonsten false.</returns>
		public bool TryGetValue(TKey key, out TValue value)
		{
			if (key == null)
			{
				value = default(TValue)!;
				return false;
			}

			try
			{
				return _cache.TryGetValue(key, out value!);
			}
			catch (NullReferenceException ex)
			{
				log.Error($"NullReferenceException while retrieving value for key: {ex.Message}", ex);
				value = default(TValue)!;
				return false;
			}
			catch (Exception ex)
			{
				log.Error($"Error occurred while trying to get value for key: {ex.Message}", ex);
				value = default(TValue)!;
				return false;
			}
		}

		/// <summary>
		/// Entfernt einen Eintrag aus dem Cache und gibt seinen Wert zurück.
		/// </summary>
		/// <param name="key">Der Schlüssel des zu entfernenden Eintrags.</param>
		/// <param name="value">Der Wert des entfernten Eintrags oder Standardwert, falls nicht vorhanden.</param>
		/// <returns>True, wenn der Eintrag erfolgreich entfernt wurde; ansonsten false.</returns>
		public bool TryRemove(TKey key, out TValue value)
		{
			if (key == null)
			{
				value = default(TValue)!;
				return false;
			}

			try
			{
				return _cache.TryRemove(key, out value!);
			}
			catch (Exception ex)
			{
				log.Error($"Error occurred while trying to remove key from cache: {ex.Message}", ex);
				value = default(TValue)!;
				return false;
			}
		}

		/// <summary>Prüft, ob ein Schlüssel im Cache existiert.</summary>
		/// <param name="key">Der Schlüssel, der gesucht wird.</param>
		/// <returns>True, wenn der Schlüssel vorhanden ist; ansonsten false.</returns>
		public bool ContainsKey(TKey key)
		{
			if (key == null)
			{
				return false;
			}

			try
			{
				return _cache.ContainsKey(key);
			}
			catch (Exception ex)
			{
				log.Error($"Error occurred while checking if cache contains key: {ex.Message}", ex);
				return false;
			}
		}

		/// <summary>Gibt die aktuelle Anzahl der Einträge im Cache zurück.</summary>
		public int Count
		{
			get
			{
				try
				{
					return _cache.Count;
				}
				catch (Exception ex)
				{
					log.Error($"Error occurred while getting count of elements in cache: {ex.Message}", ex);
					return 0;
				}
			}
		}

		/// <summary>Löscht alle Einträge aus dem Cache.</summary>
		public void Clear()
		{
			try
			{
				_cache.Clear();
				log.Info("Cache cleared");
			}
			catch (Exception ex)
			{
				log.Error($"Error occurred while clearing cache: {ex.Message}", ex);
			}
		}

		/// <summary>Gibt einen Enumerator für alle Schlüssel-Wert-Paare im Cache zurück.</summary>
		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
		{
			try
			{
				return _cache.GetEnumerator();
			}
			catch (Exception ex)
			{
				log.Error($"Error occurred while enumerating cache: {ex.Message}", ex);
				return Enumerable.Empty<KeyValuePair<TKey, TValue>>().GetEnumerator();
			}
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Entfernt die ältesten (vorne liegenden) Einträge aus dem Cache, um die Kapazität zu verwalten.
		/// Dies wird automatisch aufgerufen, wenn die Maximalgröße erreicht wird.
		/// </summary>
		/// <param name="countToClear">Die Anzahl der zu löschenden Einträge.</param>
		private void ClearOldestEntries(int countToClear)
		{
			try
			{
				// Snapshot des aktuellen Cache-Inhalts erstellen
				var entries = _cache.ToList();
				
				// Entferne die ersten (ältesten) Einträge bis zur Grenze oder Listengröße
				for (int i = 0; i < Math.Min(countToClear, entries.Count); i++)
				{
					if (entries.Count > i)
					{
						_cache.TryRemove(entries[i].Key, out _);
					}
				}
				log.Info($"Removed {Math.Min(countToClear, entries.Count)} entries from cache to manage capacity");
			}
			catch (Exception ex)
			{
				log.Error($"Error during cache cleanup: {ex.Message}", ex);
			}
		}
	}
}
