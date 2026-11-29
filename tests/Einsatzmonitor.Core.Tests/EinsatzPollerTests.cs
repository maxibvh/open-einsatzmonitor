using static Einsatzmonitor.Core.Tests.TestDaten;

namespace Einsatzmonitor.Core.Tests;

public class EinsatzPollerTests
{
    [Fact]
    public void Intervall_unterschreitet_nie_das_Minimum_der_Quelle()
    {
        var poller = new EinsatzPoller(new FakeQuelle(), TimeSpan.FromSeconds(5));

        Assert.Equal(TimeSpan.FromSeconds(30), poller.Intervall);
    }

    [Fact]
    public async Task Erstabruf_ist_markiert_danach_nur_echte_Aenderungen()
    {
        var quelle = new FakeQuelle();
        quelle.Antworten.Enqueue([Einsatz("1")]);
        quelle.Antworten.Enqueue([Einsatz("1"), Einsatz("2")]);
        var poller = new EinsatzPoller(quelle, TimeSpan.FromMinutes(1));

        var erster = await poller.AbrufenEinmalAsync();
        var zweiter = await poller.AbrufenEinmalAsync();

        Assert.True(erster!.IstErstabruf);
        Assert.False(zweiter!.IstErstabruf);
        Assert.Equal("2", Assert.Single(zweiter.Aenderungen).Einsatz.ExterneId);
    }

    [Fact]
    public async Task Fehler_wird_gemeldet_und_alter_Stand_bleibt()
    {
        var quelle = new FakeQuelle();
        quelle.Antworten.Enqueue([Einsatz("1")]);
        var poller = new EinsatzPoller(quelle, TimeSpan.FromMinutes(1));
        Exception? gemeldet = null;
        poller.FehlerAufgetreten += (_, ex) => gemeldet = ex;

        await poller.AbrufenEinmalAsync();
        quelle.NaechsterFehler = new HttpRequestException("offline");
        var ergebnis = await poller.AbrufenEinmalAsync();

        Assert.Null(ergebnis);
        Assert.IsType<HttpRequestException>(gemeldet);
        Assert.Single(poller.Aktuell!.Einsaetze);
    }
}
