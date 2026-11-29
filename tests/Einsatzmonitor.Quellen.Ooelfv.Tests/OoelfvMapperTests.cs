namespace Einsatzmonitor.Quellen.Ooelfv.Tests;

public class OoelfvMapperTests
{
    // Migration Schritt 7: eine echte API-Antwort unter Fixtures/antwort-1.json speichern,
    // die erwarteten Werte unten eintragen und Skip entfernen.
    [Fact(Skip = "Fixture aus einer echten OÖLFV-Antwort anlegen, sobald das Mapping aus v7 übernommen ist")]
    public void Mappt_gespeicherte_Antwort()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "antwort-1.json"));

        var einsaetze = OoelfvMapper.Map(json);

        Assert.NotEmpty(einsaetze);
        Assert.All(einsaetze, e => Assert.Equal(OoelfvQuelle.QuellenId, e.QuelleId));
    }

    [Fact]
    public void UserAgent_nennt_Projekt_und_Version()
    {
        Assert.StartsWith("OpenEinsatzmonitor/1.2.3", OoelfvQuelle.UserAgent("1.2.3"));
    }
}
