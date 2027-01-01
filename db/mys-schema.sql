-- MeetYourStreet · db/mys-schema.sql
-- Ausfuehrbare Form von datastructure.md (Teil 1: Ortskatalog, Teil 2: Konten).
-- PostgreSQL 19; uuidv7() ist nativ verfuegbar (geprueft am 24.12.2026).
-- Gegenprobe in beide Richtungen: jede Spalte in datastructure.md und hier.

BEGIN;

-- ---------------------------------------------------------------------------
-- ort: Ortskatalog
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ort (
    ort_id              uuid PRIMARY KEY DEFAULT uuidv7(),
    geonames_id         text,
    land                text NOT NULL CHECK (land ~ '^[A-Z]{2}$'),
    name                text NOT NULL,
    name_normalisiert   text NOT NULL,
    feature_class       text NOT NULL,
    feature_code        text NOT NULL,
    admin1_code         text,
    admin1_name         text,
    admin2_code         text,
    admin2_name         text,
    admin3_code         text,
    admin3_name         text,
    admin4_code         text,
    admin4_name         text,
    hauptort_id         uuid REFERENCES ort (ort_id),
    anker_lat           double precision NOT NULL CHECK (anker_lat BETWEEN -90 AND 90),
    anker_lon           double precision NOT NULL CHECK (anker_lon BETWEEN -180 AND 180),
    raster_zelle        text NOT NULL,
    umkreis_m           integer NOT NULL CHECK (umkreis_m > 0),
    gueltig_von         timestamptz NOT NULL,
    gueltig_bis         timestamptz,
    zuletzt_gesehen_am  timestamptz NOT NULL
);

-- geonames_id ist eindeutig, soweit vorhanden.
CREATE UNIQUE INDEX IF NOT EXISTS ux_ort_geonames_id ON ort (geonames_id) WHERE geonames_id IS NOT NULL;
-- Suchwege: Land + normalisierter Name, Name, Rasterzelle.
CREATE INDEX IF NOT EXISTS ix_ort_land_name ON ort (land, name_normalisiert);
CREATE INDEX IF NOT EXISTS ix_ort_name ON ort (name_normalisiert);
CREATE INDEX IF NOT EXISTS ix_ort_raster ON ort (raster_zelle);

-- ---------------------------------------------------------------------------
-- ort_plz: Zuordnung Ort <-> Postleitzahl (n:m), auch offene Zeilen
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ort_plz (
    ort_plz_id          uuid PRIMARY KEY DEFAULT uuidv7(),
    ort_id              uuid REFERENCES ort (ort_id),
    land                text NOT NULL CHECK (land ~ '^[A-Z]{2}$'),
    plz                 text NOT NULL,
    zuordnung_status    text NOT NULL CHECK (zuordnung_status IN ('automatisch', 'manuell', 'offen')),
    zuordnung_hinweis   text,
    quell_schluessel    text NOT NULL,
    quell_fassung       text NOT NULL,
    gueltig_von         timestamptz NOT NULL,
    gueltig_bis         timestamptz,
    zuletzt_gesehen_am  timestamptz NOT NULL,
    -- Offene Zeile: ort_id leer und Status offen; zugeordnete Zeile: ort_id gesetzt.
    CHECK ((ort_id IS NULL AND zuordnung_status = 'offen')
        OR (ort_id IS NOT NULL AND zuordnung_status IN ('automatisch', 'manuell')))
);

-- Eindeutigkeit: zugeordnete Zeilen (ort_id, land, plz); offene Zeilen (land, plz, quell_schluessel).
CREATE UNIQUE INDEX IF NOT EXISTS ux_ort_plz_zuordnung ON ort_plz (ort_id, land, plz) WHERE ort_id IS NOT NULL;
CREATE UNIQUE INDEX IF NOT EXISTS ux_ort_plz_offen ON ort_plz (land, plz, quell_schluessel) WHERE ort_id IS NULL;
-- Suchwege: Land + PLZ, Ort, offene Zuordnungen.
CREATE INDEX IF NOT EXISTS ix_ort_plz_land_plz ON ort_plz (land, plz);
CREATE INDEX IF NOT EXISTS ix_ort_plz_ort ON ort_plz (ort_id);
CREATE INDEX IF NOT EXISTS ix_ort_plz_status ON ort_plz (zuordnung_status, land, plz);

-- Laenderuebereinstimmung: ort_plz.land muss zu ort.land passen, sobald ort_id gesetzt ist.
CREATE OR REPLACE FUNCTION mys_ort_plz_land_pruefen() RETURNS trigger AS $$
BEGIN
    IF NEW.ort_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM ort WHERE ort_id = NEW.ort_id AND land = NEW.land
    ) THEN
        RAISE EXCEPTION 'ort_plz.land muss mit ort.land uebereinstimmen';
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_ort_plz_land ON ort_plz;
CREATE TRIGGER trg_ort_plz_land
    BEFORE INSERT OR UPDATE ON ort_plz
    FOR EACH ROW EXECUTE FUNCTION mys_ort_plz_land_pruefen();

-- ---------------------------------------------------------------------------
-- ort_nachbar: abgeleitete Nachbarorte je Ort
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ort_nachbar (
    ort_id          uuid NOT NULL REFERENCES ort (ort_id),
    nachbar_ort_id  uuid NOT NULL REFERENCES ort (ort_id),
    entfernung_m    integer NOT NULL CHECK (entfernung_m >= 0),
    rang            integer NOT NULL CHECK (rang >= 1),
    berechnet_am    timestamptz NOT NULL,
    quell_fassung   text NOT NULL,
    PRIMARY KEY (ort_id, nachbar_ort_id),
    -- Selbstverweis wird abgewiesen.
    CHECK (ort_id <> nachbar_ort_id)
);

CREATE INDEX IF NOT EXISTS ix_ort_nachbar_entfernung ON ort_nachbar (ort_id, entfernung_m, nachbar_ort_id);
CREATE INDEX IF NOT EXISTS ix_ort_nachbar_rang ON ort_nachbar (ort_id, rang);

-- ---------------------------------------------------------------------------
-- ort_quelle: stabile Quellenzuordnung (Quelle + Quellschluessel -> Ort)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ort_quelle (
    ort_quelle_id       uuid PRIMARY KEY DEFAULT uuidv7(),
    ort_id              uuid NOT NULL REFERENCES ort (ort_id),
    quelle              text NOT NULL,
    quell_schluessel    text NOT NULL,
    quell_fassung       text NOT NULL,
    gueltig_von         timestamptz NOT NULL,
    gueltig_bis         timestamptz,
    zuletzt_gesehen_am  timestamptz NOT NULL
);

-- Eindeutig: (quelle, quell_schluessel) fuer aktive Zuordnungen.
CREATE UNIQUE INDEX IF NOT EXISTS ux_ort_quelle_aktiv ON ort_quelle (quelle, quell_schluessel) WHERE gueltig_bis IS NULL;
CREATE INDEX IF NOT EXISTS ix_ort_quelle_quelle_schluessel ON ort_quelle (quelle, quell_schluessel);

-- ---------------------------------------------------------------------------
-- konto: Konto (datastructure.md Teil 2 § 14)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS konto (
    konto_id                    uuid PRIMARY KEY DEFAULT uuidv7(),
    betriebsart                 text NOT NULL CHECK (betriebsart IN ('eigenstaendig', 'wirt')),
    email                       text,
    email_normalisiert          text,
    email_bestaetigt_am         timestamptz,
    anzeigename                 text,
    passwort_hash               text,
    passwort_geaendert_am       timestamptz,
    sicherheits_stempel         text,
    ort_id                      uuid REFERENCES ort (ort_id),
    ortszugehoerigkeit_status   text CHECK (ortszugehoerigkeit_status IN ('unbestaetigt', 'bestaetigt', 'abgelehnt')),
    zustand                     text NOT NULL CHECK (zustand IN ('aktiv', 'gesperrt', 'geloescht')),
    gesperrt_am                 timestamptz,
    sperrgrund                  text,
    geloescht_am                timestamptz,
    erstellt_am                 timestamptz NOT NULL,
    zuletzt_angemeldet_am       timestamptz,
    benachrichtigungen_gesehen_am timestamptz,
    -- Pflichtfelder, solange das Konto nicht geloescht ist.
    CHECK (zustand = 'geloescht' OR anzeigename IS NOT NULL),
    CHECK (zustand = 'geloescht' OR sicherheits_stempel IS NOT NULL),
    CHECK (zustand = 'geloescht' OR ort_id IS NOT NULL),
    CHECK (zustand = 'geloescht' OR ortszugehoerigkeit_status IS NOT NULL),
    -- Lokale Konten brauchen E-Mail und Passwort-Hash, solange sie nicht geloescht sind.
    CHECK (zustand = 'geloescht' OR betriebsart <> 'eigenstaendig'
        OR (email IS NOT NULL AND email_normalisiert IS NOT NULL
            AND passwort_hash IS NOT NULL AND passwort_geaendert_am IS NOT NULL)),
    -- Bei wirt bleibt der Passwort-Hash leer; E-Mail-Bestaetigung gibt es dort nicht.
    CHECK (betriebsart = 'eigenstaendig' OR passwort_hash IS NULL),
    CHECK (betriebsart = 'eigenstaendig' OR passwort_geaendert_am IS NULL),
    CHECK (betriebsart = 'eigenstaendig' OR email_bestaetigt_am IS NULL),
    -- Sperre und Loeschung nur im passenden Zustand.
    CHECK (gesperrt_am IS NULL OR zustand = 'gesperrt'),
    CHECK (sperrgrund IS NULL OR zustand = 'gesperrt'),
    CHECK ((zustand = 'geloescht') = (geloescht_am IS NOT NULL))
);

-- E-Mail eindeutig nur fuer lokale Konten, soweit nicht leer (M02).
CREATE UNIQUE INDEX IF NOT EXISTS ux_konto_email_normalisiert
    ON konto (email_normalisiert)
    WHERE betriebsart = 'eigenstaendig' AND email_normalisiert IS NOT NULL;
-- Suchweg: Nachbarn eines Ortes (bestaetigte Ortszugehoerigkeit).
CREATE INDEX IF NOT EXISTS ix_konto_ort_status ON konto (ort_id, ortszugehoerigkeit_status);

-- ---------------------------------------------------------------------------
-- konto_bestaetigung: laufende Bestaetigungen (datastructure.md Teil 2 § 15)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS konto_bestaetigung (
    bestaetigung_id uuid PRIMARY KEY DEFAULT uuidv7(),
    konto_id        uuid NOT NULL REFERENCES konto (konto_id),
    ort_id          uuid REFERENCES ort (ort_id),
    zweck           text NOT NULL CHECK (zweck IN ('email_bestaetigung', 'passwort_reset', 'ortszugehoerigkeit')),
    weg             text CHECK (weg IS NULL OR weg IN ('buergschaft', 'postkarte', 'muendlich', 'email')),
    token_hash      text,
    kennzeichen     text,
    gueltig_bis     timestamptz NOT NULL,
    verbraucht_am   timestamptz,
    erstellt_am     timestamptz NOT NULL,
    hinweis         text,
    -- Ortsbestaetigung ist an die ort_id gebunden.
    CHECK (zweck <> 'ortszugehoerigkeit' OR ort_id IS NOT NULL)
);

-- Token-Hash eindeutig, soweit nicht leer.
CREATE UNIQUE INDEX IF NOT EXISTS ux_konto_bestaetigung_token_hash
    ON konto_bestaetigung (token_hash)
    WHERE token_hash IS NOT NULL;
CREATE INDEX IF NOT EXISTS ix_konto_bestaetigung_konto_zweck ON konto_bestaetigung (konto_id, zweck);

-- ---------------------------------------------------------------------------
-- sitzung: angemeldete Sitzungen je Geraet (datastructure.md Teil 2 § 16)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS sitzung (
    sitzung_id          uuid PRIMARY KEY DEFAULT uuidv7(),
    konto_id            uuid NOT NULL REFERENCES konto (konto_id),
    schluessel_hash     text NOT NULL,
    geraet_kennung      text,
    erstellt_am         timestamptz NOT NULL,
    zuletzt_gesehen_am  timestamptz NOT NULL,
    gueltig_bis         timestamptz NOT NULL,
    widerrufen_am       timestamptz,
    widerrufen_grund    text
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_sitzung_schluessel_hash ON sitzung (schluessel_hash);
CREATE INDEX IF NOT EXISTS ix_sitzung_konto_erstellt ON sitzung (konto_id, erstellt_am);

-- ---------------------------------------------------------------------------
-- rolle und konto_rolle: Rechte und Rollen (datastructure.md Teil 2 § 17)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS rolle (
    rolle_id      uuid PRIMARY KEY DEFAULT uuidv7(),
    name          text NOT NULL,
    beschreibung  text
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_rolle_name ON rolle (name);

CREATE TABLE IF NOT EXISTS konto_rolle (
    konto_id    uuid NOT NULL REFERENCES konto (konto_id),
    rolle_id    uuid NOT NULL REFERENCES rolle (rolle_id),
    gueltig_von timestamptz NOT NULL,
    gueltig_bis timestamptz,
    PRIMARY KEY (konto_id, rolle_id, gueltig_von)
);

CREATE INDEX IF NOT EXISTS ix_konto_rolle_konto_gueltig ON konto_rolle (konto_id, gueltig_bis);

-- ---------------------------------------------------------------------------
-- konto_extern: externe Kennung fuer fremde Benutzerverwaltungen (§ 18)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS konto_extern (
    konto_extern_id uuid PRIMARY KEY DEFAULT uuidv7(),
    konto_id        uuid NOT NULL REFERENCES konto (konto_id),
    quelle          text NOT NULL,
    externe_kennung text NOT NULL,
    gueltig_von     timestamptz NOT NULL,
    gueltig_bis     timestamptz
);

-- Eindeutig: (quelle, externe_kennung) fuer aktive Zuordnungen.
CREATE UNIQUE INDEX IF NOT EXISTS ux_konto_extern_aktiv
    ON konto_extern (quelle, externe_kennung)
    WHERE gueltig_bis IS NULL;
CREATE INDEX IF NOT EXISTS ix_konto_extern_quelle_kennung ON konto_extern (quelle, externe_kennung);

-- ---------------------------------------------------------------------------
-- beitrag: oeffentlicher Beitrag, Antwort oder Ausgangspunkt (datastructure.md Teil 3 § 26)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS beitrag (
    beitrag_id                  uuid PRIMARY KEY DEFAULT uuidv7(),
    verfasser_konto_id          uuid REFERENCES konto (konto_id),
    ort_id                      uuid NOT NULL REFERENCES ort (ort_id),
    art                         text NOT NULL DEFAULT 'nicht_bestimmt',
    kreis                       text NOT NULL DEFAULT 'nachbarschaft' CHECK (kreis IN ('heimatort', 'nachbarschaft')),
    ort_nennung                 text,
    geo_lat                     double precision,
    geo_lon                     double precision,
    zeitpunkt_am                timestamptz,
    text                        text,
    elternbeitrag_id            uuid REFERENCES beitrag (beitrag_id),
    zustand                     text NOT NULL CHECK (zustand IN ('entwurf', 'unveroeffentlicht', 'veroeffentlicht', 'widerrufen', 'geloescht')),
    veroeffentlichungs_status   text NOT NULL CHECK (veroeffentlichungs_status IN ('nicht_indexiert', 'indexiert', 'veroeffentlicht', 'fehlgeschlagen')),
    veroeffentlicht_am          timestamptz,
    bearbeitet_am               timestamptz,
    widerrufen_am               timestamptz,
    geloescht_am                timestamptz,
    rwi_kennung                 text,
    rwi_adresse                 text,
    rwi_veroeffentlicht_am      timestamptz,
    rwi_widerrufen_am           timestamptz,
    widerruf_status             text NOT NULL CHECK (widerruf_status IN ('nicht_erforderlich', 'ausstehend', 'bestaetigt', 'fehlgeschlagen')),
    idempotenz_schluessel       text,
    erstellt_am                 timestamptz NOT NULL,
    zuletzt_geaendert_am        timestamptz NOT NULL,
    -- Verfasser und Text sind Pflicht, solange der Beitrag nicht widerrufen oder geloescht ist (M09, ZM5).
    CHECK (zustand IN ('widerrufen', 'geloescht') OR verfasser_konto_id IS NOT NULL),
    CHECK (zustand IN ('widerrufen', 'geloescht') OR text IS NOT NULL),
    -- Textlaenge 10-2000 Zeichen (M06); bei Widerruf/Loeschung geleert.
    CHECK (text IS NULL OR char_length(text) BETWEEN 10 AND 2000),
    -- Freiwillige Ortsangabe: leer oder 1-120 Zeichen (E-MYS-139).
    CHECK (ort_nennung IS NULL OR char_length(ort_nennung) BETWEEN 1 AND 120),
    -- Freiwilliger Standort: nur beide zusammen, Wertebereiche (E-MYS-139).
    CHECK ((geo_lat IS NULL) = (geo_lon IS NULL)),
    CHECK (geo_lat IS NULL OR geo_lat BETWEEN -90 AND 90),
    CHECK (geo_lon IS NULL OR geo_lon BETWEEN -180 AND 180),
    -- Zeit des Aushangs: optional, Bereich 2000-01-01 bis 2100-01-01 (E-MYS-139).
    CHECK (zeitpunkt_am IS NULL OR (zeitpunkt_am >= '2000-01-01T00:00:00Z' AND zeitpunkt_am <= '2100-01-01T00:00:00Z')),
    -- Anlegeschluessel ist Pflicht, solange der Beitrag aktiv ist; bei Widerruf/Loeschung entfernt.
    CHECK (zustand IN ('widerrufen', 'geloescht') OR idempotenz_schluessel IS NOT NULL),
    -- Zeitpunkte passend zum Zustand.
    CHECK (zustand <> 'veroeffentlicht' OR veroeffentlicht_am IS NOT NULL),
    CHECK (zustand <> 'widerrufen' OR widerrufen_am IS NOT NULL),
    CHECK (zustand <> 'geloescht' OR geloescht_am IS NOT NULL)
);

-- Suchwege (datastructure.md § 31).
CREATE INDEX IF NOT EXISTS ix_beitrag_pinnwand ON beitrag (ort_id, zustand, veroeffentlicht_am, beitrag_id);
CREATE INDEX IF NOT EXISTS ix_beitrag_zeitachse ON beitrag (ort_id, veroeffentlicht_am, beitrag_id);
CREATE INDEX IF NOT EXISTS ix_beitrag_art ON beitrag (ort_id, art, veroeffentlicht_am, beitrag_id);
CREATE INDEX IF NOT EXISTS ix_beitrag_antworten ON beitrag (elternbeitrag_id, erstellt_am, beitrag_id);
CREATE INDEX IF NOT EXISTS ix_beitrag_abgleich ON beitrag (veroeffentlichungs_status, zuletzt_geaendert_am);
-- Idempotenz: Anlegeschluessel eindeutig fuer aktive Beitraege.
CREATE UNIQUE INDEX IF NOT EXISTS ux_beitrag_idempotenz_aktiv
    ON beitrag (idempotenz_schluessel)
    WHERE idempotenz_schluessel IS NOT NULL AND zustand NOT IN ('widerrufen', 'geloescht');
-- rwi_kennung eindeutig, soweit nicht leer.
CREATE UNIQUE INDEX IF NOT EXISTS ux_beitrag_rwi_kennung
    ON beitrag (rwi_kennung)
    WHERE rwi_kennung IS NOT NULL;

-- ---------------------------------------------------------------------------
-- anlege_schutz: befristeter Idempotenz-Nachweis nach Entfernen der Verfasserzuordnung
-- (datastructure.md § 26, IDEMPOTENZ-01)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS anlege_schutz (
    idempotenz_schluessel  text PRIMARY KEY,
    gueltig_bis            timestamptz NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_anlege_schutz_gueltig_bis ON anlege_schutz (gueltig_bis);

-- ---------------------------------------------------------------------------
-- kontaktanfrage: Kontaktanfrage nach M23 (datastructure.md Teil 4 § 37)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS kontaktanfrage (
    kontaktanfrage_id  uuid PRIMARY KEY DEFAULT uuidv7(),
    von_konto_id       uuid NOT NULL REFERENCES konto (konto_id),
    an_konto_id        uuid NOT NULL REFERENCES konto (konto_id),
    bezug_beitrag_id   uuid REFERENCES beitrag (beitrag_id),
    zustand            text NOT NULL CHECK (zustand IN ('offen', 'angenommen', 'abgelehnt', 'zurueckgezogen', 'beendet')),
    erstellt_am        timestamptz NOT NULL,
    beantwortet_am     timestamptz,
    beendet_am         timestamptz,
    hinweis            text,
    -- Absender und Empfaenger sind verschieden.
    CHECK (von_konto_id <> an_konto_id),
    -- Beantwortet ist gesetzt, sobald angenommen oder abgelehnt wurde.
    CHECK (zustand NOT IN ('angenommen', 'abgelehnt') OR beantwortet_am IS NOT NULL),
    -- Beendet ist gesetzt, sobald beendet wurde.
    CHECK (zustand <> 'beendet' OR beendet_am IS NOT NULL)
);

-- Eindeutig: aktive (offene) Anfrage je (von_konto_id, an_konto_id, bezug_beitrag_id).
-- COALESCE macht auch einen leeren Bezug eindeutig (NULL waere sonst mehrfach erlaubt).
CREATE UNIQUE INDEX IF NOT EXISTS ux_kontaktanfrage_offen
    ON kontaktanfrage (von_konto_id, an_konto_id, COALESCE(bezug_beitrag_id, '00000000-0000-0000-0000-000000000000'::uuid))
    WHERE zustand = 'offen';
-- Suchwege (datastructure.md § 45).
CREATE INDEX IF NOT EXISTS ix_kontaktanfrage_an ON kontaktanfrage (an_konto_id, zustand, erstellt_am, kontaktanfrage_id);
CREATE INDEX IF NOT EXISTS ix_kontaktanfrage_von ON kontaktanfrage (von_konto_id, zustand, erstellt_am, kontaktanfrage_id);
-- Kontaktliste (MYS-13-07, datastructure.md § 60): angenommene Anfragen je Richtung.
CREATE INDEX IF NOT EXISTS ix_kontaktanfrage_angenommen ON kontaktanfrage (von_konto_id, an_konto_id) WHERE zustand = 'angenommen';

-- ---------------------------------------------------------------------------
-- initiative und initiative_mitglied (datastructure.md Teil 4 § 40; M33, M37)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS initiative (
    initiative_id        uuid PRIMARY KEY DEFAULT uuidv7(),
    ursprung_beitrag_id  uuid NOT NULL UNIQUE REFERENCES beitrag (beitrag_id),
    titel                text NOT NULL CHECK (char_length(titel) > 0),
    ziel                 text NOT NULL CHECK (char_length(ziel) > 0),
    zustand              text NOT NULL CHECK (zustand IN ('aktiv', 'abgeschlossen', 'geschlossen')),
    leitung_konto_id     uuid NOT NULL REFERENCES konto (konto_id),
    erstellt_am          timestamptz NOT NULL,
    abgeschlossen_am     timestamptz,
    geschlossen_am       timestamptz,
    ergebnis_beitrag_id  uuid REFERENCES beitrag (beitrag_id),
    -- Bei abgeschlossen ist abgeschlossen_am gesetzt.
    CHECK (zustand <> 'abgeschlossen' OR abgeschlossen_am IS NOT NULL),
    -- Bei geschlossen ist geschlossen_am gesetzt.
    CHECK (zustand <> 'geschlossen' OR geschlossen_am IS NOT NULL)
);

-- Suchwege (datastructure.md § 45): aktive/abgeschlossene Initiativen, Ursprungsbeitrag.
CREATE INDEX IF NOT EXISTS ix_initiative_zustand ON initiative (zustand, erstellt_am, initiative_id);

CREATE TABLE IF NOT EXISTS initiative_mitglied (
    initiative_id   uuid NOT NULL REFERENCES initiative (initiative_id),
    konto_id        uuid NOT NULL REFERENCES konto (konto_id),
    rolle           text NOT NULL CHECK (rolle IN ('mitglied', 'leitung')),
    gueltig_von     timestamptz NOT NULL,
    gueltig_bis     timestamptz,
    ausgetreten_am  timestamptz,
    beitritt_am     timestamptz NOT NULL,
    PRIMARY KEY (initiative_id, konto_id, gueltig_von)
);

-- Eindeutig: aktive Mitgliedschaft je (initiative_id, konto_id).
CREATE UNIQUE INDEX IF NOT EXISTS ux_initiative_mitglied_aktiv
    ON initiative_mitglied (initiative_id, konto_id)
    WHERE gueltig_bis IS NULL;
-- Suchwege (datastructure.md § 45): Mitgliedschaften eines Kontos, Mitglieder einer Initiative.
CREATE INDEX IF NOT EXISTS ix_initiative_mitglied_konto ON initiative_mitglied (konto_id, gueltig_bis);
CREATE INDEX IF NOT EXISTS ix_initiative_mitglied_rolle ON initiative_mitglied (initiative_id, rolle, gueltig_bis);

-- ---------------------------------------------------------------------------
-- gespraech und gespraech_teilnehmer (datastructure.md Teil 4 § 38)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS gespraech (
    gespraech_id        uuid PRIMARY KEY DEFAULT uuidv7(),
    art                 text NOT NULL CHECK (art IN ('einzel', 'gruppe')),
    kontaktanfrage_id   uuid REFERENCES kontaktanfrage (kontaktanfrage_id),
    initiative_id       uuid REFERENCES initiative (initiative_id),
    zustand             text NOT NULL CHECK (zustand IN ('aktiv', 'beendet', 'geloescht')),
    erstellt_am         timestamptz NOT NULL,
    beendet_am          timestamptz,
    -- Einzelgespraech nur mit Kontaktanfrage, Gruppe nur mit Initiative.
    CHECK ((art = 'einzel' AND kontaktanfrage_id IS NOT NULL AND initiative_id IS NULL)
        OR (art = 'gruppe' AND initiative_id IS NOT NULL AND kontaktanfrage_id IS NULL)),
    CHECK (zustand <> 'beendet' OR beendet_am IS NOT NULL)
);

-- Eindeutig: kontaktanfrage_id (Einzelgespraech) und initiative_id (Gruppenraum), soweit nicht leer.
CREATE UNIQUE INDEX IF NOT EXISTS ux_gespraech_kontaktanfrage
    ON gespraech (kontaktanfrage_id)
    WHERE kontaktanfrage_id IS NOT NULL;
CREATE UNIQUE INDEX IF NOT EXISTS ux_gespraech_initiative
    ON gespraech (initiative_id)
    WHERE initiative_id IS NOT NULL;
CREATE INDEX IF NOT EXISTS ix_gespraech_initiative ON gespraech (initiative_id);

CREATE TABLE IF NOT EXISTS gespraech_teilnehmer (
    gespraech_id        uuid NOT NULL REFERENCES gespraech (gespraech_id),
    konto_id            uuid NOT NULL REFERENCES konto (konto_id),
    rolle               text NOT NULL CHECK (rolle IN ('mitglied', 'leitung')),
    gueltig_von         timestamptz NOT NULL,
    gueltig_bis         timestamptz,
    ausgetreten_am      timestamptz,
    zuletzt_gelesen_am  timestamptz,
    PRIMARY KEY (gespraech_id, konto_id, gueltig_von)
);

-- Suchweg: Gespraeche eines Kontos (datastructure.md § 45).
CREATE INDEX IF NOT EXISTS ix_gespraech_teilnehmer_konto ON gespraech_teilnehmer (konto_id, gueltig_bis);

-- ---------------------------------------------------------------------------
-- nachricht: Nachricht in einem Gespraech (datastructure.md Teil 4 § 39)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS nachricht (
    nachricht_id          uuid PRIMARY KEY DEFAULT uuidv7(),
    gespraech_id          uuid NOT NULL REFERENCES gespraech (gespraech_id),
    absender_konto_id     uuid NOT NULL REFERENCES konto (konto_id),
    text                  text,
    gesendet_am           timestamptz NOT NULL,
    bearbeitet_am         timestamptz,
    geloescht_am          timestamptz,
    zustand               text NOT NULL CHECK (zustand IN ('gesendet', 'bearbeitet', 'geloescht')),
    idempotenz_schluessel text NOT NULL,
    sequenz               integer NOT NULL CHECK (sequenz >= 1),
    -- Text ist Pflicht, solange die Nachricht nicht geloescht ist.
    CHECK (zustand = 'geloescht' OR (text IS NOT NULL AND char_length(text) > 0)),
    -- Beim Loeschen wird der Text geleert und geloescht_am gesetzt.
    CHECK (zustand <> 'geloescht' OR (text IS NULL AND geloescht_am IS NOT NULL)),
    -- Bearbeitet setzt bearbeitet_am.
    CHECK (zustand <> 'bearbeitet' OR bearbeitet_am IS NOT NULL)
);

-- Eindeutig: (gespraech_id, sequenz) und (absender_konto_id, idempotenz_schluessel).
CREATE UNIQUE INDEX IF NOT EXISTS ux_nachricht_sequenz ON nachricht (gespraech_id, sequenz);
CREATE UNIQUE INDEX IF NOT EXISTS ux_nachricht_idempotenz ON nachricht (absender_konto_id, idempotenz_schluessel);

-- Suchweg: Ungelesen je Gespräch (datastructure.md § 45).
CREATE INDEX IF NOT EXISTS ix_nachricht_gespraech_gesendet ON nachricht (gespraech_id, gesendet_am);

-- ---------------------------------------------------------------------------
-- meldung: vertrauliche Meldung (datastructure.md Teil 4 § 43; M25, E-MYS-23)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS meldung (
    meldung_id                uuid PRIMARY KEY DEFAULT uuidv7(),
    melder_konto_id           uuid NOT NULL REFERENCES konto (konto_id),
    ziel_art                  text NOT NULL CHECK (ziel_art IN ('beitrag', 'nachricht', 'kontaktanfrage', 'gruppe')),
    ziel_id                   uuid NOT NULL,
    grund                     text NOT NULL CHECK (char_length(grund) > 0),
    zustand                   text NOT NULL CHECK (zustand IN ('offen', 'geprueft', 'entschieden')),
    erstellt_am               timestamptz NOT NULL,
    bearbeitet_am             timestamptz,
    entscheidung              text,
    entschieden_von_konto_id  uuid REFERENCES konto (konto_id),
    entschieden_am            timestamptz,
    -- Geprueft setzt bearbeitet_am.
    CHECK (zustand <> 'geprueft' OR bearbeitet_am IS NOT NULL),
    -- Entschieden verlangt Entscheidung, entscheidende Person und Zeitpunkt.
    CHECK (zustand <> 'entschieden'
        OR (entscheidung IS NOT NULL AND entschieden_von_konto_id IS NOT NULL AND entschieden_am IS NOT NULL))
);

-- Suchweg: offene Meldungen (datastructure.md § 45).
CREATE INDEX IF NOT EXISTS ix_meldung_offen ON meldung (zustand, erstellt_am, meldung_id);

-- ---------------------------------------------------------------------------
-- sperre: Blockierung (datastructure.md Teil 4 § 43; M25, E-MYS-24)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS sperre (
    sperre_id            uuid PRIMARY KEY DEFAULT uuidv7(),
    sperrer_konto_id     uuid NOT NULL REFERENCES konto (konto_id),
    gesperrtes_konto_id  uuid NOT NULL REFERENCES konto (konto_id),
    erstellt_am          timestamptz NOT NULL,
    gueltig_bis          timestamptz,
    aufgehoben_am        timestamptz,
    -- Selbstsperre wird abgewiesen.
    CHECK (sperrer_konto_id <> gesperrtes_konto_id),
    -- Aufhebung setzt aufgehoben_am, sobald gueltig_bis gesetzt ist.
    CHECK (gueltig_bis IS NULL OR aufgehoben_am IS NOT NULL)
);

-- Eindeutig: aktive Sperre je (sperrer_konto_id, gesperrtes_konto_id).
CREATE UNIQUE INDEX IF NOT EXISTS ux_sperre_aktiv
    ON sperre (sperrer_konto_id, gesperrtes_konto_id)
    WHERE gueltig_bis IS NULL;
-- Suchweg: aktive Sperren (datastructure.md § 45).
CREATE INDEX IF NOT EXISTS ix_sperre_aktiv ON sperre (sperrer_konto_id, gesperrtes_konto_id, gueltig_bis);

-- ---------------------------------------------------------------------------
-- moderationsentscheidung: Moderationsentscheidung (datastructure.md Teil 4 § 43; M26, E-MYS-25)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS moderationsentscheidung (
    entscheidung_id      uuid PRIMARY KEY DEFAULT uuidv7(),
    meldung_id           uuid NOT NULL REFERENCES meldung (meldung_id),
    moderator_konto_id   uuid NOT NULL REFERENCES konto (konto_id),
    entscheidung         text NOT NULL CHECK (entscheidung IN ('ausblenden', 'sperren', 'keine_massnahme')),
    begruendung          text NOT NULL CHECK (char_length(begruendung) > 0),
    erstellt_am          timestamptz NOT NULL,
    gueltig_bis          timestamptz
);

-- ---------------------------------------------------------------------------
-- hilfegesuch: Stand eines Hilfegesuchs (datastructure.md Teil 3 § 28; M34)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS hilfegesuch (
    hilfegesuch_id        uuid PRIMARY KEY DEFAULT uuidv7(),
    beitrag_id            uuid NOT NULL UNIQUE REFERENCES beitrag (beitrag_id),
    suchende_konto_id     uuid NOT NULL REFERENCES konto (konto_id),
    stand                 text NOT NULL CHECK (stand IN ('gesucht', 'hilfe_gefunden', 'erledigt')),
    eroeffnet_am          timestamptz NOT NULL,
    stand_geaendert_am    timestamptz NOT NULL,
    geschlossen_am        timestamptz,
    wiedereroeffnet_am    timestamptz,
    hinweis               text,
    -- Bei erledigt ist geschlossen_am gesetzt.
    CHECK (stand <> 'erledigt' OR geschlossen_am IS NOT NULL)
);

-- Suchweg: offene Hilfegesuche (datastructure.md § 31).
CREATE INDEX IF NOT EXISTS ix_hilfegesuch_offen ON hilfegesuch (stand, eroeffnet_am, hilfegesuch_id);

-- ---------------------------------------------------------------------------
-- zusage: Teilnahmezusagen (datastructure.md Teil 4 § 41; M32)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS zusage (
    zusage_id            uuid PRIMARY KEY DEFAULT uuidv7(),
    beitrag_id           uuid NOT NULL REFERENCES beitrag (beitrag_id),
    konto_id             uuid NOT NULL REFERENCES konto (konto_id),
    zustand              text NOT NULL CHECK (zustand IN ('zugesagt', 'zurueckgezogen')),
    zugesagt_am          timestamptz NOT NULL,
    zurueckgezogen_am    timestamptz,
    -- Bei zurueckgezogen ist zurueckgezogen_am gesetzt.
    CHECK (zustand <> 'zurueckgezogen' OR zurueckgezogen_am IS NOT NULL)
);

-- Eindeutig: eine Zeile je (beitrag_id, konto_id); doppelte Betoetigung erzeugt keine zweite Zusage.
CREATE UNIQUE INDEX IF NOT EXISTS ux_zusage_beitrag_konto ON zusage (beitrag_id, konto_id);
-- Suchweg: Zusageliste eines Beitrags (datastructure.md § 45).
CREATE INDEX IF NOT EXISTS ix_zusage_beitrag ON zusage (beitrag_id, zustand, konto_id);

-- ---------------------------------------------------------------------------
-- leihangebot: Faehigkeiten und Leihangebote (datastructure.md § 58; M40, E-MYS-175)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS leihangebot (
    leihangebot_id        uuid PRIMARY KEY DEFAULT uuidv7(),
    beitrag_id            uuid NOT NULL UNIQUE REFERENCES beitrag (beitrag_id),
    anbietende_konto_id   uuid NOT NULL REFERENCES konto (konto_id),
    art                   text NOT NULL CHECK (art IN ('faehigkeit', 'leihe')),
    gegenstand            text NOT NULL CHECK (char_length(gegenstand) BETWEEN 3 AND 80),
    stand                 text NOT NULL CHECK (stand IN ('angeboten', 'zurueckgezogen')),
    angeboten_am          timestamptz NOT NULL,
    zurueckgezogen_am     timestamptz,
    -- Bei zurueckgezogen ist zurueckgezogen_am gesetzt.
    CHECK (stand <> 'zurueckgezogen' OR zurueckgezogen_am IS NOT NULL)
);

-- Suchweg: offene Leihangebote, neueste zuerst (datastructure.md § 58).
CREATE INDEX IF NOT EXISTS ix_leihangebot_offen ON leihangebot (stand, angeboten_am DESC, leihangebot_id);

-- ---------------------------------------------------------------------------
-- termin: oeffentlicher Ortskalender (datastructure.md Teil 3 § 29; M35, E-MYS-41)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS termin (
    termin_id             uuid PRIMARY KEY DEFAULT uuidv7(),
    beitrag_id            uuid NOT NULL UNIQUE REFERENCES beitrag (beitrag_id),
    ort_id                uuid NOT NULL REFERENCES ort (ort_id),
    titel                 text NOT NULL CHECK (char_length(titel) > 0),
    beschreibung          text,
    beginn_am             timestamptz NOT NULL,
    ende_am               timestamptz NOT NULL,
    zeitzone              text NOT NULL,
    ganztaegig            boolean NOT NULL,
    kostenlos             boolean,
    veranstalter          text,
    sichtbarkeit          text NOT NULL CHECK (sichtbarkeit IN ('intern', 'oeffentlich')),
    zustand               text NOT NULL CHECK (zustand IN ('geplant', 'bestaetigt', 'abgesagt', 'vergangen')),
    abgesagt_am           timestamptz,
    absage_grund          text,
    erstellt_am           timestamptz NOT NULL,
    zuletzt_geaendert_am  timestamptz NOT NULL,
    -- Das Ende liegt nach dem Beginn.
    CHECK (ende_am > beginn_am),
    -- Eine Absage setzt abgesagt_am.
    CHECK (zustand <> 'abgesagt' OR abgesagt_am IS NOT NULL)
);

-- Suchweg: Termine eines Ortes, naechster Beginn zuerst (datastructure.md § 31).
CREATE INDEX IF NOT EXISTS ix_termin_ort ON termin (ort_id, sichtbarkeit, beginn_am, termin_id);

-- ---------------------------------------------------------------------------
-- terminwahl: interne Terminwahl (datastructure.md Teil 4 § 42; M36, E-MYS-46)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS terminwahl (
    terminwahl_id            uuid PRIMARY KEY DEFAULT uuidv7(),
    initiative_id            uuid NOT NULL REFERENCES initiative (initiative_id),
    zustand                  text NOT NULL CHECK (zustand IN ('offen', 'bestaetigt', 'verworfen')),
    erstellt_am              timestamptz NOT NULL,
    bestaetigt_am            timestamptz,
    gewaehlter_vorschlag_id  uuid,
    -- Bei bestaetigt ist gewaehlter_vorschlag_id gesetzt.
    CHECK (zustand <> 'bestaetigt' OR gewaehlter_vorschlag_id IS NOT NULL)
);

-- ---------------------------------------------------------------------------
-- terminwahl_vorschlag: Vorschlaege einer Terminwahl (datastructure.md § 42)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS terminwahl_vorschlag (
    vorschlag_id  uuid PRIMARY KEY DEFAULT uuidv7(),
    terminwahl_id uuid NOT NULL REFERENCES terminwahl (terminwahl_id),
    beginn_am     timestamptz NOT NULL,
    ende_am       timestamptz NOT NULL,
    zeitzone      text NOT NULL,
    erstellt_am   timestamptz NOT NULL,
    -- Das Ende liegt nach dem Beginn.
    CHECK (ende_am > beginn_am)
);

-- Zirkulaerer Verweis: gewaehlter Vorschlag derselben Wahl (datastructure.md § 42).
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_terminwahl_gewaehlt'
    ) THEN
        ALTER TABLE terminwahl
            ADD CONSTRAINT fk_terminwahl_gewaehlt
            FOREIGN KEY (gewaehlter_vorschlag_id) REFERENCES terminwahl_vorschlag (vorschlag_id);
    END IF;
END;
$$;

-- Suchweg: Terminwahl einer Initiative (datastructure.md § 45).
CREATE INDEX IF NOT EXISTS ix_terminwahl_initiative ON terminwahl (initiative_id, zustand);

-- ---------------------------------------------------------------------------
-- terminwahl_stimme: Stimmen zu Vorschlaegen (datastructure.md § 42; M36)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS terminwahl_stimme (
    vorschlag_id uuid NOT NULL REFERENCES terminwahl_vorschlag (vorschlag_id),
    konto_id     uuid NOT NULL REFERENCES konto (konto_id),
    stimme       text NOT NULL CHECK (stimme IN ('ja', 'nein')),
    gestimmt_am  timestamptz NOT NULL,
    geaendert_am timestamptz,
    PRIMARY KEY (vorschlag_id, konto_id)
);

-- ---------------------------------------------------------------------------
-- termin_freigabe: getrennte Freigabe eines oeffentlichen Termins (§ 42; M36)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS termin_freigabe (
    freigabe_id              uuid PRIMARY KEY DEFAULT uuidv7(),
    terminwahl_id            uuid NOT NULL REFERENCES terminwahl (terminwahl_id),
    termin_id                uuid NOT NULL UNIQUE REFERENCES termin (termin_id),
    freigegeben_am           timestamptz NOT NULL,
    freigegeben_von_konto_id uuid NOT NULL REFERENCES konto (konto_id),
    vorschau_bestaetigt_am   timestamptz NOT NULL
);

-- ---------------------------------------------------------------------------
-- weiterleitung: Umzugslauf, alte Ortsadresse -> neue Kennung/Adresse
-- (datastructure.md § 50; README § 5.6, E22, ZM9)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS weiterleitung (
    alte_adresse   text PRIMARY KEY CHECK (char_length(alte_adresse) > 0),
    neue_adresse   text NOT NULL CHECK (char_length(neue_adresse) > 0),
    neue_kennung   text,
    beitrag_id     uuid REFERENCES beitrag (beitrag_id),
    angelegt_am    timestamptz NOT NULL
);

-- Suchweg: Weiterleitungen eines Beitrags.
CREATE INDEX IF NOT EXISTS ix_weiterleitung_beitrag ON weiterleitung (beitrag_id);

-- ---------------------------------------------------------------------------
-- konto_voreinstellung: Konto-Voreinstellungen fuer neue Beitraege
-- (datastructure.md § 53; Stufe 2, E-MYS-144/146)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS konto_voreinstellung (
    konto_id              uuid PRIMARY KEY REFERENCES konto (konto_id) ON DELETE CASCADE,
    art                   text NOT NULL DEFAULT 'nicht_bestimmt',
    ort_id                uuid REFERENCES ort (ort_id),
    empfaengerkreis       text NOT NULL DEFAULT 'nachbarschaft'
                          CHECK (empfaengerkreis IN ('heimatort', 'nachbarschaft')),
    zeit_von              time,
    zeit_bis              time,
    CHECK ((zeit_von IS NULL) = (zeit_bis IS NULL)),
    CHECK (zeit_bis IS NULL OR zeit_bis >= zeit_von),
    erstellt_am           timestamptz NOT NULL,
    zuletzt_geaendert_am  timestamptz NOT NULL
);

-- ---------------------------------------------------------------------------
-- ort_lesestand: eigener Lesestand je Konto und Ort (M24, Stufe 2, E-MYS-173)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ort_lesestand (
    konto_id            uuid NOT NULL REFERENCES konto (konto_id) ON DELETE CASCADE,
    ort_id              uuid NOT NULL REFERENCES ort (ort_id),
    zuletzt_gelesen_am  timestamptz NOT NULL,
    PRIMARY KEY (konto_id, ort_id)
);

-- ---------------------------------------------------------------------------
-- rwi_nachhol: Nachhol-Liste fuer RWI-Verhaeltnisse bei Ausfall
-- (datastructure.md § 52; MYS-12-06A)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS rwi_nachhol (
    id                   bigserial PRIMARY KEY,
    richtung             text NOT NULL CHECK (richtung IN ('an', 'ab')),
    verhaeltnis_guid     uuid NOT NULL,
    knoten_guid          uuid NOT NULL,
    rolle                text,
    verhaeltnis_art      text NOT NULL CHECK (verhaeltnis_art IN ('kette', 'baum', 'graph', 'geometrie')),
    bezug                text NOT NULL,
    bezeichnung          text,
    traeger_guid         uuid,
    eltern_guid          uuid,
    versuche             integer NOT NULL DEFAULT 0,
    angelegt_am          timestamptz NOT NULL,
    zuletzt_versucht_am  timestamptz,
    erledigt_am          timestamptz
);

-- Suchweg: offene Eintraege in Anlagereihenfolge.
CREATE INDEX IF NOT EXISTS ix_rwi_nachhol_offen ON rwi_nachhol (angelegt_am) WHERE erledigt_am IS NULL;
-- Dieselbe offene Handlung nicht doppelt zulassen.
CREATE UNIQUE INDEX IF NOT EXISTS ux_rwi_nachhol_offen ON rwi_nachhol (richtung, verhaeltnis_guid, knoten_guid) WHERE erledigt_am IS NULL;

-- ---------------------------------------------------------------------------
-- WP-13-02A: rwi_knoten_nachhol — Nachhol-Liste fuer anwendungsinterne
-- RWI-Knoten bei Ausfall (datastructure.md § 59.5, E-MYS-188).
-- Eigene Tabelle, weil rwi_nachhol verhaeltnis_art und bezug verlangt;
-- ein Knoten hat beides nicht.
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS rwi_knoten_nachhol (
    id                   bigserial PRIMARY KEY,
    knoten_guid          uuid NOT NULL,
    quelle               text NOT NULL,
    schluessel           text NOT NULL,
    sichtbarkeit         text NOT NULL CHECK (sichtbarkeit IN ('oeffentlich', 'geschlossen')),
    versuche             integer NOT NULL DEFAULT 0,
    angelegt_am          timestamptz NOT NULL,
    zuletzt_versucht_am  timestamptz,
    erledigt_am          timestamptz
);

-- Dieselbe offene Handlung nicht doppelt zulassen.
CREATE UNIQUE INDEX IF NOT EXISTS ux_rwi_knoten_nachhol_offen
    ON rwi_knoten_nachhol (knoten_guid) WHERE erledigt_am IS NULL;

-- ---------------------------------------------------------------------------
-- WP-13-02: Treffpunktart, Hashtags, Lesungen (datastructure.md § 59)
-- Nachziehstelle: durchgehend IF NOT EXISTS, damit ein erneutes Einspielen
-- eine bestehende Datenbank nachzieht.
-- ---------------------------------------------------------------------------
ALTER TABLE beitrag
    ADD COLUMN IF NOT EXISTS treffpunktart text NOT NULL DEFAULT 'persoenlich_und_ort'
    CHECK (treffpunktart IN ('persoenlich_und_ort', 'nur_ort'));

CREATE TABLE IF NOT EXISTS hashtag (
    hashtag_id   uuid PRIMARY KEY DEFAULT uuidv7(),
    tag          text NOT NULL UNIQUE,
    angelegt_am  timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS beitrag_hashtag (
    beitrag_id  uuid NOT NULL REFERENCES beitrag (beitrag_id) ON DELETE CASCADE,
    hashtag_id  uuid NOT NULL REFERENCES hashtag (hashtag_id),
    quelle      text NOT NULL CHECK (quelle IN ('user', 'ki')),
    PRIMARY KEY (beitrag_id, hashtag_id)
);

CREATE INDEX IF NOT EXISTS ix_beitrag_hashtag_hashtag ON beitrag_hashtag (hashtag_id);

CREATE TABLE IF NOT EXISTS beitrag_lesung (
    beitrag_id  uuid NOT NULL REFERENCES beitrag (beitrag_id) ON DELETE CASCADE,
    konto_id    uuid NOT NULL REFERENCES konto (konto_id) ON DELETE CASCADE,
    gelesen_am  timestamptz NOT NULL,
    PRIMARY KEY (beitrag_id, konto_id)
);

CREATE INDEX IF NOT EXISTS ix_beitrag_lesung_beitrag ON beitrag_lesung (beitrag_id);

-- ---------------------------------------------------------------------------
-- WP-13-05: konto_verbundenheit — Spiegel der RWI-Verbindungszahl je Konto
-- (datastructure.md § 59.7, E-MYS-181). Keine eigene Wahrheit, keine
-- Zählspalte am Beitrag; Ausfall des RWI laesst den gespeicherten Wert stehen.
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS konto_verbundenheit (
    konto_id      uuid PRIMARY KEY REFERENCES konto (konto_id) ON DELETE CASCADE,
    verbindungen  integer NOT NULL DEFAULT 0 CHECK (verbindungen >= 0),
    stand_am      timestamptz NOT NULL
);

-- ---------------------------------------------------------------------------
-- WP-13-06: gruppe und gruppe_mitglied (datastructure.md § 59.4, E-MYS-185)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS gruppe (
    gruppe_id          uuid PRIMARY KEY DEFAULT uuidv7(),
    name               text NOT NULL,
    name_norm          text NOT NULL,
    sichtbarkeit       text NOT NULL CHECK (sichtbarkeit IN ('oeffentlich_kommentierbar', 'oeffentlich_lesbar', 'privat')),
    ersteller_konto_id uuid NOT NULL REFERENCES konto (konto_id),
    ort_id             uuid NOT NULL REFERENCES ort (ort_id),
    angelegt_am        timestamptz NOT NULL,
    geloescht_am       timestamptz NULL
);

-- Eindeutig: oeffentliche Gruppen duerfen denselben Namen nicht doppelt tragen (E-MYS-185).
CREATE UNIQUE INDEX IF NOT EXISTS ux_gruppe_name_norm
    ON gruppe (name_norm)
    WHERE sichtbarkeit <> 'privat' AND geloescht_am IS NULL;
CREATE INDEX IF NOT EXISTS ix_gruppe_ort ON gruppe (ort_id);

CREATE TABLE IF NOT EXISTS gruppe_mitglied (
    gruppe_id   uuid NOT NULL REFERENCES gruppe (gruppe_id) ON DELETE CASCADE,
    konto_id    uuid NOT NULL REFERENCES konto (konto_id) ON DELETE CASCADE,
    rolle       text NOT NULL CHECK (rolle IN ('ersteller', 'moderator', 'mitglied')),
    beitritt_am timestamptz NOT NULL,
    PRIMARY KEY (gruppe_id, konto_id)
);

-- Gruppenbeitrag: beitrag.gruppe_id (datastructure.md § 59.4, E-MYS-194).
ALTER TABLE beitrag
    ADD COLUMN IF NOT EXISTS gruppe_id uuid NULL REFERENCES gruppe (gruppe_id);

CREATE INDEX IF NOT EXISTS ix_beitrag_gruppe
    ON beitrag (gruppe_id) WHERE gruppe_id IS NOT NULL;

COMMIT;
