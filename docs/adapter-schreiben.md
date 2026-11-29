# Eigenen Adapter schreiben

Ein Adapter verbindet den Einsatzmonitor mit einer weiteren Datenquelle (z. B. einem anderen Bundesland).
Polling, Änderungserkennung, Statistik, Desktop und Kiosk funktionieren danach ohne weitere Änderungen.

## 1. Projekt anlegen

```bash
dotnet new classlib -n Einsatzmonitor.Quellen.MeineQuelle -o src/Einsatzmonitor.Quellen.MeineQuelle
dotnet sln add src/Einsatzmonitor.Quellen.MeineQuelle
dotnet add src/Einsatzmonitor.Quellen.MeineQuelle reference src/Einsatzmonitor.Core
```

## 2. `IEinsatzQuelle` implementieren

```csharp
public sealed class MeineQuelle(HttpClient http) : IEinsatzQuelle
{
    public string Id => "meinequelle";
    public string Anzeigename => "Mein Landesverband";
    public TimeSpan MinIntervall => TimeSpan.FromSeconds(60);

    public async Task<IReadOnlyList<Einsatz>> AbrufenAsync(CancellationToken ct)
    {
        var json = await http.GetStringAsync("https://…", ct);
        // JSON in Einsatz-Objekte übersetzen; QuelleId = Id
        return [];
    }
}
```

Regeln:

- `ExterneId` muss pro Einsatz stabil bleiben – daran erkennt der Core Änderungen.
- `Ende` setzen, sobald die Quelle einen Einsatz als beendet meldet (oder ihn einfach nicht mehr liefern).
- `MinIntervall` so wählen, dass viele Installationen die Quelle nicht überlasten.

## 3. Tests

Eine echte Antwort als Fixture speichern und das Mapping dagegen testen
(Vorbild: `tests/Einsatzmonitor.Quellen.Ooelfv.Tests`).

## 4. Registrieren

In `src/Einsatzmonitor.Web/Program.cs` im `switch` einen `case` für die neue Quelle ergänzen,
in `appsettings.json` `Einsatzmonitor:Quelle` auf die neue Id setzen.
