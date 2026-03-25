using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OmniMon.Model
{
	/// <summary>
	/// Hinterlegt eine frei definierbare Zeichenkette an einem Enum-Wert.
	/// </summary>
	[AttributeUsage(AttributeTargets.Field)]
	public class StringValueAttribute : Attribute
	{
		/// <summary>
		/// Liefert den hinterlegten String-Wert fuer das dekorierte Feld.
		/// </summary>
		public string Value { get; }

		/// <summary>
		/// Initialisiert das Attribut mit dem Wert, der spaeter ausgelesen werden soll.
		/// </summary>
		/// <param name="value">Angezeigter oder serialisierter String-Wert.</param>
		public StringValueAttribute(string value)
		{
			Value = value;
		}
	}

	/// <summary>
	/// Enthae lt Hilfsmethoden zum Zugriff auf Metadaten von Enum-Werten.
	/// </summary>
	public static class EnumExtensions
	{
		/// <summary>
		/// Liest den ueber <see cref="StringValueAttribute"/> hinterlegten String-Wert eines Enum-Eintrags aus.
		/// </summary>
		/// <param name="value">Enum-Wert, dessen Attribut gelesen werden soll.</param>
		/// <returns>Der konfigurierte String-Wert oder <c>null</c>, wenn keiner vorhanden ist.</returns>
		public static string? GetStringValue(this Enum value)
		{
			try
			{
				var fieldInfo = value.GetType().GetField(value.ToString());
				var attributes = fieldInfo!.GetCustomAttributes(typeof(StringValueAttribute), false) as StringValueAttribute[];
				return attributes != null && attributes.Length > 0 ? attributes[0].Value : null;
			}
			catch (Exception ex)
			{
				Logger.Error($"Fehler beim Abrufen des String-Werts für Enum '{value.GetType().Name}.{value.ToString()}': {ex.Message}", ex);
				return null;
			}
		}
	}

	/// <summary>
	/// Beschreibt die von OmniMon unterstuetzten Pruefprotokolle.
	/// </summary>
	public enum Protokoll
	{
		/// <summary>
		/// Prueft die Erreichbarkeit eines TCP-Ports.
		/// </summary>
		[StringValue("TCP")]
		TCP,
		/// <summary>
		/// Fuehrt eine HTTP-basierte Erreichbarkeitspruefung durch.
		/// </summary>
		[StringValue("HTTP")]
		HTTP,
		/// <summary>
		/// Prueft eine SMB-Freigabe beziehungsweise den SMB-Endpunkt.
		/// </summary>
		[StringValue("SMB")]
		SMB,
		/// <summary>
		/// Sendet einen ICMP-Ping ohne Portbezug.
		/// </summary>
		[StringValue("ICMP")]
		ICMP
	}
}
