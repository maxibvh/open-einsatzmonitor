#!/usr/bin/env bash
# Installiert den Einsatzmonitor-Kiosk-Server auf einem Raspberry Pi (64-bit Raspberry Pi OS).
# Aufruf im entpackten Release-Ordner "einsatzmonitor-web-linux-arm64":
#   sudo ./install.sh
set -euo pipefail

ZIEL=/opt/einsatzmonitor
QUELLE="$(cd "$(dirname "$0")" && pwd)"

if [[ $EUID -ne 0 ]]; then
  echo "Bitte mit sudo ausführen." >&2
  exit 1
fi

id einsatzmonitor &>/dev/null || useradd --system --no-create-home --shell /usr/sbin/nologin einsatzmonitor

systemctl stop einsatzmonitor 2>/dev/null || true

# Eigene appsettings.json bei Updates behalten
SICHERUNG=""
if [[ -f "$ZIEL/appsettings.json" ]]; then
  SICHERUNG="$(mktemp)"
  cp "$ZIEL/appsettings.json" "$SICHERUNG"
fi

mkdir -p "$ZIEL"
cp -r "$QUELLE"/. "$ZIEL"/
[[ -n "$SICHERUNG" ]] && cp "$SICHERUNG" "$ZIEL/appsettings.json"
chmod +x "$ZIEL/Einsatzmonitor.Web"
chown -R einsatzmonitor:einsatzmonitor "$ZIEL"

cp "$QUELLE/einsatzmonitor.service" /etc/systemd/system/einsatzmonitor.service
systemctl daemon-reload
systemctl enable --now einsatzmonitor

echo "Fertig. Kiosk-Ansicht: http://localhost:5080"
echo "Einstellungen: $ZIEL/appsettings.json (danach: sudo systemctl restart einsatzmonitor)"
echo "Vollbild beim Login: siehe docs/kiosk-einrichten.md (kiosk.sh)"
