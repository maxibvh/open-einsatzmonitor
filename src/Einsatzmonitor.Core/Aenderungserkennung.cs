namespace Einsatzmonitor.Core;

public enum AenderungsArt
{
    Neu,
    Geaendert,
    Beendet,
}

/// <param name="Art">Was passiert ist.</param>
/// <param name="Einsatz">Der aktuelle Stand (bei "Beendet" ohne Folgedaten: der letzte bekannte Stand).</param>
/// <param name="Vorher">Der vorherige Stand, falls vorhanden.</param>
public sealed record EinsatzAenderung(AenderungsArt Art, Einsatz Einsatz, Einsatz? Vorher = null);

/// <summary>
/// Vergleicht zwei Abrufe und ermittelt neue, geänderte und beendete Einsätze.
/// Reine Funktion ohne Zustand – dadurch einfach zu testen.
/// </summary>
public static class Aenderungserkennung
{
    public static IReadOnlyList<EinsatzAenderung> Vergleiche(
        IEnumerable<Einsatz> vorher,
        IEnumerable<Einsatz> jetzt)
    {
        var alt = vorher.ToDictionary(e => e.Schluessel);
        var neu = jetzt.ToDictionary(e => e.Schluessel);
        var ergebnis = new List<EinsatzAenderung>();

        foreach (var (schluessel, aktuell) in neu)
        {
            if (!alt.TryGetValue(schluessel, out var vorherig))
            {
                // Taucht erst jetzt auf. Ein bereits beendeter Einsatz ist für Alarmton & Co. uninteressant.
                if (aktuell.IstAktiv)
                    ergebnis.Add(new EinsatzAenderung(AenderungsArt.Neu, aktuell));
                continue;
            }

            if (vorherig.IstAktiv && !aktuell.IstAktiv)
                ergebnis.Add(new EinsatzAenderung(AenderungsArt.Beendet, aktuell, vorherig));
            else if (!aktuell.InhaltGleich(vorherig))
                ergebnis.Add(new EinsatzAenderung(AenderungsArt.Geaendert, aktuell, vorherig));
        }

        // Verschwundene aktive Einsätze gelten als beendet.
        foreach (var (schluessel, vorherig) in alt)
        {
            if (!neu.ContainsKey(schluessel) && vorherig.IstAktiv)
                ergebnis.Add(new EinsatzAenderung(AenderungsArt.Beendet, vorherig, vorherig));
        }

        return ergebnis;
    }
}
