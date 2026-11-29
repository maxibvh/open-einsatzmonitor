using Einsatzmonitor.Core;

namespace Einsatzmonitor.Quellen.Ooelfv;

public sealed class OoelfvOptionen
{
    public const string Abschnitt = "Ooelfv";

    /// <summary>
    /// Adresse der öffentlichen OÖLFV-Schnittstelle. Bewusst nicht fest im Code:
    /// den Wert aus v7 in appsettings.json eintragen.
    /// </summary>
    public string Url { get; set; } = "";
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

    /// <summary>Viele Installationen dürfen den Server nicht belasten: maximal ein Abruf pro Minute.</summary>
    public TimeSpan MinIntervall => TimeSpan.FromSeconds(60);

    public async Task<IReadOnlyList<Einsatz>> AbrufenAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(optionen.Url))
            throw new InvalidOperationException("Ooelfv:Url ist nicht konfiguriert (appsettings.json).");

        using var antwort = await http.GetAsync(optionen.Url, ct).ConfigureAwait(false);
        antwort.EnsureSuccessStatusCode();
        var json = await antwort.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        return OoelfvMapper.Map(json);
    }

    /// <summary>User-Agent, damit der Betreiber Anfragen dem Projekt zuordnen kann.</summary>
    public static string UserAgent(string version) =>
        $"OpenEinsatzmonitor/{version} (+https://github.com/maxibvh/open-einsatzmonitor)";
}
