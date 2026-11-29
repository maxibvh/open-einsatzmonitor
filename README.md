# OpenEinsatzmonitor

Freier Einsatzmonitor für Feuerwehren – laufende Einsätze am Desktop
und als Vollbild-Kiosk im Feuerwehrhaus.

> ⚠️ **Kein offizielles Produkt des OÖ Landesfeuerwehrverbands.**
> Nicht zur Alarmierung verwenden. Angaben ohne Gewähr.

![Kiosk-Ansicht mit Beispieldaten](docs/screenshots/kiosk-beispieldaten.png)

> 🚧 **Status: auf dem Weg zu v0.5.** Kiosk und Desktop zeigen Live-Daten des OÖLFV,
> die Desktop-App hat den vollen Funktionsumfang der bisherigen Version 7.

## Funktionen

- Laufende Einsätze mit Art, Stufe, Ort, Bezirk und beteiligten Feuerwehren
- Erkennung neuer, geänderter und beendeter Einsätze
- Statistik nach Einsatzart und Bezirk
- Kiosk-Ansicht mit Uhr und Einsatzkarte für Windows-PCs, Raspberry Pi und jeden Browser
- Desktop-App für Windows: Hell/Dunkel, Filter, „Meine Feuerwehr“, Benachrichtigungen mit Signalton, Tray, Autostart

## Datenquellen

| Quelle | Region | Status |
|---|---|---|
| OÖLFV | Oberösterreich | ✅ Einsätze und Übersichtskarte |
| Beispieldaten | – | ✅ |
| eigene | – | siehe [docs/adapter-schreiben.md](docs/adapter-schreiben.md) |

## Installation

**Desktop (Windows):** ZIP `einsatzmonitor-desktop-win-x64` aus den [Releases](../../releases) laden, entpacken, `Einsatzmonitor.Desktop.exe` starten.

**Kiosk (Windows oder Raspberry Pi):** siehe [docs/kiosk-einrichten.md](docs/kiosk-einrichten.md).

## Entwickeln

Voraussetzung: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet build
dotnet test
dotnet run --project src/Einsatzmonitor.Web     # Kiosk unter http://localhost:5080
```

Aufbau:

```text
src/Einsatzmonitor.Core            Modell, Polling, Änderungserkennung, Statistik (plattformunabhängig)
src/Einsatzmonitor.Quellen.*       Datenquellen-Adapter (OÖLFV, Mock)
src/Einsatzmonitor.Desktop         WPF-App
src/Einsatzmonitor.Web             Kiosk-Server (ASP.NET Core + SignalR)
deploy/                            Dienst-Installation für Windows und Raspberry Pi
```

## Mitmachen

Fehler und Ideen als Issue, Code als Pull Request – siehe [CONTRIBUTING.md](CONTRIBUTING.md).
Besonders willkommen: Adapter für weitere Bundesländer.

## English

Open-source deployment monitor for Austrian fire brigades (Windows desktop app + kiosk view for
Windows PCs and Raspberry Pi). Data sources are pluggable adapters; contributions welcome.

## Lizenz

MIT – siehe [LICENSE](LICENSE).
