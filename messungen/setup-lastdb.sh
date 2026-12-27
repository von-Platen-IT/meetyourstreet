#!/usr/bin/env bash
# WP-08e (MYS-08-09): Lasttest-Datenbank mys_last im eigenen Container mys-probe-last-db
# neu aufsetzen. Legt einen synthetischen Ort, ein synthetisches Konto, 1.000
# veroeffentlichte Beitraege und eine Sitzung mit bekanntem Schluessel an.
# Schreibt Ort-GUID und Sitzungsschluessel nach messungen/.
# Aufruf: bash messungen/setup-lastdb.sh
set -euo pipefail
cd "$(dirname "$0")/.."

CONTAINER=${LASTTEST_CONTAINER:-mys-probe-last-db}
DB=${LASTTEST_DB:-mys_last}
PASSWORT=${LASTTEST_PASSWORT:-mys_last_lokal}
TOKEN=${LASTTEST_TOKEN:-lasttest-sitzung-0123456789abcdef0123456789abcdef}
ORT_ID_DATEI=messungen/lasttest-ort-id.txt
TOKEN_DATEI=messungen/lasttest-token.txt

docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "ALTER USER mys PASSWORD '$PASSWORT';" >/dev/null
docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "DROP DATABASE IF EXISTS $DB WITH (FORCE);" >/dev/null
docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "CREATE DATABASE $DB;" >/dev/null
docker exec -i "$CONTAINER" psql -U mys -d "$DB" -v ON_ERROR_STOP=1 \
  < db/mys-schema.sql >/dev/null

ORT_ID=$(docker exec -i "$CONTAINER" psql -U mys -d "$DB" -q -t -A -v ON_ERROR_STOP=1 <<SQL
WITH o AS (
  INSERT INTO ort (geonames_id, land, name, name_normalisiert, feature_class, feature_code,
                   anker_lat, anker_lon, raster_zelle, umkreis_m, gueltig_von, zuletzt_gesehen_am)
  VALUES ('LAST-ORT-1', 'DE', 'Lastort', 'lastort', 'P', 'PPL', 50.0, 8.0, 'lastzelle', 5000, now(), now())
  RETURNING ort_id
), k AS (
  INSERT INTO konto (betriebsart, email, email_normalisiert, anzeigename, passwort_hash,
                     passwort_geaendert_am, sicherheits_stempel, ort_id, ortszugehoerigkeit_status,
                     zustand, erstellt_am)
  SELECT 'eigenstaendig', 'lastkonto@example.test', 'lastkonto@example.test', 'Lastkonto',
         'last-hash', now(), 'last-stempel', o.ort_id, 'bestaetigt', 'aktiv', now()
  FROM o
  RETURNING konto_id, ort_id
), b AS (
  INSERT INTO beitrag (verfasser_konto_id, ort_id, art, text, zustand, veroeffentlichungs_status,
                       veroeffentlicht_am, widerruf_status, idempotenz_schluessel, erstellt_am,
                       zuletzt_geaendert_am)
  SELECT k.konto_id, k.ort_id, 'aushang',
         'Lastbeitrag Nummer ' || g || ' fuer die Pinnwandmessung (synthetisch).',
         'veroeffentlicht', 'veroeffentlicht',
         now() - (g || ' minutes')::interval,
         'nicht_erforderlich', 'last-seed-' || g, now(), now()
  FROM k, generate_series(1, 1000) AS g
), s AS (
  INSERT INTO sitzung (konto_id, schluessel_hash, geraet_kennung, erstellt_am, zuletzt_gesehen_am, gueltig_bis)
  SELECT k.konto_id, encode(sha256(convert_to('$TOKEN', 'UTF8')), 'hex'), 'lasttest',
         now(), now(), now() + interval '1 day'
  FROM k
)
SELECT ort_id FROM o;
SQL
)

echo "$ORT_ID" > "$ORT_ID_DATEI"
echo "$TOKEN" > "$TOKEN_DATEI"
echo "Ort: $ORT_ID"
echo -n "Veroeffentlichte Beitraege des Ortes: "
docker exec "$CONTAINER" psql -U mys -d "$DB" -t -A \
  -c "SELECT count(*) FROM beitrag WHERE ort_id = '$ORT_ID' AND zustand = 'veroeffentlicht' AND veroeffentlicht_am IS NOT NULL;"
echo -n "Sitzungen: "
docker exec "$CONTAINER" psql -U mys -d "$DB" -t -A -c "SELECT count(*) FROM sitzung;"
