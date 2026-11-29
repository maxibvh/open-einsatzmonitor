using System.Text.Json;
using Einsatzmonitor.Core;

namespace Einsatzmonitor.Quellen.Mock;

/// <summary>
/// Liefert Einsätze aus einer JSON-Datei – für Demo, Entwicklung und Tests ohne Netzwerk.
/// Die Datei wird bei jedem Abruf neu gelesen: Wer sie während des Betriebs ändert,
/// sieht Neu/Geändert/Beendet live in den Ansichten.
/// </summary>
public sealed class MockQuelle(string dateiPfad) : IEinsatzQuelle
{
    public const string QuellenId = "mock";

    public static readonly string StandardDatei =
        Path.Combine(AppContext.BaseDirectory, "Daten", "beispiel-einsaetze.json");

    private static readonly JsonSerializerOptions JsonOptionen = new(JsonSerializerDefaults.Web);

    public MockQuelle() : this(StandardDatei) { }

    public string Id => QuellenId;

    public string Anzeigename => "Beispieldaten";

    public TimeSpan MinIntervall => TimeSpan.FromSeconds(1);

    public async Task<IReadOnlyList<Einsatz>> AbrufenAsync(CancellationToken ct)
    {
        await using var datei = File.OpenRead(dateiPfad);
        var einsaetze = await JsonSerializer.DeserializeAsync<List<Einsatz>>(datei, JsonOptionen, ct).ConfigureAwait(false);
        return einsaetze ?? [];
    }
}
