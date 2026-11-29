using System.Reflection;
using Einsatzmonitor.Core;
using Einsatzmonitor.Quellen.Mock;
using Einsatzmonitor.Quellen.Ooelfv;
using Einsatzmonitor.Web;

var builder = WebApplication.CreateBuilder(args);

// Läuft wahlweise als Konsolenprogramm, Windows-Dienst oder systemd-Dienst.
builder.Host.UseWindowsService(o => o.ServiceName = "Einsatzmonitor");
builder.Host.UseSystemd();

var monitorOptionen = builder.Configuration.GetSection(MonitorOptionen.Abschnitt).Get<MonitorOptionen>() ?? new();
builder.Services.AddSingleton(monitorOptionen);

var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";

// Datenquelle laut Konfiguration wählen
switch (monitorOptionen.Quelle.ToLowerInvariant())
{
    case OoelfvQuelle.QuellenId:
        builder.Services.AddSingleton(builder.Configuration.GetSection(OoelfvOptionen.Abschnitt).Get<OoelfvOptionen>() ?? new());
        builder.Services.AddHttpClient<IEinsatzQuelle, OoelfvQuelle>(c =>
        {
            c.DefaultRequestHeaders.UserAgent.ParseAdd(OoelfvQuelle.UserAgent(version));
            c.Timeout = TimeSpan.FromSeconds(20);
        });
        break;
    case MockQuelle.QuellenId:
        builder.Services.AddSingleton<IEinsatzQuelle>(_ => new MockQuelle());
        break;
    default:
        throw new InvalidOperationException($"Unbekannte Quelle '{monitorOptionen.Quelle}'. Erlaubt: ooelfv, mock.");
}

builder.Services.AddSingleton(sp => new EinsatzPoller(
    sp.GetRequiredService<IEinsatzQuelle>(),
    TimeSpan.FromSeconds(monitorOptionen.IntervallSekunden)));
builder.Services.AddHostedService<PollerDienst>();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/konfig", (MonitorOptionen o, EinsatzPoller p) => new
{
    o.Titel,
    o.KarteUrl,
    Quelle = p.Quelle.Anzeigename,
    IntervallSekunden = (int)p.Intervall.TotalSeconds,
    Version = version,
});

app.MapGet("/api/einsaetze", (EinsatzPoller p) => p.Aktuell is { } a ? Results.Ok(KioskDaten.Aus(a)) : Results.NoContent());

app.MapGet("/api/statistik", (EinsatzPoller p) =>
{
    var einsaetze = p.Aktuell?.Einsaetze ?? [];
    return new { NachArt = Statistik.NachArt(einsaetze), NachBezirk = Statistik.NachBezirk(einsaetze) };
});

app.MapHub<EinsatzHub>("/hub/einsaetze");

app.Run();
