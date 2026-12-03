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
    DateTimeOffset Zeitpunkt)
{
    /// <summary>Wirklich neue Einsätze – leer beim Erstabruf. Grundlage für Benachrichtigung und Signalton.</summary>
    public IReadOnlyList<Einsatz> Neue =>
        IstErstabruf ? [] : Aenderungen.Where(a => a.Art == AenderungsArt.Neu).Select(a => a.Einsatz).ToList();
}

/// <summary>
/// Fragt eine Quelle regelmäßig ab und meldet Änderungen per Event.
/// UI-frei: wird von Desktop und Web gleichermaßen genutzt.
/// </summary>
public sealed class EinsatzPoller
{
    /// <summary>So lange gilt ein Einsatz nach dem ersten Auftauchen als "neu" (Hervorhebung, wie v7).</summary>
    public static readonly TimeSpan StandardHervorhebung = TimeSpan.FromMinutes(15);

    /// <summary>So lange merkt sich der Poller bereits gesehene Einsätze.</summary>
    private static readonly TimeSpan Gedaechtnis = TimeSpan.FromDays(3);

    private readonly IEinsatzQuelle _quelle;
    private readonly TimeProvider _zeit;
    private IReadOnlyList<Einsatz>? _letzte;

    // Schlüssel → Zeitpunkt des ersten Auftauchens. MinValue = schon beim Erstabruf da (nie "neu").
    private readonly Dictionary<string, DateTimeOffset> _erstGesehen = new();
    private readonly Dictionary<string, DateTimeOffset> _zuletztGesehen = new();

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

    /// <summary>
    /// True, wenn der Einsatz nach dem Erstabruf aufgetaucht ist und das weniger als
    /// <paramref name="dauer"/> her ist (Standard: 15 Minuten).
    /// </summary>
    public bool IstNeu(string schluessel, TimeSpan? dauer = null) =>
        _erstGesehen.TryGetValue(schluessel, out var zeitpunkt)
        && zeitpunkt != DateTimeOffset.MinValue
        && _zeit.GetUtcNow() - zeitpunkt < (dauer ?? StandardHervorhebung);

    /// <summary>Führt genau einen Abruf durch. Fehler werden gemeldet, nicht geworfen.</summary>
    public async Task<AbrufErgebnis?> AbrufenEinmalAsync(CancellationToken ct = default)
    {
        try
        {
            var einsaetze = await _quelle.AbrufenAsync(ct).ConfigureAwait(false);
            var ergebnis = Verarbeiten(einsaetze);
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

    private AbrufErgebnis Verarbeiten(IReadOnlyList<Einsatz> einsaetze)
    {
        var jetzt = _zeit.GetUtcNow();
        var istErstabruf = _letzte is null;
        var aenderungen = Aenderungserkennung.Vergleiche(_letzte ?? [], einsaetze);

        // Ein Einsatz, der schon einmal da war (kurz verschwunden, Status geschwankt),
        // ist nicht neu – sonst gäbe es doppelte Benachrichtigungen. Logik aus v7 (NeuErkennung).
        aenderungen = aenderungen
            .Where(a => a.Art != AenderungsArt.Neu || !_erstGesehen.ContainsKey(a.Einsatz.Schluessel))
            .ToList();

        foreach (var e in einsaetze)
        {
            _erstGesehen.TryAdd(e.Schluessel, istErstabruf ? DateTimeOffset.MinValue : jetzt);
            _zuletztGesehen[e.Schluessel] = jetzt;
        }
        Aufraeumen(jetzt);

        _letzte = einsaetze;
        var ergebnis = new AbrufErgebnis(einsaetze, aenderungen, istErstabruf, _zeit.GetLocalNow());
        Aktuell = ergebnis;
        return ergebnis;
    }

    private void Aufraeumen(DateTimeOffset jetzt)
    {
        if (_zuletztGesehen.Count < 3000)
            return;
        foreach (var (schluessel, zuletzt) in _zuletztGesehen.Where(p => jetzt - p.Value > Gedaechtnis).ToList())
        {
            _zuletztGesehen.Remove(schluessel);
            _erstGesehen.Remove(schluessel);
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
