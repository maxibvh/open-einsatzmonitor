namespace Einsatzmonitor.Core;

public sealed record StatistikEintrag(string Name, int Anzahl);

/// <summary>
/// Auswertungen über eine Menge von Einsätzen – Grundlage für Kuchendiagramm und Bezirks-Ranking.
/// </summary>
public static class Statistik
{
    public const string Unbekannt = "Unbekannt";

    /// <summary>Anzahl je Einsatzart, absteigend sortiert.</summary>
    public static IReadOnlyList<StatistikEintrag> NachArt(IEnumerable<Einsatz> einsaetze) =>
        Zaehle(einsaetze, e => e.Art);

    /// <summary>Anzahl je Bezirk, absteigend sortiert (Ranking).</summary>
    public static IReadOnlyList<StatistikEintrag> NachBezirk(IEnumerable<Einsatz> einsaetze) =>
        Zaehle(einsaetze, e => e.Bezirk);

    private static List<StatistikEintrag> Zaehle(IEnumerable<Einsatz> einsaetze, Func<Einsatz, string?> schluessel) =>
        einsaetze
            .GroupBy(e => string.IsNullOrWhiteSpace(schluessel(e)) ? Unbekannt : schluessel(e)!.Trim())
            .Select(g => new StatistikEintrag(g.Key, g.Count()))
            .OrderByDescending(s => s.Anzahl)
            .ThenBy(s => s.Name, StringComparer.CurrentCulture)
            .ToList();
}
