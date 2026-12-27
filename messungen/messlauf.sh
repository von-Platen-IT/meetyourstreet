#!/bin/sh
# WP-08a Messlauf (MYS-08-01). Setzt die Messdatenbank mys_mess neu auf, startet Mys.Api
# (Release-Build) auf 127.0.0.1:5080 ohne RwiAdresse und fuehrt NFA-01, NFA-03 und NFA-04 aus.
# Vollstaendige Rohausgabe: messungen/rohausgabe.txt; API-Protokoll: messungen/api.log.
# Aufruf: sh messungen/messlauf.sh
set -eu

cd "$(dirname "$0")/.."
mkdir -p messungen

sh messungen/setup-messdb.sh > messungen/setup.log 2>&1

export MeetYourStreet__Heimatadresse=http://127.0.0.1:5080
export ASPNETCORE_URLS=http://127.0.0.1:5080
export ConnectionStrings__Mys="Host=127.0.0.1;Port=5435;Database=mys_mess;Username=mys;Password=mys_mess_lokal"

dotnet src/Mys.Api/bin/Release/net10.0/Mys.Api.dll > messungen/api.log 2>&1 &
API_PID=$!
trap 'kill "$API_PID" 2>/dev/null || true' EXIT

i=0
while [ "$i" -lt 30 ]; do
  CODE=$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5080/api/mys/v1/meta || true)
  if [ "$CODE" = "200" ]; then
    break
  fi
  sleep 1
  i=$((i + 1))
done
if [ "$CODE" != "200" ]; then
  echo "Mys.Api nicht erreichbar (HTTP $CODE). Siehe messungen/api.log." >&2
  exit 1
fi

{
  echo "=== Setup ==="
  cat messungen/setup.log
  echo
  echo "=== NFA-01 Pinnwand ==="
  sh messungen/nfa-01-pinnwand.sh
  echo
  echo "=== NFA-01 Pinnwand limit=50 ==="
  sh messungen/nfa-01-pinnwand-limit50.sh
  echo
  echo "=== NFA-03 Erste Anzeige ==="
  sh messungen/nfa-03-erste-anzeige.sh
  echo
  echo "=== NFA-03 Erste Anzeige komprimiert ==="
  sh messungen/nfa-03-erste-anzeige-komprimiert.sh
  echo
  echo "=== NFA-04 Fremde Server ==="
  sh messungen/nfa-04-fremde-server.sh
  echo
  echo "=== RWI-Erreichbarkeit ==="
  echo "Container mit 'rwi' im Namen:"
  docker ps --format '{{.Names}}' | grep -i rwi || true
  echo "RWI-Webdienst nicht erreichbar (nur rwi-postgres) -> RWI-Anteil offen."
} > messungen/rohausgabe.txt 2>&1

kill "$API_PID" 2>/dev/null || true
wait "$API_PID" 2>/dev/null || true
trap - EXIT
echo "Messlauf abgeschlossen: messungen/rohausgabe.txt"
