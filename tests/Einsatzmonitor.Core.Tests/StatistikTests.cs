using static Einsatzmonitor.Core.Tests.TestDaten;

namespace Einsatzmonitor.Core.Tests;

public class StatistikTests
{
    [Fact]
    public void NachArt_zaehlt_und_sortiert_absteigend()
    {
        var ergebnis = Statistik.NachArt([
            Einsatz("1", art: "Technisch"),
            Einsatz("2", art: "Brand"),
            Einsatz("3", art: "Technisch"),
        ]);

        Assert.Equal([new StatistikEintrag("Technisch", 2), new StatistikEintrag("Brand", 1)], ergebnis);
    }

    [Fact]
    public void NachBezirk_fasst_fehlende_Bezirke_als_Unbekannt_zusammen()
    {
        var ergebnis = Statistik.NachBezirk([
            Einsatz("1", bezirk: null),
            Einsatz("2", bezirk: " "),
            Einsatz("3", bezirk: "Wels-Land"),
        ]);

        Assert.Equal(new StatistikEintrag(Statistik.Unbekannt, 2), ergebnis[0]);
        Assert.Equal(new StatistikEintrag("Wels-Land", 1), ergebnis[1]);
    }
}
