using Einsatzmonitor.Core;

namespace Einsatzmonitor.Core.Tests;

internal static class TestDaten
{
    public static Einsatz Einsatz(
        string id,
        string art = "Brand",
        string? bezirk = "Linz-Land",
        DateTimeOffset? ende = null,
        params string[] feuerwehren) =>
        new("test", id, art, "1", "Teststraße 1", bezirk,
            new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.FromHours(1)),
            ende,
            feuerwehren.Length > 0 ? feuerwehren : ["FF Test"]);

    public static readonly DateTimeOffset Spaeter = new(2026, 11, 29, 11, 0, 0, TimeSpan.FromHours(1));
}

/// <summary>Uhr, die nur auf Befehl weiterläuft.</summary>
internal sealed class ManuelleZeit : TimeProvider
{
    private DateTimeOffset _jetzt = new(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _jetzt;

    public void Vorstellen(TimeSpan dauer) => _jetzt += dauer;
}

internal sealed class FakeQuelle : IEinsatzQuelle
{
    public Queue<IReadOnlyList<Einsatz>> Antworten { get; } = new();
    public Exception? NaechsterFehler { get; set; }

    public string Id => "test";
    public string Anzeigename => "Test";
    public TimeSpan MinIntervall => TimeSpan.FromSeconds(30);

    public Task<IReadOnlyList<Einsatz>> AbrufenAsync(CancellationToken ct)
    {
        if (NaechsterFehler is { } f)
        {
            NaechsterFehler = null;
            throw f;
        }
        return Task.FromResult(Antworten.Dequeue());
    }
}
