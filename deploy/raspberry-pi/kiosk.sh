#!/usr/bin/env bash
# Startet Chromium im Kiosk-Modus mit der Einsatzmonitor-Ansicht.
# Autostart siehe docs/kiosk-einrichten.md.
URL="${1:-http://localhost:5080}"

# Warten, bis der Server antwortet
for _ in $(seq 1 60); do
  curl -fs "$URL/api/konfig" >/dev/null && break
  sleep 2
done

BROWSER="$(command -v chromium || command -v chromium-browser)"
exec "$BROWSER" --kiosk --noerrdialogs --disable-infobars --no-first-run \
  --disable-session-crashed-bubble --check-for-update-interval=31536000 "$URL"
