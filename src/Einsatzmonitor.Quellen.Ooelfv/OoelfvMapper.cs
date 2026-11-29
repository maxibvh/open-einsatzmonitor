using System.Globalization;
using Einsatzmonitor.Core;

namespace Einsatzmonitor.Quellen.Ooelfv;

/// <summary>
/// Übersetzt die OÖLFV-Daten in das quellenunabhängige <see cref="Einsatz"/>-Modell des Core.
/// Das Lesen des JSON übernimmt der <see cref="FeedParser"/> aus v7 – so nutzen
/// Desktop-App und Kiosk denselben Parser.
/// </summary>
public static class OoelfvMapper
{
    public static IReadOnlyList<Einsatz> Map(byte[] json) => ZuEinsaetzen(FeedParser.Lesen(json, ""));

    public static IReadOnlyList<Einsatz> Map(string json) => ZuEinsaetzen(FeedParser.Lesen(json, ""));

    public static IReadOnlyList<Einsatz> ZuEinsaetzen(FeedSnapshot snapshot) =>
        snapshot.Einsaetze.Select(d => ZuEinsatz(d, snapshot.Stand)).ToList();

    public static Einsatz ZuEinsatz(EinsatzDaten d, DateTimeOffset? stand)
    {
        var beginn = d.Start ?? stand ?? DateTimeOffset.MinValue;

        // Status "offen" = laufend; abgeschlossen ohne Endzeit → Stand des Feeds als Ende
        var ende = d.Ende;
        if (!string.IsNullOrWhiteSpace(d.Status))
            ende = d.IstLaufend ? null : ende ?? stand ?? beginn;

        var ort = !string.IsNullOrWhiteSpace(d.Gemeinde) ? d.Gemeinde : OrtAusEinsatzort(d.EinsatzOrt);

        return new Einsatz(
            QuelleId: OoelfvQuelle.QuellenId,
            ExterneId: d.Id,
            Art: ArtText(d.Art),
            Stufe: StufeText(d.Alarmstufe),
            Ort: string.IsNullOrWhiteSpace(ort) ? "–" : ort,
            Bezirk: NullWennLeer(d.BezirkName),
            Beginn: beginn,
            Ende: ende,
            Feuerwehren: d.Feuerwehren.Select(f => f.Anzeige).ToList(),
            Lat: d.Lat,
            Lon: d.Lng,
            Typ: NullWennLeer(d.Typ),
            Subtyp: NullWennLeer(d.Subtyp),
            Strasse: NullWennLeer(d.Strasse));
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

    /// <summary>"Feuerwehr/Florian Raspoldsedt (50129)" → "FF Raspoldsedt".</summary>
    public static string FeuerwehrName(string? roh, string? fwnr) => FeedParser.Feuerwehr(roh, fwnr).Anzeige;

    public static DateTimeOffset? Datum(string? text) => FeedParser.Datum(text);

    /// <summary>"VB - Frankenmarkt" → "Frankenmarkt" (Bezirkskürzel vorne entfernen).</summary>
    private static string OrtAusEinsatzort(string einsatzort)
    {
        var i = einsatzort.IndexOf(" - ", StringComparison.Ordinal);
        return i is >= 0 and <= 4 ? einsatzort[(i + 3)..].Trim() : einsatzort.Trim();
    }

    private static string? NullWennLeer(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
