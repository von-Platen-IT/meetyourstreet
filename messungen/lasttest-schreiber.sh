#!/usr/bin/env bash
# WP-08e (MYS-08-09): NFA-02 Schreiber. 20 Beitragseingaenge je Sekunde, 5 Laeufe, Spanne.
# Setzt die Testbeitraege vor jedem Lauf zurueck (idempotenz_schluessel LIKE 'last-%').
# Aufruf: bash messungen/lasttest-schreiber.sh
set -euo pipefail
cd "$(dirname "$0")/.."

BASIS=${BASIS:-http://127.0.0.1:5098}
TOKEN=$(cat messungen/lasttest-token.txt)
CONTAINER=${LASTTEST_CONTAINER:-mys-probe-last-db}
DB=${LASTTEST_DB:-mys_last}

python3 messungen/lasttest.py schreiber \
  --basis "$BASIS" --token "$TOKEN" \
  --rate 20 --dauer 10 --laeufe 5 \
  --reset-container "$CONTAINER" --reset-db "$DB"
