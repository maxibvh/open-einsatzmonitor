using System.Net;
using Einsatzmonitor.Core;

namespace Einsatzmonitor.Quellen.Ooelfv;

public sealed class OoelfvOptionen
{
    public const string Abschnitt = "Ooelfv";

    public static readonly string[] Bereiche = ["laufend", "6stunden", "taeglich", "2tage"];

    /// <summary>Basisadresse der öffentlichen Schnittstelle (webext2).</summary>
    public string BasisUrl { get; set; } = "https://cf-einsaetze.ooelfv.at/webext2";

    /// <summary>Zeitraum: "laufend", "6stunden", "taeglich" oder "2tage".</summary>
    public string Bereich { get; set; } = "laufend";

    public string JsonUrl => $"{BasisUrl.TrimEnd('/')}/rss/json_{BereichGeprueft}.txt";

    /// <summary>Offizielle Übersichtskarte als JPG-Bild.</summary>
    public string KartenUrl => $"{BasisUrl.TrimEnd('/')}/img/karte_{BereichGeprueft}.jpg";

    public string BereichGeprueft => Bereiche.Contains(Bereich) ? Bereich : "laufend";
}

/// <summary>
/// Adapter für die öffentliche Einsatz-Schnittstelle des OÖ Landesfeuerwehrverbands.
/// Der Abruf ist anonym, ein Key ist nicht nötig.
/// </summary>
public sealed class OoelfvQuelle(HttpClient http, OoelfvOptionen optionen) : IEinsatzQuelle
{
    public const string QuellenId = "ooelfv";

    public string Id => QuellenId;

    public string Anzeigename => "OÖ Landesfeuerwehrverband";

    /// <summary>Höchstens alle 30 s abfragen (kleinste Stufe aus v7), damit viele Installationen den Server nicht belasten.</summary>
    public TimeSpan MinIntervall => TimeSpan.FromSeconds(30);

    /// <summary>
    /// Vollständige Daten des letzten Abrufs (mit Bezirks-ID, Feuerwehrnummern, Status …).
    /// Die Desktop-App braucht diese Felder, die das quellenunabhängige Core-Modell nicht hat.
    /// </summary>
    public FeedSnapshot? LetzterSnapshot { get; private set; }

    public async Task<IReadOnlyList<Einsatz>> AbrufenAsync(CancellationToken ct)
    {
        var bytes = await HolenAsync(http, optionen.JsonUrl, ct).ConfigureAwait(false);
        var snapshot = FeedParser.Lesen(bytes, optionen.BereichGeprueft);
        LetzterSnapshot = snapshot;
        return OoelfvMapper.ZuEinsaetzen(snapshot);
    }

    /// <summary>
    /// Lädt eine Adresse mit bis zu 3 Versuchen bei vorübergehenden Fehlern (Netzwerk, 502–504).
    /// </summary>
    public static async Task<byte[]> HolenAsync(HttpClient http, string url, CancellationToken ct)
    {
        for (var versuch = 1; ; versuch++)
        {
            try
            {
                using var antwort = await http.GetAsync(url, ct).ConfigureAwait(false);
                antwort.EnsureSuccessStatusCode();
                return await antwort.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (versuch < 3 && !ct.IsCancellationRequested && IstVoruebergehend(ex))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500 * versuch), ct).ConfigureAwait(false);
            }
        }
    }

    private static bool IstVoruebergehend(HttpRequestException ex) =>
        ex.StatusCode is null or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;

    /// <summary>User-Agent, damit der Betreiber Anfragen dem Projekt zuordnen kann.</summary>
    public static string UserAgent(string version) =>
        $"OpenEinsatzmonitor/{version} (+https://github.com/maxibvh/open-einsatzmonitor)";

    /// <summary>HttpClient mit denselben Einstellungen wie v7 (Dekompression, Timeouts).</summary>
    public static HttpClient ErstelleHttpClient(string version)
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
            ConnectTimeout = TimeSpan.FromSeconds(10),
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent(version));
        return client;
    }
}
