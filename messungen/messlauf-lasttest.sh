#!/usr/bin/env bash
# WP-08e (MYS-08-09): Gesamtlauf Lasttest NFA-02.
# Kopiert das Projekt nach ~/mys-verbraucherprobe/lasttest/mys, startet einen eigenen
# Container mys-probe-last-db (Port 5437, DB mys_last, Pruef-DB mys_last_test), baut die
# Kopie im Release-Modus, startet Mys.Api auf 127.0.0.1:5098 ohne RwiAdresse und fuehrt
# Leser- und Schreibermessung aus. Danach API und Container stoppen und entfernen.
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

mkdir -p "$(dirname "$KOPIE")"
rsync -a --delete --exclude bin --exclude obj --exclude .git "$REPO/" "$KOPIE/"

docker rm -f "$CONTAINER" >/dev/null 2>&1 || true
docker run -d --name "$CONTAINER" \
  -e POSTGRES_DB="$DB" -e POSTGRES_USER=mys -e POSTGRES_PASSWORD=mys_last_lokal \
  -p "127.0.0.1:$PORT:5432" postgres:19 >/dev/null

for _ in $(seq 1 30); do
  if docker exec "$CONTAINER" pg_isready -U mys -d "$DB" >/dev/null 2>&1; then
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
export ConnectionStrings__Mys="Host=127.0.0.1;Port=$PORT;Database=$DB;Username=mys;Password=mys_last_lokal"
unset MeetYourStreet__RwiAdresse || true

dotnet "$KOPIE/src/Mys.Api/bin/Release/net10.0/Mys.Api.dll" > messungen/lasttest-api.log 2>&1 &
API_PID=$!
trap 'kill "$API_PID" 2>/dev/null || true; docker rm -f "$CONTAINER" >/dev/null 2>&1 || true' EXIT

CODE=000
for _ in $(seq 1 30); do
  CODE=$(curl -s -o /dev/null -w '%{http_code}' "$BASIS/api/mys/v1/meta" || true)
  if [ "$CODE" = "200" ]; then
    break
  fi
  sleep 1
done
if [ "$CODE" != "200" ]; then
  echo "Mys.Api nicht erreichbar (HTTP $CODE). Siehe messungen/lasttest-api.log." >&2
  exit 1
fi

{
  echo "=== Aufbau ==="
  echo "Kopie: $KOPIE"
  echo "Container: $CONTAINER (Port $PORT, DB $DB, Pruef-DB $DB_TEST)"
  echo "API: $BASIS, MeetYourStreet__RwiAdresse nicht gesetzt"
  echo "Ort: $(cat messungen/lasttest-ort-id.txt)"
  echo -n "Veroeffentlichte Beitraege des Ortes: "
  docker exec "$CONTAINER" psql -U mys -d "$DB" -t -A \
    -c "SELECT count(*) FROM beitrag WHERE ort_id = '$(cat messungen/lasttest-ort-id.txt)' AND zustand = 'veroeffentlicht' AND veroeffentlicht_am IS NOT NULL;"
  echo
  echo "=== NFA-02 Leser (200 gleichzeitig, limit=50) ==="
  bash messungen/lasttest-leser.sh
  echo
  echo "=== NFA-02 Schreiber (20/s, ohne RWI) ==="
  bash messungen/lasttest-schreiber.sh
  echo
  echo "=== Gegenprobe: unveroeffentlichte Testbeitraege nach dem Lauf ==="
  docker exec "$CONTAINER" psql -U mys -d "$DB" -t -A \
    -c "SELECT count(*) FROM beitrag WHERE idempotenz_schluessel LIKE 'last-%' AND zustand <> 'veroeffentlicht';"
} > messungen/lasttest-rohausgabe.txt 2>&1

kill "$API_PID" 2>/dev/null || true
wait "$API_PID" 2>/dev/null || true
docker rm -f "$CONTAINER" >/dev/null 2>&1 || true
trap - EXIT
echo "Lasttest abgeschlossen: messungen/lasttest-rohausgabe.txt"
