using System.Net;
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
var ooelfvOptionen = builder.Configuration.GetSection(OoelfvOptionen.Abschnitt).Get<OoelfvOptionen>() ?? new();
builder.Services.AddSingleton(monitorOptionen);
builder.Services.AddSingleton(ooelfvOptionen);

var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";

// HttpClient für alle Abrufe nach außen (Einsätze und Karte), Einstellungen wie in v7
builder.Services.AddHttpClient("extern", c =>
    {
        c.DefaultRequestHeaders.UserAgent.ParseAdd(OoelfvQuelle.UserAgent(version));
        c.Timeout = TimeSpan.FromSeconds(20);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(10),
        ConnectTimeout = TimeSpan.FromSeconds(10),
    });

// Datenquelle laut Konfiguration wählen
var quelle = monitorOptionen.Quelle.ToLowerInvariant();
switch (quelle)
{
    case OoelfvQuelle.QuellenId:
        builder.Services.AddSingleton<IEinsatzQuelle>(sp =>
            new OoelfvQuelle(sp.GetRequiredService<IHttpClientFactory>().CreateClient("extern"), ooelfvOptionen));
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

// Karte: eigene Adresse aus der Konfiguration, sonst bei OÖLFV die offizielle Übersichtskarte
var karteUrl = !string.IsNullOrWhiteSpace(monitorOptionen.KarteUrl) ? monitorOptionen.KarteUrl
    : quelle == OoelfvQuelle.QuellenId ? ooelfvOptionen.KartenUrl
    : null;
if (karteUrl is not null)
{
    builder.Services.AddSingleton(sp => new KartenCache(
        sp.GetRequiredService<IHttpClientFactory>().CreateClient("extern"),
        karteUrl,
        sp.GetRequiredService<EinsatzPoller>().Intervall,
        sp.GetRequiredService<ILogger<KartenCache>>()));
}

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/konfig", (MonitorOptionen o, EinsatzPoller p) => new
{
    o.Titel,
    Karte = karteUrl is not null,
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

app.MapGet("/api/karte", async (HttpContext ctx, IServiceProvider sp, CancellationToken ct) =>
{
    var cache = sp.GetService<KartenCache>();
    var bild = cache is null ? null : await cache.HolenAsync(ct);
    if (bild is null)
        return Results.NotFound();
    ctx.Response.Headers.CacheControl = "no-store";
    return Results.File(bild, "image/jpeg");
});

app.MapHub<EinsatzHub>("/hub/einsaetze");

app.Run();
