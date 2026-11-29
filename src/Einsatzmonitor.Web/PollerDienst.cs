using Einsatzmonitor.Core;
using Microsoft.AspNetCore.SignalR;

namespace Einsatzmonitor.Web;

/// <summary>Daten, wie sie die Kiosk-Ansicht bekommt.</summary>
public sealed record KioskDaten(
    IReadOnlyList<Einsatz> Aktive,
    IReadOnlyList<EinsatzAenderung> Aenderungen,
    bool IstErstabruf,
    DateTimeOffset Zeitpunkt)
{
    public static KioskDaten Aus(AbrufErgebnis e) => new(
        e.Einsaetze.Where(x => x.IstAktiv).OrderByDescending(x => x.Beginn).ToList(),
        e.Aenderungen,
        e.IstErstabruf,
        e.Zeitpunkt);
}

public sealed class EinsatzHub : Hub;

/// <summary>Startet den Poller und schickt jedes Ergebnis per SignalR an alle Kiosk-Bildschirme.</summary>
public sealed class PollerDienst(
    EinsatzPoller poller,
    IHubContext<EinsatzHub> hub,
    ILogger<PollerDienst> log) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        poller.AbrufAbgeschlossen += async (_, ergebnis) =>
        {
            if (ergebnis.Aenderungen.Count > 0)
                log.LogInformation("{Anzahl} Änderung(en) erkannt", ergebnis.Aenderungen.Count);
            await hub.Clients.All.SendAsync("Aktualisierung", KioskDaten.Aus(ergebnis), stoppingToken);
        };
        poller.FehlerAufgetreten += (_, ex) => log.LogWarning(ex, "Abruf von {Quelle} fehlgeschlagen", poller.Quelle.Anzeigename);

        log.LogInformation("Quelle: {Quelle}, Intervall: {Intervall}", poller.Quelle.Anzeigename, poller.Intervall);
        return poller.LaufenAsync(stoppingToken);
    }
}
