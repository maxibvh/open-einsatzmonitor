using static Einsatzmonitor.Core.Tests.TestDaten;

namespace Einsatzmonitor.Core.Tests;

public class AenderungserkennungTests
{
    [Fact]
    public void Neuer_aktiver_Einsatz_wird_als_Neu_erkannt()
    {
        var aenderungen = Aenderungserkennung.Vergleiche([], [Einsatz("1")]);

        var a = Assert.Single(aenderungen);
        Assert.Equal(AenderungsArt.Neu, a.Art);
        Assert.Equal("1", a.Einsatz.ExterneId);
    }

    [Fact]
    public void Bereits_beendeter_neuer_Einsatz_loest_nichts_aus()
    {
        var aenderungen = Aenderungserkennung.Vergleiche([], [Einsatz("1", ende: Spaeter)]);

        Assert.Empty(aenderungen);
    }

    [Fact]
    public void Unveraenderter_Einsatz_loest_nichts_aus()
    {
        // Eigene Listen-Instanzen: prüft, dass nicht per Referenz verglichen wird
        var aenderungen = Aenderungserkennung.Vergleiche(
            [Einsatz("1", feuerwehren: ["FF A", "FF B"])],
            [Einsatz("1", feuerwehren: ["FF A", "FF B"])]);

        Assert.Empty(aenderungen);
    }

    [Fact]
    public void Nachalarmierte_Feuerwehr_gilt_als_Geaendert()
    {
        var aenderungen = Aenderungserkennung.Vergleiche(
            [Einsatz("1", feuerwehren: ["FF A"])],
            [Einsatz("1", feuerwehren: ["FF A", "FF B"])]);

        var a = Assert.Single(aenderungen);
        Assert.Equal(AenderungsArt.Geaendert, a.Art);
        Assert.Single(a.Vorher!.Feuerwehren);
    }

    [Fact]
    public void Gesetztes_Ende_gilt_als_Beendet()
    {
        var aenderungen = Aenderungserkennung.Vergleiche([Einsatz("1")], [Einsatz("1", ende: Spaeter)]);

        Assert.Equal(AenderungsArt.Beendet, Assert.Single(aenderungen).Art);
    }

    [Fact]
    public void Verschwundener_aktiver_Einsatz_gilt_als_Beendet()
    {
        var aenderungen = Aenderungserkennung.Vergleiche([Einsatz("1"), Einsatz("2")], [Einsatz("2")]);

        var a = Assert.Single(aenderungen);
        Assert.Equal(AenderungsArt.Beendet, a.Art);
        Assert.Equal("1", a.Einsatz.ExterneId);
    }
}
