namespace Einsatzmonitor.Core;

/// <param name="Einsaetze">Alle Einsätze des letzten Abrufs.</param>
/// <param name="Aenderungen">Unterschiede zum vorherigen Abruf.</param>
/// <param name="IstErstabruf">
/// True beim ersten erfolgreichen Abruf. Ansichten sollten dann keinen Alarmton spielen,
/// weil alle laufenden Einsätze als "neu" erscheinen würden.
/// </param>
public sealed record AbrufErgebnis(
    IReadOnlyList<Einsatz> Einsaetze,
    IReadOnlyList<EinsatzAenderung> Aenderungen,
    bool IstErstabruf,
    DateTimeOffset Zeitpunkt);

/// <summary>
/// Fragt eine Quelle regelmäßig ab und meldet Änderungen per Event.
/// UI-frei: wird von Desktop und Web gleichermaßen genutzt.
/// </summary>
public sealed class EinsatzPoller
{
    private readonly IEinsatzQuelle _quelle;
    private readonly TimeProvider _zeit;
    private IReadOnlyList<Einsatz>? _letzte;

    public EinsatzPoller(IEinsatzQuelle quelle, TimeSpan wunschIntervall, TimeProvider? zeit = null)
    {
        _quelle = quelle;
        _zeit = zeit ?? TimeProvider.System;
        // Nie schneller abfragen, als die Quelle erlaubt.
        Intervall = wunschIntervall < quelle.MinIntervall ? quelle.MinIntervall : wunschIntervall;
    }

    public TimeSpan Intervall { get; }

    public IEinsatzQuelle Quelle => _quelle;

    /// <summary>Letztes erfolgreiches Ergebnis, oder null vor dem ersten Abruf.</summary>
    public AbrufErgebnis? Aktuell { get; private set; }

    public event EventHandler<AbrufErgebnis>? AbrufAbgeschlossen;

    public event EventHandler<Exception>? FehlerAufgetreten;

    /// <summary>Führt genau einen Abruf durch. Fehler werden gemeldet, nicht geworfen.</summary>
    public async Task<AbrufErgebnis?> AbrufenEinmalAsync(CancellationToken ct = default)
    {
        try
        {
            var einsaetze = await _quelle.AbrufenAsync(ct).ConfigureAwait(false);
            var istErstabruf = _letzte is null;
            var aenderungen = istErstabruf
                ? Aenderungserkennung.Vergleiche([], einsaetze)
                : Aenderungserkennung.Vergleiche(_letzte!, einsaetze);

            _letzte = einsaetze;
            var ergebnis = new AbrufErgebnis(einsaetze, aenderungen, istErstabruf, _zeit.GetLocalNow());
            Aktuell = ergebnis;
            AbrufAbgeschlossen?.Invoke(this, ergebnis);
            return ergebnis;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            FehlerAufgetreten?.Invoke(this, ex);
            return null;
        }
    }

    /// <summary>Fragt sofort und danach im Intervall ab, bis <paramref name="ct"/> abgebrochen wird.</summary>
    public async Task LaufenAsync(CancellationToken ct)
    {
        await AbrufenEinmalAsync(ct).ConfigureAwait(false);

        using var timer = new PeriodicTimer(Intervall, _zeit);
        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
                await AbrufenEinmalAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // normales Beenden
        }
    }
}
