#!/bin/sh
# WP-08a (MYS-08-01): Messdatenbank mys_mess im Container mys-mys-db-1 neu aufsetzen.
# Verwirft eine vorhandene mys_mess und legt sie frisch an (wiederholbar).
# Legt einen synthetischen Ort, ein synthetisches Konto und 1.000 veroeffentlichte
# Beitraege dieses Ortes an. Schreibt die Ort-GUID nach messungen/ort-id.txt.
# Aufruf: sh messungen/setup-messdb.sh
set -eu

CONTAINER=mys-mys-db-1
DB=mys_mess
PASSWORT=mys_mess_lokal
ORT_ID_DATEI=messungen/ort-id.txt

docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "ALTER USER mys PASSWORD '$PASSWORT';" >/dev/null
docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "DROP DATABASE IF EXISTS $DB WITH (FORCE);" >/dev/null
docker exec "$CONTAINER" psql -U mys -d postgres -v ON_ERROR_STOP=1 \
  -c "CREATE DATABASE $DB;" >/dev/null
docker exec -i "$CONTAINER" psql -U mys -d "$DB" -v ON_ERROR_STOP=1 \
  < db/mys-schema.sql >/dev/null

ORT_ID=$(docker exec -i "$CONTAINER" psql -U mys -d "$DB" -q -t -A -v ON_ERROR_STOP=1 <<'SQL'
WITH o AS (
  INSERT INTO ort (geonames_id, land, name, name_normalisiert, feature_class, feature_code,
                   anker_lat, anker_lon, raster_zelle, umkreis_m, gueltig_von, zuletzt_gesehen_am)
  VALUES ('MESS-ORT-1', 'DE', 'Messort', 'messort', 'P', 'PPL', 50.0, 8.0, 'messzelle', 5000, now(), now())
  RETURNING ort_id
), k AS (
  INSERT INTO konto (betriebsart, email, email_normalisiert, anzeigename, passwort_hash,
                     passwort_geaendert_am, sicherheits_stempel, ort_id, ortszugehoerigkeit_status,
                     zustand, erstellt_am)
  SELECT 'eigenstaendig', 'messkonto@example.test', 'messkonto@example.test', 'Messkonto',
         'mess-hash', now(), 'mess-stempel', o.ort_id, 'bestaetigt', 'aktiv', now()
  FROM o
  RETURNING konto_id, ort_id
)
INSERT INTO beitrag (verfasser_konto_id, ort_id, art, text, zustand, veroeffentlichungs_status,
                     veroeffentlicht_am, widerruf_status, idempotenz_schluessel, erstellt_am,
                     zuletzt_geaendert_am)
SELECT k.konto_id, k.ort_id, 'aushang',
       'Messbeitrag Nummer ' || g || ' fuer die Pinnwandmessung (synthetisch).',
       'veroeffentlicht', 'veroeffentlicht',
       now() - (g || ' minutes')::interval,
       'nicht_erforderlich', 'mess-' || g, now(), now()
FROM k, generate_series(1, 1000) AS g;
SELECT ort_id FROM ort WHERE geonames_id = 'MESS-ORT-1';
SQL
)

echo "$ORT_ID" > "$ORT_ID_DATEI"
echo "Ort: $ORT_ID"
echo -n "Veroeffentlichte Beitraege des Ortes: "
docker exec "$CONTAINER" psql -U mys -d "$DB" -t -A \
  -c "SELECT count(*) FROM beitrag WHERE ort_id = '$ORT_ID' AND zustand = 'veroeffentlicht' AND veroeffentlicht_am IS NOT NULL;"
