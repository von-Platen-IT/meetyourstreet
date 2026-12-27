#!/bin/sh
# NFA-01 Pinnwand (MYS-08-01): 5 Laeufe GET /api/mys/v1/beitraege?ort_id=<Ort-Guid>.
# Erwartet eine laufende Mys.Api unter BASIS und messungen/ort-id.txt.
# Aufruf: sh messungen/nfa-01-pinnwand.sh
set -eu

BASIS=${BASIS:-http://127.0.0.1:5080}
ORT_ID=$(cat messungen/ort-id.txt)

echo "Aufruf: GET $BASIS/api/mys/v1/beitraege?ort_id=$ORT_ID (Standard-limit=20)"
echo -n "Datenmenge (veroeffentlichte Beitraege des Ortes): "
docker exec mys-mys-db-1 psql -U mys -d mys_mess -t -A \
  -c "SELECT count(*) FROM beitrag WHERE ort_id = '$ORT_ID' AND zustand = 'veroeffentlicht' AND veroeffentlicht_am IS NOT NULL;"
echo "Lauf;time_total_s;size_download_bytes;http_code;gelieferte_beitraege"
i=1
while [ "$i" -le 5 ]; do
  AUS=$(curl -sS -o /tmp/mys-nfa01.json -w '%{time_total};%{size_download};%{http_code}' \
    "$BASIS/api/mys/v1/beitraege?ort_id=$ORT_ID")
  ANZ=$(grep -o '"text":' /tmp/mys-nfa01.json | wc -l)
  echo "$i;$AUS;$ANZ"
  i=$((i + 1))
done
