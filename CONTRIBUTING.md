# Mitmachen

Danke, dass du helfen willst! So geht's:

## Lokal bauen

```bash
git clone https://github.com/maxibvh/open-einsatzmonitor.git
cd open-einsatzmonitor
dotnet build
dotnet test
```

- Windows: komplette Solution inkl. WPF-Desktop.
- Linux/macOS: `dotnet build Einsatzmonitor.Plattformneutral.slnf` (alles außer WPF).

## Ablauf

1. Issue anlegen oder ein vorhandenes kommentieren, damit keine Arbeit doppelt passiert.
2. Branch vom aktuellen `main`: `feature/kurze-beschreibung` oder `fix/kurze-beschreibung`.
3. Kleine, verständliche Commits. Tests für neue Logik im Core.
4. Pull Request gegen `main`. Der Build (Windows + Linux) muss grün sein.

## Code-Stil

- Deutsche Namen für Fachbegriffe (`Einsatz`, `Feuerwehren`), Umlaute in Bezeichnern vermeiden (`Aenderung`).
- Der Core bleibt frei von UI- und Windows-Abhängigkeiten.
- Formatierung laut `.editorconfig` (`dotnet format`).

## Neue Datenquelle

Siehe [docs/adapter-schreiben.md](docs/adapter-schreiben.md). Bitte nur öffentlich zugängliche Quellen
und ein Abfrageintervall, das den Server nicht belastet.
