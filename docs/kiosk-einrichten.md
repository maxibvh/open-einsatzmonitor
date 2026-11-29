# Kiosk einrichten

Der Kiosk-Server stellt die Vollbild-Ansicht unter `http://localhost:5080` bereit.
Er läuft als Dienst im Hintergrund; ein Browser im Kiosk-Modus zeigt die Seite an.

## Einstellungen (`appsettings.json` im Installationsordner)

| Schlüssel | Bedeutung | Beispiel |
|---|---|---|
| `Einsatzmonitor:Titel` | Überschrift | `"FF Musterdorf"` |
| `Einsatzmonitor:Quelle` | `ooelfv` (Standard) oder `mock` (Beispieldaten) | `"ooelfv"` |
| `Einsatzmonitor:IntervallSekunden` | Abfrageintervall, mindestens 30 bei OÖLFV | `60` |
| `Einsatzmonitor:KarteUrl` | Eigenes Kartenbild. Leer = offizielle OÖLFV-Übersichtskarte | `""` |
| `Ooelfv:Bereich` | `laufend`, `6stunden`, `taeglich` oder `2tage` | `"laufend"` |
| `Ooelfv:BasisUrl` | Basisadresse der Schnittstelle, normalerweise nicht ändern | `"https://cf-einsaetze.ooelfv.at/webext2"` |
| `Urls` | Adresse des Servers. `http://0.0.0.0:5080` macht ihn im Netzwerk erreichbar | `"http://localhost:5080"` |

> Die Karte holt der Server selbst, höchstens einmal pro Intervall, und gibt sie an alle
> Bildschirme weiter. Mehrere Bildschirme belasten den OÖLFV-Server dadurch nicht stärker.

## Windows

1. Release `einsatzmonitor-web-win-x64` laden und entpacken.
2. PowerShell **als Administrator** im entpackten Ordner:
   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass
   .\install-dienst.ps1 -Quelle .
   ```
3. `C:\Program Files\Einsatzmonitor\appsettings.json` anpassen, dann `Restart-Service Einsatzmonitor`.
4. Vollbild beim Anmelden: `Win + R` → `shell:startup` → Verknüpfung mit Ziel
   ```
   powershell.exe -WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\Program Files\Einsatzmonitor\start-kiosk.ps1"
   ```
   Beenden mit `Alt + F4`.

## Raspberry Pi (Raspberry Pi OS 64-bit, Desktop)

1. Release `einsatzmonitor-web-linux-arm64` auf den Pi kopieren und entpacken.
2. Im entpackten Ordner:
   ```bash
   chmod +x install.sh kiosk.sh
   sudo ./install.sh
   ```
3. `/opt/einsatzmonitor/appsettings.json` anpassen, dann `sudo systemctl restart einsatzmonitor`.
4. Vollbild beim Login (Wayland/labwc, Raspberry Pi OS Bookworm und neuer):
   ```bash
   mkdir -p ~/.config/labwc
   echo "/opt/einsatzmonitor/kiosk.sh &" >> ~/.config/labwc/autostart
   ```
   Automatische Anmeldung aktivieren: `sudo raspi-config` → System Options → Boot / Auto Login → Desktop Autologin.

## Fehlersuche

| Problem | Prüfen |
|---|---|
| Seite lädt nicht | Windows: `Get-Service Einsatzmonitor` · Pi: `systemctl status einsatzmonitor` |
| Keine Einsätze | Log ansehen: Windows-Ereignisanzeige · Pi: `journalctl -u einsatzmonitor -f` |
| Punkt unten ist orange | Live-Verbindung getrennt; die Seite lädt alle 30 s per HTTP nach und verbindet sich neu |
