using Einsatzmonitor.Quellen.Ooelfv;

namespace Einsatzmonitor.Web;

/// <summary>
/// Holt das Kartenbild höchstens einmal pro Intervall und liefert es an alle Bildschirme aus.
/// So belasten zehn Kiosk-Bildschirme den OÖLFV-Server nicht mehr als einer.
/// </summary>
public sealed class KartenCache(HttpClient http, string url, TimeSpan maxAlter, ILogger<KartenCache> log)
{
    private readonly SemaphoreSlim _sperre = new(1, 1);
    private byte[]? _bild;
    private DateTimeOffset _geholt;

    public async Task<byte[]?> HolenAsync(CancellationToken ct)
    {
        if (_bild is not null && DateTimeOffset.UtcNow - _geholt < maxAlter)
            return _bild;

        await _sperre.WaitAsync(ct);
        try
        {
            if (_bild is not null && DateTimeOffset.UtcNow - _geholt < maxAlter)
                return _bild;

            _bild = await OoelfvQuelle.HolenAsync(http, url, ct);
            _geholt = DateTimeOffset.UtcNow;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Altes Bild weiter zeigen, statt die Karte verschwinden zu lassen
            log.LogInformation("Karte nicht geladen: {Fehler}", ex.Message);
        }
        finally
        {
            _sperre.Release();
        }
        return _bild;
    }
}
