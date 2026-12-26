-- MeetYourStreet · db/mys-schema.sql
-- Ausfuehrbare Form von datastructure.md (Teil 1: Ortskatalog).
-- PostgreSQL 19; uuidv7() ist nativ verfuegbar (geprueft am 24.12.2026).
-- Gegenprobe in beide Richtungen: jede Spalte in datastructure.md und hier.

BEGIN;

-- ---------------------------------------------------------------------------
-- ort: Ortskatalog
-- ---------------------------------------------------------------------------
CREATE TABLE ort (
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
CREATE UNIQUE INDEX ux_ort_geonames_id ON ort (geonames_id) WHERE geonames_id IS NOT NULL;
-- Suchwege: Land + normalisierter Name, Name, Rasterzelle.
CREATE INDEX ix_ort_land_name ON ort (land, name_normalisiert);
CREATE INDEX ix_ort_name ON ort (name_normalisiert);
CREATE INDEX ix_ort_raster ON ort (raster_zelle);

-- ---------------------------------------------------------------------------
-- ort_plz: Zuordnung Ort <-> Postleitzahl (n:m), auch offene Zeilen
-- ---------------------------------------------------------------------------
CREATE TABLE ort_plz (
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
CREATE UNIQUE INDEX ux_ort_plz_zuordnung ON ort_plz (ort_id, land, plz) WHERE ort_id IS NOT NULL;
CREATE UNIQUE INDEX ux_ort_plz_offen ON ort_plz (land, plz, quell_schluessel) WHERE ort_id IS NULL;
-- Suchwege: Land + PLZ, Ort, offene Zuordnungen.
CREATE INDEX ix_ort_plz_land_plz ON ort_plz (land, plz);
CREATE INDEX ix_ort_plz_ort ON ort_plz (ort_id);
CREATE INDEX ix_ort_plz_status ON ort_plz (zuordnung_status, land, plz);

-- Laenderuebereinstimmung: ort_plz.land muss zu ort.land passen, sobald ort_id gesetzt ist.
CREATE FUNCTION mys_ort_plz_land_pruefen() RETURNS trigger AS $$
BEGIN
    IF NEW.ort_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM ort WHERE ort_id = NEW.ort_id AND land = NEW.land
    ) THEN
        RAISE EXCEPTION 'ort_plz.land muss mit ort.land uebereinstimmen';
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_ort_plz_land
    BEFORE INSERT OR UPDATE ON ort_plz
    FOR EACH ROW EXECUTE FUNCTION mys_ort_plz_land_pruefen();

-- ---------------------------------------------------------------------------
-- ort_nachbar: abgeleitete Nachbarorte je Ort
-- ---------------------------------------------------------------------------
CREATE TABLE ort_nachbar (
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

CREATE INDEX ix_ort_nachbar_entfernung ON ort_nachbar (ort_id, entfernung_m, nachbar_ort_id);
CREATE INDEX ix_ort_nachbar_rang ON ort_nachbar (ort_id, rang);

-- ---------------------------------------------------------------------------
-- ort_quelle: stabile Quellenzuordnung (Quelle + Quellschluessel -> Ort)
-- ---------------------------------------------------------------------------
CREATE TABLE ort_quelle (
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
CREATE UNIQUE INDEX ux_ort_quelle_aktiv ON ort_quelle (quelle, quell_schluessel) WHERE gueltig_bis IS NULL;
CREATE INDEX ix_ort_quelle_quelle_schluessel ON ort_quelle (quelle, quell_schluessel);

COMMIT;
