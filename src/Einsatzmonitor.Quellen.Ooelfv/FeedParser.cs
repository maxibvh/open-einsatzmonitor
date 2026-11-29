#nullable disable warnings // aus v7 dekompiliert
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Einsatzmonitor.Quellen.Ooelfv;

/// <summary>
/// Liest die JSON-Antwort der OÖLFV-Schnittstelle (webext2). Übernommen aus v7.
/// Wird von der Desktop-App direkt genutzt und vom <see cref="OoelfvMapper"/> für den Core.
/// </summary>
public static class FeedParser
{
	private static readonly string[] Datumsformate = new string[8] { "ddd, dd MMM yyyy HH:mm:ss zzz", "ddd, d MMM yyyy HH:mm:ss zzz", "dd MMM yyyy HH:mm:ss zzz", "yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "dd.MM.yyyy HH:mm:ss", "dd.MM.yyyy HH:mm" };

	private static readonly Regex FwNummer = new Regex("\\((\\d+)\\)\\s*$", RegexOptions.Compiled);

	/// <summary>Liest die Antwort als Bytes; erkennt UTF-8 und fällt sonst auf Latin-1 zurück.</summary>
	public static FeedSnapshot Lesen(byte[] json, string bereich)
	{
		string text;
		try
		{
			text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(json);
		}
		catch (DecoderFallbackException)
		{
			text = Encoding.Latin1.GetString(json);
		}
		return Lesen(text, bereich);
	}

	public static FeedSnapshot Lesen(string text, string bereich)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(text.TrimStart('\ufeff'), new JsonDocumentOptions
		{
			AllowTrailingCommas = true
		});
		JsonElement rootElement = jsonDocument.RootElement;
		FeedSnapshot feedSnapshot = new FeedSnapshot
		{
			Bereich = bereich,
			Stand = Datum(Text(rootElement, "pubDate")),
			AnzahlEinsaetze = Zahl(rootElement, "cnt_einsaetze").GetValueOrDefault(),
			AnzahlFeuerwehren = Zahl(rootElement, "cnt_feuerwehren").GetValueOrDefault()
		};
		if (rootElement.ValueKind == JsonValueKind.Object && rootElement.TryGetProperty("einsaetze", out var value))
		{
			foreach (JsonElement item in Elemente(value))
			{
				JsonElement e = ((item.ValueKind == JsonValueKind.Object && item.TryGetProperty("einsatz", out var value2)) ? value2 : item);
				if (e.ValueKind == JsonValueKind.Object)
				{
					try
					{
						feedSnapshot.Einsaetze.Add(Einsatz(e));
					}
					catch (Exception ex2)
					{
						// Ein kaputter Eintrag soll nicht den ganzen Abruf verwerfen
						feedSnapshot.Fehler.Add("Einsatz lesen: " + ex2.Message);
					}
				}
			}
		}
		return feedSnapshot;
	}

	private static EinsatzDaten Einsatz(JsonElement e)
	{
		EinsatzDaten einsatzDaten = new EinsatzDaten
		{
			Id = (Text(e, "num1") ?? ""),
			Art = (Text(e, "einsatzart") ?? "").Trim().ToUpperInvariant(),
			Typ = UnterText(e, "einsatztyp"),
			Subtyp = UnterText(e, "einsatzsubtyp"),
			EinsatzOrt = (Text(e, "einsatzort") ?? "").Trim(),
			Alarmstufe = Zahl(e, "alarmstufe").GetValueOrDefault(),
			Status = (Text(e, "status") ?? "").Trim(),
			Start = Datum(Text(e, "startzeit")),
			Ende = Datum(Text(e, "inzeit"))
		};
		if (e.TryGetProperty("adresse", out var value) && value.ValueKind == JsonValueKind.Object)
		{
			string text = Text(value, "emun");
			einsatzDaten.Gemeinde = ((text != null && text.Length > 0) ? text : (Text(value, "earea") ?? "")).Trim();
			string text2 = (Text(value, "efeanme") + " " + Text(value, "estnum")).Trim();
			string text3 = (Text(value, "ecompl") ?? "").Trim();
			ref string strasse = ref einsatzDaten.Strasse;
			string text4;
			if (text3.Length <= 0)
			{
				text4 = text2;
			}
			else
			{
				text4 = ((text2.Length > 0) ? (text2 + ", " + text3) : text3);
			}
			strasse = text4;
			einsatzDaten.AdresseStandard = (Text(value, "default") ?? "").Trim();
			if (einsatzDaten.Gemeinde.Length == 0)
			{
				einsatzDaten.Gemeinde = einsatzDaten.AdresseStandard;
			}
		}
		if (e.TryGetProperty("bezirk", out var value2) && value2.ValueKind == JsonValueKind.Object)
		{
			einsatzDaten.BezirkId = Zahl(value2, "id");
			einsatzDaten.BezirkName = (Text(value2, "text") ?? "").Trim();
		}
		if (e.TryGetProperty("wgs84", out var value3) && value3.ValueKind == JsonValueKind.Object)
		{
			double? lat = Kommazahl(value3, "lat");
			double? lng = Kommazahl(value3, "lng");
			if (lat.HasValue)
			{
				double valueOrDefault = lat.GetValueOrDefault();
				if (valueOrDefault > 46.0 && valueOrDefault < 50.0 && lng.HasValue)
				{
					valueOrDefault = lng.GetValueOrDefault();
					if (valueOrDefault > 9.0 && valueOrDefault < 18.0)
					{
						einsatzDaten.Lat = lat;
						einsatzDaten.Lng = lng;
					}
				}
			}
		}
		if (e.TryGetProperty("feuerwehrenarray", out var value4))
		{
			foreach (JsonElement item in Elemente(value4))
			{
				if (item.ValueKind == JsonValueKind.Object)
				{
					einsatzDaten.Feuerwehren.Add(Feuerwehr(Text(item, "fwname"), Text(item, "fwnr")));
				}
			}
		}
		if (einsatzDaten.Feuerwehren.Count == 0 && e.TryGetProperty("feuerwehren", out var value5))
		{
			foreach (JsonElement item2 in Elemente(value5))
			{
				if (item2.ValueKind == JsonValueKind.Object)
				{
					einsatzDaten.Feuerwehren.Add(Feuerwehr(Text(item2, "feuerwehr"), null));
				}
				else if (item2.ValueKind == JsonValueKind.String)
				{
					einsatzDaten.Feuerwehren.Add(Feuerwehr(item2.GetString(), null));
				}
			}
		}
		einsatzDaten.AnzahlFeuerwehren = Zahl(e, "cntfeuerwehren") ?? einsatzDaten.Feuerwehren.Count;
		if (einsatzDaten.Id.Length == 0)
		{
			// Deterministischer Hash – string.GetHashCode() ändert sich bei jedem Programmstart
			einsatzDaten.Id = "X-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Text(e, "startzeit") + "|" + einsatzDaten.EinsatzOrt + "|" + einsatzDaten.Typ)))[..8];
		}
		return einsatzDaten;
	}

	public static FeuerwehrInfo Feuerwehr(string? roh, string? fwnr)
	{
		string text = (roh ?? "").Trim();
		string text2 = "";
		Match match = FwNummer.Match(text);
		if (match.Success)
		{
			text2 = match.Groups[1].Value;
			text = text.Substring(0, match.Index).Trim();
		}
		if (text.StartsWith("Feuerwehr/", StringComparison.OrdinalIgnoreCase))
		{
			string text3 = text;
			text = text3.Substring(10, text3.Length - 10).Trim();
		}
		if (text.StartsWith("Florian ", StringComparison.OrdinalIgnoreCase))
		{
			string text3 = text;
			text = text3.Substring(8, text3.Length - 8).Trim();
		}
		if (text.Length == 0)
		{
			text = "Feuerwehr " + (fwnr ?? text2);
		}
		return new FeuerwehrInfo(text, text2);
	}

	public static DateTimeOffset? Datum(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		text = text.Trim();
		if (DateTimeOffset.TryParseExact(text, Datumsformate, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal, out var result))
		{
			return result;
		}
		if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out result))
		{
			return result;
		}
		if (DateTimeOffset.TryParse(text, CultureInfo.GetCultureInfo("de-AT"), DateTimeStyles.AssumeLocal, out result))
		{
			return result;
		}
		return null;
	}

	private static IEnumerable<JsonElement> Elemente(JsonElement e)
	{
		return e.ValueKind switch
		{
			JsonValueKind.Object => (from p in e.EnumerateObject()
				select p.Value).ToList(), 
			JsonValueKind.Array => e.EnumerateArray().ToList(), 
			_ => Enumerable.Empty<JsonElement>(), 
		};
	}

	private static string? Text(JsonElement e, string name)
	{
		if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var value))
		{
			return null;
		}
		return value.ValueKind switch
		{
			JsonValueKind.String => value.GetString(), 
			JsonValueKind.Number => value.GetRawText(), 
			JsonValueKind.True => "true", 
			JsonValueKind.False => "false", 
			_ => null, 
		};
	}

	private static string UnterText(JsonElement e, string name)
	{
		if (e.TryGetProperty(name, out var value))
		{
			if (value.ValueKind == JsonValueKind.Object)
			{
				return (Text(value, "text") ?? "").Trim();
			}
			if (value.ValueKind == JsonValueKind.String)
			{
				return (value.GetString() ?? "").Trim();
			}
		}
		return "";
	}

	private static int? Zahl(JsonElement e, string name)
	{
		if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var value))
		{
			return null;
		}
		if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var value2))
		{
			return value2;
		}
		if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value2))
		{
			return value2;
		}
		return null;
	}

	private static double? Kommazahl(JsonElement e, string name)
	{
		if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var value))
		{
			return null;
		}
		if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var value2))
		{
			return value2;
		}
		if (value.ValueKind == JsonValueKind.String && double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value2))
		{
			return value2;
		}
		return null;
	}
}
