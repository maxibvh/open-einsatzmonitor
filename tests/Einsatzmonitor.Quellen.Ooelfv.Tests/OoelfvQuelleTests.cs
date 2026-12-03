using System.Net;

namespace Einsatzmonitor.Quellen.Ooelfv.Tests;

public class OoelfvQuelleTests
{
    /// <summary>Liefert immer dieselbe Antwort und merkt sich die abgefragte Adresse.</summary>
    private sealed class FesteAntwort(byte[] inhalt) : HttpMessageHandler
    {
        public Uri? Abgefragt { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage anfrage, CancellationToken ct)
        {
            Abgefragt = anfrage.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(inhalt) });
        }
    }

    [Fact]
    public async Task Abruf_liefert_Core_Einsaetze_und_vollstaendigen_Snapshot()
    {
        var antwort = new FesteAntwort(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "laufend-2026-11-29.json")));
        var quelle = new OoelfvQuelle(new HttpClient(antwort), new OoelfvOptionen());

        var einsaetze = await quelle.AbrufenAsync(CancellationToken.None);

        Assert.Equal("https://cf-einsaetze.ooelfv.at/webext2/rss/json_laufend.txt", antwort.Abgefragt!.ToString());
        Assert.Equal(3, einsaetze.Count);
        var snapshot = Assert.IsType<FeedSnapshot>(quelle.LetzterSnapshot);
        Assert.Equal("laufend", snapshot.Bereich);
        var daten = snapshot.Einsaetze.Single(d => d.Id == "E261105096");
        Assert.Equal(13, daten.BezirkId);                          // nur im Snapshot, nicht im Core-Modell
        Assert.Equal("50129", daten.Feuerwehren[0].Nummer);         // für "Meine Feuerwehr"
    }
}
