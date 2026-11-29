using System.Text;

namespace Einsatzmonitor.Quellen.Ooelfv.Tests;

/// <summary>
/// Tests gegen echte Antworten der OÖLFV-Schnittstelle vom 29.11.2026 (Fixtures/)
/// sowie gezielte Einzelfälle.
/// </summary>
public class OoelfvMapperTests
{
    private static byte[] Fixture(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    [Fact]
    public void Laufend_liefert_alle_Einsaetze_als_aktiv()
    {
        var einsaetze = OoelfvMapper.Map(Fixture("laufend-2026-11-29.json"));

        Assert.Equal(3, einsaetze.Count); // cnt_einsaetze im Feed
        Assert.All(einsaetze, e =>
        {
            Assert.Equal(OoelfvQuelle.QuellenId, e.QuelleId);
            Assert.True(e.IstAktiv);
        });
    }

    [Fact]
    public void Laufend_erster_Einsatz_wird_vollstaendig_uebersetzt()
    {
        var e = OoelfvMapper.Map(Fixture("laufend-2026-11-29.json")).Single(x => x.ExterneId == "E261105096");

        Assert.Equal("Selbstständig", e.Art);
        Assert.Equal("", e.Stufe);                     // alarmstufe "0"
        Assert.Equal("Frankenmarkt", e.Ort);
        Assert.Equal("Vöcklabruck", e.Bezirk);
        Assert.Equal("Selbstständiger Einsatz", e.Typ);
        Assert.Equal("Einsatz od. Einsatzübung", e.Subtyp);
        Assert.Null(e.Strasse);
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 11, 1, 57, TimeSpan.FromHours(1)), e.Beginn);
        Assert.Equal(47.9764, e.Lat);
        Assert.Equal(13.4171, e.Lon);
        Assert.Equal(["FF Raspoldsedt"], e.Feuerwehren);
    }

    [Fact]
    public void ZweiTage_trennt_offene_und_abgeschlossene_Einsaetze()
    {
        var einsaetze = OoelfvMapper.Map(Fixture("2tage-2026-11-29.json"));

        Assert.Equal(226, einsaetze.Count);
        Assert.Equal(3, einsaetze.Count(e => e.IstAktiv));
        Assert.Equal(einsaetze.Count, einsaetze.Select(e => e.ExterneId).Distinct().Count());
        Assert.Equal(["Brand", "Person", "Selbstständig", "Sonstige", "Technisch"],
            einsaetze.Select(e => e.Art).Distinct().Order());
    }

    [Fact]
    public void Abgeschlossener_Einsatz_hat_Endzeit_und_mehrere_Feuerwehren()
    {
        var e = OoelfvMapper.Map(Fixture("2tage-2026-11-29.json")).Single(x => x.ExterneId == "E261105087");

        Assert.False(e.IstAktiv);
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 9, 47, 0, TimeSpan.FromHours(1)), e.Ende);
        Assert.Equal("Brand", e.Art);
        Assert.Equal("Brandmeldealarm", e.Typ);
        Assert.Equal("Wels-Land", e.Bezirk);
        Assert.Equal(["FF Thalheim bei Wels", "FF Am Thalbach"], e.Feuerwehren);
    }

    [Theory]
    [InlineData("Feuerwehr/Florian Raspoldsedt (50129)", "FF Raspoldsedt")]
    [InlineData("Florian Linz (40000)", "FF Linz")]
    [InlineData("BtF Voestalpine (40999)", "BtF Voestalpine")]
    [InlineData("BF Linz", "BF Linz")]
    [InlineData("", "Feuerwehr 4711")]
    public void Feuerwehrnamen_werden_bereinigt(string roh, string erwartet)
    {
        Assert.Equal(erwartet, OoelfvMapper.FeuerwehrName(roh, roh.Length == 0 ? "4711" : null));
    }

    [Fact]
    public void Strasse_Alarmstufe_und_fehlende_Endzeit_werden_behandelt()
    {
        const string json = """
            {
              "pubDate": "Sun, 29 Nov 2026 12:00:00 +0100",
              "einsaetze": { "0": { "einsatz": {
                "num1": "E1", "einsatzort": "LL - Leonding", "status": "abgeschlossen", "inzeit": "",
                "startzeit": "Sun, 29 Nov 2026 10:00:00 +0100", "alarmstufe": "2", "einsatzart": "TEE",
                "adresse": { "emun": "", "earea": "", "default": "", "efeanme": "Hauptstraße", "estnum": "12", "ecompl": "Tiefgarage" },
                "wgs84": { "lat": "0", "lng": "0" }
              } } }
            }
            """;

        var e = Assert.Single(OoelfvMapper.Map(json));

        Assert.Equal("II", e.Stufe);
        Assert.Equal("Technisch", e.Art);
        Assert.Equal("Leonding", e.Ort);                   // aus "LL - Leonding"
        Assert.Equal("Hauptstraße 12, Tiefgarage", e.Strasse);
        Assert.Null(e.Lat);                                // 0/0 ist nicht plausibel
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.FromHours(1)), e.Ende); // Stand des Feeds
    }

    [Fact]
    public void Latin1_Antwort_wird_gelesen()
    {
        var json = """{ "einsaetze": { "0": { "einsatz": { "num1": "E2", "einsatzort": "Gmünd", "status": "offen" } } } }""";

        var e = Assert.Single(OoelfvMapper.Map(Encoding.Latin1.GetBytes(json)));

        Assert.Equal("Gmünd", e.Ort);
    }

    [Fact]
    public void Fehlende_Id_ergibt_stabilen_Ersatzschluessel()
    {
        const string json = """{ "einsaetze": [ { "einsatz": { "einsatzort": "Ort", "startzeit": "2026-11-29 10:00" } } ] }""";

        var a = Assert.Single(OoelfvMapper.Map(json));
        var b = Assert.Single(OoelfvMapper.Map(json));

        Assert.StartsWith("X-", a.ExterneId);
        Assert.Equal(a.ExterneId, b.ExterneId);
    }

    [Fact]
    public void Adressen_werden_aus_Basis_und_Bereich_gebildet()
    {
        var o = new OoelfvOptionen { Bereich = "2tage" };
        Assert.Equal("https://cf-einsaetze.ooelfv.at/webext2/rss/json_2tage.txt", o.JsonUrl);
        Assert.Equal("https://cf-einsaetze.ooelfv.at/webext2/img/karte_2tage.jpg", o.KartenUrl);

        var ungueltig = new OoelfvOptionen { Bereich = "quatsch" };
        Assert.EndsWith("json_laufend.txt", ungueltig.JsonUrl);
    }

    [Fact]
    public void UserAgent_nennt_Projekt_und_Version()
    {
        Assert.StartsWith("OpenEinsatzmonitor/1.2.3", OoelfvQuelle.UserAgent("1.2.3"));
    }
}
