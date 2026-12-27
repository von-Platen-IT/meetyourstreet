#!/usr/bin/env bash
# WP-08g (MYS-08-11): NFA-01 RWI-Anteil. Fuenf Laeufe je by-url, PUT, DELETE, Spanne.
# Misst gegen die RWI-Kopie unter ~/mys-verbraucherprobe/rwi (Loopback).
# Aufruf: bash messungen/rwi-messung.sh
set -euo pipefail
cd "$(dirname "$0")/.."

BASIS=${RWI_BASIS:-http://127.0.0.1:5080}
LAEUFE=${RWI_LAEUFE:-5}

python3 messungen/rwi-messung.py --basis "$BASIS" --laeufe "$LAEUFE"
