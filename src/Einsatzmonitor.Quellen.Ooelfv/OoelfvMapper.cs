using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Einsatzmonitor.Core;

namespace Einsatzmonitor.Quellen.Ooelfv;

/// <summary>
/// Übersetzt die JSON-Antwort der OÖLFV-Schnittstelle (webext2) in <see cref="Einsatz"/>-Objekte.
/// Feldlogik übernommen aus v7 (FeedParser).
/// </summary>
public static partial class OoelfvMapper
{
    private static readonly string[] Datumsformate =
    [
        "ddd, dd MMM yyyy HH:mm:ss zzz", "ddd, d MMM yyyy HH:mm:ss zzz", "dd MMM yyyy HH:mm:ss zzz",
        "yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm",
        "dd.MM.yyyy HH:mm:ss", "dd.MM.yyyy HH:mm",
    ];

    [GeneratedRegex(@"\((\d+)\)\s*$")]
    private static partial Regex FwNummer();

    /// <summary>Liest die Antwort als Bytes; erkennt UTF-8 und fällt sonst auf Latin-1 zurück.</summary>
    public static IReadOnlyList<Einsatz> Map(byte[] json)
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
        return Map(text);
    }

    public static IReadOnlyList<Einsatz> Map(string json)
    {
        using var doc = JsonDocument.Parse(json.TrimStart('﻿'), new JsonDocumentOptions { AllowTrailingCommas = true });
        var wurzel = doc.RootElement;
        var stand = Datum(Text(wurzel, "pubDate"));
        var ergebnis = new List<Einsatz>();

        if (wurzel.ValueKind != JsonValueKind.Object || !wurzel.TryGetProperty("einsaetze", out var einsaetze))
            return ergebnis;

        foreach (var eintrag in Elemente(einsaetze))
        {
            // Jeder Eintrag ist { "einsatz": { ... } }
            var e = eintrag.ValueKind == JsonValueKind.Object && eintrag.TryGetProperty("einsatz", out var innen) ? innen : eintrag;
            if (e.ValueKind == JsonValueKind.Object)
                ergebnis.Add(Einsatz(e, stand));
        }
        return ergebnis;
    }

    private static Einsatz Einsatz(JsonElement e, DateTimeOffset? stand)
    {
        var einsatzort = (Text(e, "einsatzort") ?? "").Trim();
        var typ = UnterText(e, "einsatztyp");
        var startRoh = Text(e, "startzeit");
        var beginn = Datum(startRoh) ?? stand ?? DateTimeOffset.MinValue;

        // Adresse
        string gemeinde = "", strasse = "";
        if (e.TryGetProperty("adresse", out var adr) && adr.ValueKind == JsonValueKind.Object)
        {
            var emun = Text(adr, "emun");
            gemeinde = (string.IsNullOrEmpty(emun) ? Text(adr, "earea") ?? "" : emun).Trim();
            var strasseNr = $"{Text(adr, "efeanme")} {Text(adr, "estnum")}".Trim();
            var zusatz = (Text(adr, "ecompl") ?? "").Trim();
            strasse = zusatz.Length == 0 ? strasseNr : strasseNr.Length > 0 ? $"{strasseNr}, {zusatz}" : zusatz;
            if (gemeinde.Length == 0)
                gemeinde = (Text(adr, "default") ?? "").Trim();
        }
        if (gemeinde.Length == 0)
            gemeinde = OrtAusEinsatzort(einsatzort);

        // Bezirk
        string? bezirk = null;
        if (e.TryGetProperty("bezirk", out var bez) && bez.ValueKind == JsonValueKind.Object)
            bezirk = NullWennLeer(Text(bez, "text"));

        // Koordinaten (nur plausible Werte für Österreich)
        double? lat = null, lon = null;
        if (e.TryGetProperty("wgs84", out var geo) && geo.ValueKind == JsonValueKind.Object)
        {
            var la = Kommazahl(geo, "lat");
            var lo = Kommazahl(geo, "lng");
            if (la is > 46.0 and < 50.0 && lo is > 9.0 and < 18.0)
            {
                lat = la;
                lon = lo;
            }
        }

        // Feuerwehren: bevorzugt feuerwehrenarray, sonst feuerwehren
        var feuerwehren = new List<string>();
        if (e.TryGetProperty("feuerwehrenarray", out var fwArray))
        {
            foreach (var fw in Elemente(fwArray))
                if (fw.ValueKind == JsonValueKind.Object)
                    feuerwehren.Add(FeuerwehrName(Text(fw, "fwname"), Text(fw, "fwnr")));
        }
        if (feuerwehren.Count == 0 && e.TryGetProperty("feuerwehren", out var fwListe))
        {
            foreach (var fw in Elemente(fwListe))
            {
                if (fw.ValueKind == JsonValueKind.Object)
                    feuerwehren.Add(FeuerwehrName(Text(fw, "feuerwehr"), null));
                else if (fw.ValueKind == JsonValueKind.String)
                    feuerwehren.Add(FeuerwehrName(fw.GetString(), null));
            }
        }

        // Status: "offen" = laufend. Abgeschlossen ohne Endzeit → Stand des Feeds als Ende.
        var status = (Text(e, "status") ?? "").Trim();
        var ende = Datum(Text(e, "inzeit"));
        if (status.Length > 0)
        {
            if (status.Equals("offen", StringComparison.OrdinalIgnoreCase))
                ende = null;
            else
                ende ??= stand ?? beginn;
        }

        var id = (Text(e, "num1") ?? "").Trim();
        if (id.Length == 0)
            id = "X-" + StabilerHash($"{startRoh}|{einsatzort}|{typ}");

        return new Einsatz(
            QuelleId: OoelfvQuelle.QuellenId,
            ExterneId: id,
            Art: ArtText((Text(e, "einsatzart") ?? "").Trim().ToUpperInvariant()),
            Stufe: StufeText(Zahl(e, "alarmstufe") ?? 0),
            Ort: gemeinde.Length > 0 ? gemeinde : "–",
            Bezirk: bezirk,
            Beginn: beginn,
            Ende: ende,
            Feuerwehren: feuerwehren,
            Lat: lat,
            Lon: lon,
            Typ: NullWennLeer(typ),
            Subtyp: NullWennLeer(UnterText(e, "einsatzsubtyp")),
            Strasse: NullWennLeer(strasse));
    }

    /// <summary>Einsatzart-Code → Klartext.</summary>
    public static string ArtText(string code) => code switch
    {
        "BRAND" => "Brand",
        "TEE" => "Technisch",
        "PERSON" => "Person",
        "SELBST" => "Selbstständig",
        _ => "Sonstige",
    };

    /// <summary>Alarmstufe als römische Zahl; 0 bzw. fehlend → leer.</summary>
    public static string StufeText(int stufe) => stufe switch
    {
        <= 0 => "",
        1 => "I",
        2 => "II",
        3 => "III",
        4 => "IV",
        5 => "V",
        _ => stufe.ToString(CultureInfo.InvariantCulture),
    };

    /// <summary>
    /// "Feuerwehr/Florian Raspoldsedt (50129)" → "FF Raspoldsedt".
    /// Betriebs- und Berufsfeuerwehren behalten ihr Kürzel.
    /// </summary>
    public static string FeuerwehrName(string? roh, string? fwnr)
    {
        var name = (roh ?? "").Trim();
        var nummer = "";
        var treffer = FwNummer().Match(name);
        if (treffer.Success)
        {
            nummer = treffer.Groups[1].Value;
            name = name[..treffer.Index].Trim();
        }
        if (name.StartsWith("Feuerwehr/", StringComparison.OrdinalIgnoreCase))
            name = name[10..].Trim();
        if (name.StartsWith("Florian ", StringComparison.OrdinalIgnoreCase))
            name = name[8..].Trim();
        if (name.Length == 0)
            return $"Feuerwehr {fwnr ?? nummer}".Trim();

        var hatKuerzel = name.StartsWith("BtF", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("BF ", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("FF ", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Feuerwehr", StringComparison.OrdinalIgnoreCase);
        return hatKuerzel ? name : "FF " + name;
    }

    public static DateTimeOffset? Datum(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        text = text.Trim();
        if (DateTimeOffset.TryParseExact(text, Datumsformate, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal, out var d))
            return d;
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out d))
            return d;
        if (DateTimeOffset.TryParse(text, CultureInfo.GetCultureInfo("de-AT"), DateTimeStyles.AssumeLocal, out d))
            return d;
        return null;
    }

    /// <summary>"VB - Frankenmarkt" → "Frankenmarkt" (Bezirkskürzel vorne entfernen).</summary>
    private static string OrtAusEinsatzort(string einsatzort)
    {
        var i = einsatzort.IndexOf(" - ", StringComparison.Ordinal);
        return i is >= 0 and <= 4 ? einsatzort[(i + 3)..].Trim() : einsatzort;
    }

    /// <summary>Deterministischer Hash – string.GetHashCode() ändert sich bei jedem Programmstart.</summary>
    private static string StabilerHash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..8];

    private static string? NullWennLeer(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static IEnumerable<JsonElement> Elemente(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Object => e.EnumerateObject().Select(p => p.Value).ToList(),
        JsonValueKind.Array => e.EnumerateArray().ToList(),
        _ => [],
    };

    private static string? Text(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v))
            return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number => v.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null,
        };
    }

    private static string UnterText(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v))
            return "";
        return v.ValueKind switch
        {
            JsonValueKind.Object => (Text(v, "text") ?? "").Trim(),
            JsonValueKind.String => (v.GetString() ?? "").Trim(),
            _ => "",
        };
    }

    private static int? Zahl(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v))
            return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n))
            return n;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            return n;
        return null;
    }

    private static double? Kommazahl(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v))
            return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d))
            return d;
        if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
            return d;
        return null;
    }
}
