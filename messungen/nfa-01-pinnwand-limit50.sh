#!/bin/sh
# NFA-01 Pinnwand mit groesster zulaessiger Seite (MYS-08-02, E-MYS-110):
# 5 Laeufe GET /api/mys/v1/beitraege?ort_id=<Ort-Guid>&limit=50; limit=51 muss 400 liefern.
# Erwartet eine laufende Mys.Api unter BASIS und messungen/ort-id.txt.
# Aufruf: sh messungen/nfa-01-pinnwand-limit50.sh
set -eu

BASIS=${BASIS:-http://127.0.0.1:5080}
ORT_ID=$(cat messungen/ort-id.txt)

echo "Aufruf: GET $BASIS/api/mys/v1/beitraege?ort_id=$ORT_ID&limit=50"
echo "Lauf;time_total_s;size_download_bytes;http_code;gelieferte_beitraege"
i=1
while [ "$i" -le 5 ]; do
  AUS=$(curl -sS -o /tmp/mys-nfa01-l50.json -w '%{time_total};%{size_download};%{http_code}' \
    "$BASIS/api/mys/v1/beitraege?ort_id=$ORT_ID&limit=50")
  ANZ=$(grep -o '"text":' /tmp/mys-nfa01-l50.json | wc -l)
  echo "$i;$AUS;$ANZ"
  i=$((i + 1))
done
echo
echo "=== Grenze limit=51 ==="
curl -sS -o /tmp/mys-nfa01-l51.json -w 'http_code=%{http_code}\n' \
  "$BASIS/api/mys/v1/beitraege?ort_id=$ORT_ID&limit=51"
