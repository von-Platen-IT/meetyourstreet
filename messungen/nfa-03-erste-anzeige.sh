#!/bin/sh
# NFA-03 Erste Anzeige (MYS-08-01): tatsaechlich geladene Dateien der Startseite ohne Bilder,
# sequentiell gedrosselt mit curl --limit-rate 50000 (50.000 Bytes/s).
# Erwartet eine laufende Mys.Api unter BASIS.
# Aufruf: sh messungen/nfa-03-erste-anzeige.sh
set -eu
export LC_ALL=C

BASIS=${BASIS:-http://127.0.0.1:5080}
DROSSEL=${DROSSEL:-50000}
DATEIEN="index.html app.css app.js js/pwa.js js/echtzeit.js manifest.webmanifest lib/bootstrap/bootstrap.min.css lib/bootstrap/bootstrap.bundle.min.js lib/signalr/signalr.min.js lib/alpinejs/alpine.min.js"

echo "Drosselung: curl --limit-rate $DROSSEL (Bytes/s), sequentiell, ohne Bilder"
echo "Dateien: $DATEIEN"
echo "Lauf;bytes_summe;zeit_summe_s"
i=1
while [ "$i" -le 5 ]; do
  BYTES=0
  ZEIT=0
  for D in $DATEIEN; do
    AUS=$(curl -sS --limit-rate "$DROSSEL" -o /dev/null -w '%{size_download};%{time_total}' "$BASIS/$D")
    B=${AUS%%;*}
    T=${AUS##*;}
    BYTES=$((BYTES + B))
    ZEIT=$(awk "BEGIN { printf \"%.6f\", $ZEIT + $T }")
  done
  echo "$i;$BYTES;$ZEIT"
  i=$((i + 1))
done
