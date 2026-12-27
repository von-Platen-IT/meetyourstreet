#!/bin/sh
# NFA-04 Keine fremden Server (MYS-08-01): ausgelieferte Startseite und eingebundene Dateien
# nach fremden Adressen (https?://) durchsuchen. Prozentkodierte Namensraeume (http%3A//)
# werden getrennt gelistet und sind kein Fremdaufruf. Bewertung im Ergebnisdokument.
# Erwartet eine laufende Mys.Api unter BASIS.
# Aufruf: sh messungen/nfa-04-fremde-server.sh
set -eu

BASIS=${BASIS:-http://127.0.0.1:5080}
DATEIEN="index.html app.css app.js js/pwa.js js/echtzeit.js manifest.webmanifest lib/bootstrap/bootstrap.min.css lib/bootstrap/bootstrap.bundle.min.js lib/signalr/signalr.min.js lib/alpinejs/alpine.min.js"

for D in $DATEIEN; do
  curl -sS "$BASIS/$D" > /tmp/mys-nfa04.tmp
  FREMD=$(grep -oE "https?://[^\"' )<>]+" /tmp/mys-nfa04.tmp | sort -u || true)
  KODIERT=$(grep -oE "http%3A//[^\"' )<>]+" /tmp/mys-nfa04.tmp | sort -u || true)
  if [ -z "$FREMD" ]; then
    echo "$D: keine fremde Adresse (https?://)"
  else
    echo "$D: fremde Adresse (https?://):"
    echo "$FREMD" | sed 's/^/  /'
  fi
  if [ -n "$KODIERT" ]; then
    echo "$D: prozentkodierter Namensraum (http%3A//, kein Fremdaufruf):"
    echo "$KODIERT" | sed 's/^/  /'
  fi
done
