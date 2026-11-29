namespace Einsatzmonitor.Core;

/// <summary>
/// Ein Einsatz, wie ihn eine Datenquelle liefert – unabhängig davon, woher er stammt.
/// </summary>
/// <param name="Art">Kategorie in Klartext, z. B. "Brand", "Technisch", "Person".</param>
/// <param name="Stufe">Alarmstufe als Anzeige (z. B. "II"); leer, wenn die Quelle keine liefert.</param>
/// <param name="Ort">Gemeinde bzw. Einsatzort.</param>
/// <param name="Typ">Genauerer Einsatztyp, z. B. "Brand Wohnhaus".</param>
/// <param name="Subtyp">Untertyp, falls vorhanden.</param>
/// <param name="Strasse">Straße und Hausnummer, falls vorhanden.</param>
public sealed record Einsatz(
    string QuelleId,
    string ExterneId,
    string Art,
    string Stufe,
    string Ort,
    string? Bezirk,
    DateTimeOffset Beginn,
    DateTimeOffset? Ende,
    IReadOnlyList<string> Feuerwehren,
    double? Lat = null,
    double? Lon = null,
    string? Typ = null,
    string? Subtyp = null,
    string? Strasse = null)
{
    /// <summary>Eindeutiger Schlüssel über alle Quellen hinweg.</summary>
    public string Schluessel => $"{QuelleId}:{ExterneId}";

    /// <summary>Ein Einsatz ist aktiv, solange kein Ende gesetzt ist.</summary>
    public bool IstAktiv => Ende is null;

    /// <summary>
    /// Vergleicht den Inhalt zweier Einsätze. Nötig, weil die Record-Gleichheit
    /// Listen nur per Referenz vergleicht.
    /// </summary>
    public bool InhaltGleich(Einsatz? andere) =>
        andere is not null
        && QuelleId == andere.QuelleId
        && ExterneId == andere.ExterneId
        && Art == andere.Art
        && Stufe == andere.Stufe
        && Ort == andere.Ort
        && Bezirk == andere.Bezirk
        && Beginn == andere.Beginn
        && Ende == andere.Ende
        && Lat == andere.Lat
        && Lon == andere.Lon
        && Typ == andere.Typ
        && Subtyp == andere.Subtyp
        && Strasse == andere.Strasse
        && Feuerwehren.SequenceEqual(andere.Feuerwehren);
}
