#!/bin/sh
# NFA-03 Erste Anzeige komprimiert (MYS-08-02, WP-08b): tatsaechlich fuer die erste Anzeige
# geladene Dateien der Startseite ohne Bilder, sequentiell gedrosselt mit curl --limit-rate 50000.
# Komprimiert mit curl --compressed (Accept-Encoding gzip, br), zusaetzlich unkomprimiert.
# Erwartet eine laufende Mys.Api unter BASIS.
# Aufruf: sh messungen/nfa-03-erste-anzeige-komprimiert.sh
set -eu
export LC_ALL=C

BASIS=${BASIS:-http://127.0.0.1:5080}
DROSSEL=${DROSSEL:-50000}
DATEIEN="index.html app.css app.js js/pwa.js manifest.webmanifest lib/bootstrap/bootstrap.min.css lib/alpinejs/alpine.min.js"

echo "Drosselung: curl --limit-rate $DROSSEL (Bytes/s), sequentiell, ohne Bilder"
echo "Dateien (erste Anzeige): $DATEIEN"
echo
echo "=== Content-Encoding-Beleg ==="
for D in index.html lib/bootstrap/bootstrap.min.css app.js lib/alpinejs/alpine.min.js; do
  KOPF=$(curl -sS -D - -o /dev/null -H 'Accept-Encoding: gzip, br' "$BASIS/$D" | tr -d '\r' | grep -i '^content-encoding:' || true)
  echo "$D: ${KOPF:-kein Content-Encoding}"
done
echo
echo "=== Komprimiert (curl --compressed) ==="
echo "Lauf;bytes_summe;zeit_summe_s"
i=1
while [ "$i" -le 5 ]; do
  BYTES=0
  ZEIT=0
  for D in $DATEIEN; do
    AUS=$(curl -sS --compressed --limit-rate "$DROSSEL" -o /dev/null -w '%{size_download};%{time_total}' "$BASIS/$D")
    B=${AUS%%;*}
    T=${AUS##*;}
    BYTES=$((BYTES + B))
    ZEIT=$(awk "BEGIN { printf \"%.6f\", $ZEIT + $T }")
  done
  echo "$i;$BYTES;$ZEIT"
  i=$((i + 1))
done
echo
echo "=== Unkomprimiert (ohne Accept-Encoding) ==="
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
