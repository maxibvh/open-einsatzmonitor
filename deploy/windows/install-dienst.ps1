#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Installiert den Einsatzmonitor-Kiosk-Server als Windows-Dienst.

.EXAMPLE
    .\install-dienst.ps1 -Quelle "C:\Downloads\einsatzmonitor-web-win-x64"
#>
param(
    # Entpackter Release-Ordner "einsatzmonitor-web-win-x64"
    [Parameter(Mandatory)] [string] $Quelle,
    [string] $Ziel = "C:\Program Files\Einsatzmonitor",
    [string] $DienstName = "Einsatzmonitor"
)

$ErrorActionPreference = "Stop"
$exe = Join-Path $Ziel "Einsatzmonitor.Web.exe"

if (Get-Service -Name $DienstName -ErrorAction SilentlyContinue) {
    Write-Host "Stoppe vorhandenen Dienst ..."
    Stop-Service -Name $DienstName
}

# Eigene appsettings.json bei Updates nicht überschreiben
$einstellungen = Join-Path $Ziel "appsettings.json"
$sicherung = $null
if (Test-Path $einstellungen) {
    $sicherung = Join-Path $env:TEMP "einsatzmonitor-appsettings.json"
    Copy-Item $einstellungen $sicherung -Force
}

New-Item -ItemType Directory -Path $Ziel -Force | Out-Null
Copy-Item -Path (Join-Path $Quelle "*") -Destination $Ziel -Recurse -Force
if ($sicherung) { Copy-Item $sicherung $einstellungen -Force }

if (-not (Get-Service -Name $DienstName -ErrorAction SilentlyContinue)) {
    New-Service -Name $DienstName `
        -BinaryPathName "`"$exe`"" `
        -DisplayName "Einsatzmonitor (Kiosk-Server)" `
        -Description "OpenEinsatzmonitor - stellt die Kiosk-Ansicht unter http://localhost:5080 bereit." `
        -StartupType Automatic | Out-Null
    # Bei Absturz nach 10 s neu starten
    sc.exe failure $DienstName reset= 86400 actions= restart/10000/restart/10000/restart/10000 | Out-Null
}

Start-Service -Name $DienstName
Write-Host "Fertig. Kiosk-Ansicht: http://localhost:5080" -ForegroundColor Green
Write-Host "Einstellungen: $einstellungen (danach: Restart-Service $DienstName)"
