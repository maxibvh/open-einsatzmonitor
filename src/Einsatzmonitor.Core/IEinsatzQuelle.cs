namespace Einsatzmonitor.Core;

/// <summary>
/// Eine Datenquelle für Einsätze. Wer ein weiteres Bundesland anbinden will,
/// implementiert nur diese Schnittstelle – siehe docs/adapter-schreiben.md.
/// </summary>
public interface IEinsatzQuelle
{
    /// <summary>Kurze, stabile Kennung, z. B. "ooelfv".</summary>
    string Id { get; }

    /// <summary>Anzeigename, z. B. "OÖ Landesfeuerwehrverband".</summary>
    string Anzeigename { get; }

    /// <summary>Untergrenze für das Abfrageintervall, um die Quelle nicht zu überlasten.</summary>
    TimeSpan MinIntervall { get; }

    /// <summary>Liefert alle aktuell bekannten Einsätze der Quelle.</summary>
    Task<IReadOnlyList<Einsatz>> AbrufenAsync(CancellationToken ct);
}
