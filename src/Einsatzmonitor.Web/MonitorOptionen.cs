namespace Einsatzmonitor.Web;

public sealed class MonitorOptionen
{
    public const string Abschnitt = "Einsatzmonitor";

    /// <summary>Überschrift in der Kiosk-Ansicht, z. B. "FF Musterdorf".</summary>
    public string Titel { get; set; } = "Einsatzmonitor";

    /// <summary>"ooelfv" oder "mock".</summary>
    public string Quelle { get; set; } = "mock";

    /// <summary>Gewünschtes Abfrageintervall; die Quelle kann eine Untergrenze erzwingen.</summary>
    public int IntervallSekunden { get; set; } = 60;

    /// <summary>
    /// Adresse der offiziellen OÖLFV-Übersichtskarte (wie in v7). Leer = Karte ausblenden.
    /// </summary>
    public string KarteUrl { get; set; } = "";
}
