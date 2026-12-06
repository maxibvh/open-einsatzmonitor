# Sicherheit

## Unterstützte Versionen

Sicherheitskorrekturen gibt es für die jeweils neueste Version (siehe [Releases](https://github.com/maxibvh/open-einsatzmonitor/releases)).

## Sicherheitslücke melden

Bitte **kein öffentliches Issue** anlegen. Stattdessen:

1. Auf GitHub im Reiter **Security** → **Report a vulnerability** eine vertrauliche Meldung erstellen.
2. Beschreiben, was betroffen ist (Desktop, Kiosk-Server, Datenquelle), wie es sich nachstellen lässt und welche Version läuft.

Du bekommst innerhalb einer Woche eine Rückmeldung. Nach der Korrektur wird die Lücke im CHANGELOG genannt –
auf Wunsch mit deinem Namen.

## Hinweise für den Betrieb

- Der Kiosk-Server lauscht standardmäßig nur auf `localhost`. Wer ihn mit `Urls: http://0.0.0.0:5080` im Netzwerk
  freigibt, sollte das nur im internen Netz des Feuerwehrhauses tun – der Server hat keine Anmeldung.
- Der Einsatzmonitor ist **kein Alarmierungssystem** und darf eine offizielle Alarmierung nicht ersetzen.
