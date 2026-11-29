<#
.SYNOPSIS
    Öffnet die Kiosk-Ansicht in Microsoft Edge im Vollbild-Kiosk-Modus.

.DESCRIPTION
    Für den Autostart: Verknüpfung auf dieses Skript in shell:startup ablegen, Ziel:
    powershell.exe -WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\Program Files\Einsatzmonitor\start-kiosk.ps1"
    Beenden des Kiosk-Modus: Alt+F4.
#>
param(
    [string] $Url = "http://localhost:5080"
)

# Warten, bis der Dienst antwortet (z. B. direkt nach dem Hochfahren)
for ($i = 0; $i -lt 60; $i++) {
    try {
        Invoke-WebRequest -Uri "$Url/api/konfig" -UseBasicParsing -TimeoutSec 2 | Out-Null
        break
    } catch {
        Start-Sleep -Seconds 2
    }
}

Start-Process "msedge.exe" -ArgumentList @(
    "--kiosk", $Url,
    "--edge-kiosk-type=fullscreen",
    "--no-first-run"
)
