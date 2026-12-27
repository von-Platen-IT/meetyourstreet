#!/usr/bin/env bash
# WP-08e (MYS-08-09): NFA-02 Leser. 200 gleichzeitige Leser, 5 Laeufe, Spanne.
# Aufruf: bash messungen/lasttest-leser.sh
set -euo pipefail
cd "$(dirname "$0")/.."

BASIS=${BASIS:-http://127.0.0.1:5098}
PARALLEL=${PARALLEL:-200}
ORT_ID=$(cat messungen/lasttest-ort-id.txt)

python3 messungen/lasttest.py leser \
  --basis "$BASIS" --ort-id "$ORT_ID" \
  --parallel "$PARALLEL" --dauer 10 --limit 50 --laeufe 5
