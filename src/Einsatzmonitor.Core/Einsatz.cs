namespace Einsatzmonitor.Core;

/// <summary>
/// Ein Einsatz, wie ihn eine Datenquelle liefert – unabhängig davon, woher er stammt.
/// </summary>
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
    double? Lon = null)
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
        && Feuerwehren.SequenceEqual(andere.Feuerwehren);
}
