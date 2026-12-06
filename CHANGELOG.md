# Changelog

Format nach [Keep a Changelog](https://keepachangelog.com/de/1.1.0/), Versionen nach [SemVer](https://semver.org/lang/de/).

## [Unveröffentlicht]

### Neu
- Sicherheitsrichtlinie (`SECURITY.md`), automatische Update-Hinweise für NuGet-Pakete und GitHub Actions

## [0.5.0] – 2026-12-03

Erste öffentliche Version. Löst die bisherige Desktop-App „Einsatzmonitor 7.0“ ab.

### Neu
- Desktop holt laufende Einsätze über den `EinsatzPoller` des Core; die v7-`NeuErkennung`
  ist im Core aufgegangen: wieder auftauchende Einsätze lösen keine zweite Benachrichtigung aus,
  neue Einsätze bleiben 15 Minuten hervorgehoben – jetzt auch im Kiosk
- `AbrufErgebnis.Neue` und `EinsatzPoller.IstNeu()` im Core
- Desktop-Oberfläche aus v7 übernommen: Hell/Dunkel, Zeiträume, Filter nach Art und Bezirk,
  „Meine Feuerwehr“, Detailansicht, Übersichtskarte, Statistik (Tortendiagramm, Bezirks-Rangliste),
  Tray mit Benachrichtigungen und Signalton, Autostart, Einzelinstanz
- v7-Einstellungen werden weiterverwendet (`%APPDATA%\FeuerwehrOOE`)
- OÖLFV-Parser aus v7 liegt jetzt in der gemeinsamen Bibliothek und wird von Desktop und Kiosk genutzt
- OÖLFV-Adapter aus v7 übernommen: alle Zeiträume (laufend, 6 Stunden, heute, 2 Tage),
  bereinigte Feuerwehrnamen, Einsatztyp/-subtyp, Alarmstufe, Koordinaten, Wiederholung bei Netzwerkfehlern
- Offizielle Übersichtskarte im Kiosk, vom Server zwischengespeichert
- Tests gegen echte API-Antworten
- Einsatz-Modell um Typ, Subtyp und Straße erweitert
- Grundgerüst: Core (Einsatz-Modell, Polling, Änderungserkennung, Statistik)
- Adapter-Schnittstelle `IEinsatzQuelle`, Mock-Adapter mit Beispieldaten, OÖLFV-Adapter (Gerüst)
- Kiosk-Server mit Live-Aktualisierung (SignalR), Uhr und Kartenbereich
- Betrieb als Windows-Dienst oder systemd-Dienst, Edge-/Chromium-Kiosk-Skripte
- WPF-Desktop-Gerüst
- CI für Windows und Linux, Release-Workflow

[Unveröffentlicht]: https://github.com/maxibvh/open-einsatzmonitor/compare/v0.5.0...HEAD
[0.5.0]: https://github.com/maxibvh/open-einsatzmonitor/releases/tag/v0.5.0
