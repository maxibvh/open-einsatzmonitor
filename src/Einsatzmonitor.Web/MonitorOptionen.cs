namespace Einsatzmonitor.Web;

public sealed class MonitorOptionen
{
    public const string Abschnitt = "Einsatzmonitor";

    /// <summary>Überschrift in der Kiosk-Ansicht, z. B. "FF Musterdorf".</summary>
    public string Titel { get; set; } = "Einsatzmonitor";

    /// <summary>"ooelfv" oder "mock".</summary>
    public string Quelle { get; set; } = "ooelfv";

    /// <summary>Gewünschtes Abfrageintervall; die Quelle kann eine Untergrenze erzwingen.</summary>
    public int IntervallSekunden { get; set; } = 60;

    /// <summary>
    /// Adresse eines Kartenbilds. Leer = bei der OÖLFV-Quelle automatisch die offizielle
    /// Übersichtskarte (wie in v7), bei anderen Quellen keine Karte.
    /// </summary>
    public string KarteUrl { get; set; } = "";
}
