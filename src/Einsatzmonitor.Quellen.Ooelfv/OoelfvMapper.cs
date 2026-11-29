using System.Text.Json;
using Einsatzmonitor.Core;

namespace Einsatzmonitor.Quellen.Ooelfv;

/// <summary>
/// Übersetzt die JSON-Antwort der OÖLFV-Schnittstelle in <see cref="Einsatz"/>-Objekte.
/// </summary>
public static class OoelfvMapper
{
    public static IReadOnlyList<Einsatz> Map(string json)
    {
        using var doc = JsonDocument.Parse(json);

        // TODO (Migration Schritt 4): Mapping aus v7 übernehmen.
        // Für jedes Einsatz-Element der Antwort ein Einsatz-Objekt erzeugen:
        //   new Einsatz(
        //       QuelleId:    OoelfvQuelle.QuellenId,
        //       ExterneId:   <Einsatz-ID/Nummer aus der API>,
        //       Art:         <Einsatzart>,
        //       Stufe:       <Alarmstufe>,
        //       Ort:         <Einsatzort>,
        //       Bezirk:      <Bezirk>,
        //       Beginn:      <Startzeit>,
        //       Ende:        <Endzeit oder null>,
        //       Feuerwehren: <Liste der alarmierten Feuerwehren>,
        //       Lat/Lon:     <Koordinaten, falls vorhanden>)
        // Danach eine echte Antwort als Fixture speichern und den Test in
        // Einsatzmonitor.Quellen.Ooelfv.Tests aktivieren.
        throw new NotImplementedException("OÖLFV-Mapping aus v7 übernehmen (siehe Kommentar).");
    }
}
