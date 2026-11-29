# Changelog

Format nach [Keep a Changelog](https://keepachangelog.com/de/1.1.0/), Versionen nach [SemVer](https://semver.org/lang/de/).

## [Unveröffentlicht]

### Neu
- Grundgerüst: Core (Einsatz-Modell, Polling, Änderungserkennung, Statistik)
- Adapter-Schnittstelle `IEinsatzQuelle`, Mock-Adapter mit Beispieldaten, OÖLFV-Adapter (Gerüst)
- Kiosk-Server mit Live-Aktualisierung (SignalR), Uhr und Kartenbereich
- Betrieb als Windows-Dienst oder systemd-Dienst, Edge-/Chromium-Kiosk-Skripte
- WPF-Desktop-Gerüst
- CI für Windows und Linux, Release-Workflow
