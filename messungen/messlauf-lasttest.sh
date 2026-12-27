#!/usr/bin/env bash
# WP-08e (MYS-08-09) / WP-08g (MYS-08-11): Gesamtlauf Lasttest NFA-02.
# Kopiert das Projekt nach ~/mys-verbraucherprobe/lasttest/mys, startet einen eigenen
# Container mys-probe-last-db (Port 5437, DB mys_last, Pruef-DB mys_last_test), baut die
# Kopie im Release-Modus, startet Mys.Api auf 127.0.0.1:5098 und fuehrt Leser- und
# Schreibermessung aus. Ist LASTTEST_RWI_ADRESSE gesetzt, wird MeetYourStreet__RwiAdresse
# auf die RWI-Kopie gesetzt (WP-08g); sonst laeuft der Lauf ohne RWI.
# Danach API und Container stoppen und entfernen.
# Aufruf: bash messungen/messlauf-lasttest.sh
set -euo pipefail
cd "$(dirname "$0")/.."
REPO=$(pwd)

KOPIE=${LASTTEST_KOPIE:-$HOME/mys-verbraucherprobe/lasttest/mys}
CONTAINER=${LASTTEST_CONTAINER:-mys-probe-last-db}
PORT=${LASTTEST_PORT:-5437}
DB=${LASTTEST_DB:-mys_last}
DB_TEST=${LASTTEST_DB_TEST:-mys_last_test}
API_PORT=${LASTTEST_API_PORT:-5098}
BASIS="http://127.0.0.1:$API_PORT"
RWI_ADRESSE=${LASTTEST_RWI_ADRESSE:-}

mkdir -p "$(dirname "$KOPIE")"
rsync -a --delete --exclude bin --exclude obj --exclude .git "$REPO/" "$KOPIE/"

docker rm -f "$CONTAINER" >/dev/null 2>&1 || true
# WP-08f (MYS-08-10): Probeaufbau fuer 200 gleichzeitige Verbindungen bemessen.
# Postgres-Grenze max_connections auf 300 heben (Vorgabe 100).
docker run -d --name "$CONTAINER" \
  -e POSTGRES_DB="$DB" -e POSTGRES_USER=mys -e POSTGRES_PASSWORD=mys_last_lokal \
  -p "127.0.0.1:$PORT:5432" postgres:19 -c max_connections=300 >/dev/null

# Das offizielle postgres-Image startet beim ersten Lauf einen temporaeren Server
# (initdb), faehrt ihn herunter und startet dann den eigentlichen Server. Deshalb
# zweimal auf eine stabile Verbindung warten.
for _ in $(seq 1 30); do
  if docker exec "$CONTAINER" psql -U mys -d postgres -c "SELECT 1" >/dev/null 2>&1; then
    break
  fi
  sleep 1
done
sleep 3
for _ in $(seq 1 30); do
  if docker exec "$CONTAINER" psql -U mys -d postgres -c "SELECT 1" >/dev/null 2>&1; then
    break
  fi
  sleep 1
done

docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "DROP DATABASE IF EXISTS $DB_TEST WITH (FORCE);" >/dev/null
docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "CREATE DATABASE $DB_TEST;" >/dev/null

bash messungen/setup-lastdb.sh

dotnet build "$KOPIE/Mys.slnx" -c Release > messungen/lasttest-build.log 2>&1

export MeetYourStreet__Heimatadresse="$BASIS"
export ASPNETCORE_URLS="$BASIS"
# WP-08f (MYS-08-10): Npgsql-Verbindungspool passend heben (Vorgabe Max Pool Size 100).
export ConnectionStrings__Mys="Host=127.0.0.1;Port=$PORT;Database=$DB;Username=mys;Password=mys_last_lokal;Maximum Pool Size=250"
if [ -n "$RWI_ADRESSE" ]; then
  export MeetYourStreet__RwiAdresse="$RWI_ADRESSE"
else
  unset MeetYourStreet__RwiAdresse || true
fi

API_PID=""
start_api() {
  dotnet "$KOPIE/src/Mys.Api/bin/Release/net10.0/Mys.Api.dll" >> messungen/lasttest-api.log 2>&1 &
  API_PID=$!
  local code=000
  for _ in $(seq 1 30); do
    code=$(curl -s -o /dev/null -w '%{http_code}' "$BASIS/api/mys/v1/meta" || true)
    if [ "$code" = "200" ]; then
      return 0
    fi
    sleep 1
  done
  echo "Mys.Api nicht erreichbar (HTTP $code). Siehe messungen/lasttest-api.log." >&2
  return 1
}
stop_api() {
  if [ -n "$API_PID" ]; then
    kill "$API_PID" 2>/dev/null || true
    wait "$API_PID" 2>/dev/null || true
    API_PID=""
  fi
}
trap 'stop_api; docker rm -f "$CONTAINER" >/dev/null 2>&1 || true' EXIT

: > messungen/lasttest-api.log
start_api

{
  echo "=== Aufbau ==="
  echo "Kopie: $KOPIE"
  echo "Container: $CONTAINER (Port $PORT, DB $DB, Pruef-DB $DB_TEST)"
  if [ -n "$RWI_ADRESSE" ]; then
    echo "API: $BASIS, MeetYourStreet__RwiAdresse=$RWI_ADRESSE"
  else
    echo "API: $BASIS, MeetYourStreet__RwiAdresse nicht gesetzt"
  fi
  echo "Ort: $(cat messungen/lasttest-ort-id.txt)"
  echo -n "Veroeffentlichte Beitraege des Ortes: "
  docker exec "$CONTAINER" psql -U mys -d "$DB" -t -A \
    -c "SELECT count(*) FROM beitrag WHERE ort_id = '$(cat messungen/lasttest-ort-id.txt)' AND zustand = 'veroeffentlicht' AND veroeffentlicht_am IS NOT NULL;"
  echo
  echo "=== NFA-02 Leser (200 gleichzeitig, limit=50) ==="
  bash messungen/lasttest-leser.sh
  echo
  echo "=== Zusatz zur Eingrenzung: 50 gleichzeitige Leser (nicht NFA-02-Soll) ==="
  stop_api
  sleep 3
  start_api
  PARALLEL=50 bash messungen/lasttest-leser.sh
  echo
  if [ -n "$RWI_ADRESSE" ]; then
    echo "=== NFA-02 Schreiber (20/s, mit RWI) ==="
  else
    echo "=== NFA-02 Schreiber (20/s, ohne RWI) ==="
  fi
  stop_api
  sleep 3
  start_api
  bash messungen/lasttest-schreiber.sh
  echo
  echo "=== Gegenprobe: unveroeffentlichte Testbeitraege nach dem Lauf ==="
  docker exec "$CONTAINER" psql -U mys -d "$DB" -t -A \
    -c "SELECT count(*) FROM beitrag WHERE idempotenz_schluessel LIKE 'last-%' AND zustand <> 'veroeffentlicht';"
} > messungen/lasttest-rohausgabe.txt 2>&1

stop_api
docker rm -f "$CONTAINER" >/dev/null 2>&1 || true
trap - EXIT
echo "Lasttest abgeschlossen: messungen/lasttest-rohausgabe.txt"
