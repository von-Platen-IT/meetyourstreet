# Auftrag an Zoo Code

Kennung: MYS-10-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-10b · Datenmodell und Schnittstelle: Art-Standard „nicht bestimmt", optionaler Ort, optionale Zeit

Rolle: **Vertrag + Daten + Schnittstelle, ohne Oberfläche.** Grundlage: Betreiberentscheidung 31.12.2026
(`docs/entscheidungen.md` **E-MYS-139**, führt Hermes). Voraussetzung: `MYS-10-01` ist bestanden (Thema
ist entfernt). Die Oberfläche (A4/A3/A2) folgt in `MYS-10-03` — **hier keine `wwwroot`-Datei ändern,
`FASSUNG` bleibt `'v5'`.**

### Ziel

1. **Vertrag zuerst:** `datastructure.md` (Tabelle `beitrag`), `docs/01-mys-schnittstelle.md` (Vorgänge „Aushang anlegen" und „Aushang bearbeiten") und die betroffenen Stellen in `README.md` (M03/M04/M06 — „drei Angaben, Art Pflicht" u. ä.) anpassen; überall `[ENT]` mit Verweis auf E-MYS-139:
   - **`art`**: Wert **`nicht_bestimmt`** ist der Standard („keine Art gewählt"); `beitrag.art` bleibt `NOT NULL`, `DEFAULT 'nicht_bestimmt'`. Die acht bisherigen Arten bleiben gültig; die Liste steht weich in der Doku (der Dienst prüft keine feste Liste, das bleibt so).
   - **`ort_nennung`** (Text, 1–120 Zeichen, leer erlaubt): freiwillige Ortsangabe für die Anzeige; unabhängig von `ort_id` (Anker = Heimatort des Verfassers, E-MYS-36 bleibt).
   - **`geo_lat` / `geo_lon`** (Dezimalgrad, leer erlaubt; **nur beide zusammen**; `geo_lat` −90..90, `geo_lon` −180..180): freiwilliger Standort aus Browser-Ortung oder Eingabe.
   - **`zeitpunkt_am`** (Zeitpunkt, leer erlaubt, in UTC gespeichert): die „Zeit" des Aushangs; getrennt von `veroeffentlicht_am` und Terminzeiten; zulässiger Bereich 2000-01-01 bis 2100-01-01 (danach `400`).
2. **Schema:** `db/mys-schema.sql` ergänzen (`art ... DEFAULT 'nicht_bestimmt'`; `ort_nennung text`; `geo_lat double precision`, `geo_lon double precision`; `zeitpunkt_am timestamptz`; passende `CHECK`-Regeln: `ort_nennung` leer oder 1–120 Zeichen; `geo_lat`/`geo_lon` beide oder keins, Wertebereiche; `zeitpunkt_am` optional). Änderung in der Testinstanz `mys_demo` per `ALTER TABLE beitrag ...` nachziehen und belegen.
3. **Schnittstelle `POST /api/mys/v1/beitraege`:**
   - `art` optional: fehlt, leer oder nur Leerraum → **`nicht_bestimmt`** (bisher kam `400`); jeder andere nicht-leere Wert wird wie bisher übernommen.
   - `ort` optional als Objekt: `{ "name": "…", "lat": 51.1, "lon": 6.15 }`; `name` 1–120 Zeichen nach Trim, `lat`/`lon` nur beide zusammen, Wertebereiche; nur `lon` ohne `lat` (oder umgekehrt) → `400` mit ProblemDetails `eingabe` und verständlichem `detail`; leeres/fehlendes `ort` = keine Angabe. Groß-/Kleinschreibung der JSON-Namen wie in der Datei üblich (Doku muss die tatsächlich benutzten Namen nennen — z. B. `ortNennung`, `geoLat`, `geoLon`; bestehende Namensweise des Projekts verwenden).
   - `zeitpunktAm` (Name wie in `docs/01` festgelegt, z. B. `zeitpunktAm`) optional, ISO 8601 mit oder ohne Offset → **auf UTC normalisiert** über `Zeitpunkt.NachUtc` (E-MYS-136), gespeichert und zurückgegeben mit `Z`; außerhalb des Bereichs oder unlesbar → `400` `eingabe`.
   - **Antwortfelder** in Einzelbeitrag (`GET /beitrag`), Liste/Pinnwand (`GET /beitraege`) und Suche (`GET /suche`), soweit dort Beitragszeilen zurückkommen: `art` (bei fehlender Angabe `nicht_bestimmt`), `ortNennung` (oder `null`), `geoLat`/`geoLon` (oder `null`), `zeitpunktAm` (oder `null`). Namen in `docs/01` und `uistructure.md` (Datenbindungen) festhalten.
4. **`PATCH /api/mys/v1/beitraege/{id}` (Bearbeiten):** zusätzlich zu `text` dürfen `art`, `ort` und `zeitpunktAm` geändert werden. Regel: **Feld fehlt = unverändert**, ausdrücklich `null`/leer = leeren (für `art` heißt leer → `nicht_bestimmt`), gesetzt = neuer Wert; dieselben Prüfungen wie beim Anlegen; `art` bleibt danach nie `null`. `bearbeitet_am` wie bisher setzen.
5. **RWI unberührt:** die Indexkarte trägt diese Angaben nicht (`BeitragAblaeufe`, `RwiKarte` unverändert); nur wenn der Code dort zwangsläufig angepasst werden muss, im Bericht begründen.
6. **Tests (`tests/Mys.Tests/`):** mindestens — Anlegen ohne `art` → `201` und `art = nicht_bestimmt`; Anlegen mit `art = "Biete"` → unverändert; `ort` nur mit Name; nur mit Koordinaten; mit Name und Koordinaten; `lat` ohne `lon` → `400`; `lat = 91` → `400`; Name 121 Zeichen → `400`; `zeitpunktAm` mit `+01:00` → in Antwort `Z` mit demselben Zeitpunkt (UTC); `zeitpunktAm` Jahr 1999 → `400`; Einzelbeitrag und Liste tragen die Felder; `PATCH` setzt `art`, setzt `ort`, leert `ort` mit `null`, setzt `zeitpunktAm`, lässt bei fehlendem Feld alles unverändert; bestehende Prüffälle, die ein `400` bei fehlender Art festschreiben, anpassen (im Bericht nennen). `dotnet test --solution Mys.slnx` **alle grün** (Zahl im Bericht).
7. **Doku:** `docs/01-mys-schnittstelle.md` (Feldnamen, Regeln, Beispiele mit `art` weggelassen, mit `ort`, mit `zeitpunktAm`), `README.md` (betroffene M-Zeilen), `docs/06-betrieb-fuer-fremde.md` nur wenn dort Anfrage-/Antwortfelder stehen. **Nicht** ändern: `docs/entscheidungen.md`, `uistructure.md`-Fließtexte zu A4 (macht `MYS-10-03`; nur die Datenbindungen/neuen Feldnamen dürfen, wenn nötig, hier schon genannt werden).

### Erlaubt / Ausgeschlossen

- Erlaubt: `datastructure.md`, `docs/01-mys-schnittstelle.md`, `README.md`, `db/mys-schema.sql`, `src/Mys.Core/*` (Regeln), `src/Mys.Data/BeitragRepository.cs`, `BeitragAblaeufe.cs`, `BeitragEintrag.cs`, ggf. `BeitragVerlaufAblaeufe.cs`, `src/Mys.Web/BeitragEndpunkte.cs`, `SucheEndpunkte.cs` (nur falls Antwortfelder), `tests/Mys.Tests/**`, Testinstanz-Schema, `BERICHT.md`.
- **Ausgeschlossen:** `wwwroot/**` (keine Oberflächendatei, `sw.js`/`FASSUNG` bleibt `'v5'`), `docs/entscheidungen.md`, RWI, Bürgerlobby, `demo.env`, Zugangsdaten; keine Änderung an `art`-Filter-Semantik außer dem neuen Wert (der Filter folgt in `MYS-10-03`).

### Abnahme (Nachweise im Bericht)

- Build 0 Fehler/0 Warnungen; `dotnet test --solution Mys.slnx` alle grün (Zahl); geänderte Dateien.
- Gegenprobe am laufenden Dienst (Testinstanz neu gebaut): `POST /api/mys/v1/beitraege` nur mit `text` (Testkonto aus `~/mys-demo/testpersonen_anlegen.py`, notfalls eigenes Konto) → `201` mit `art: "nicht_bestimmt"`; einmal mit `ort` und `zeitpunktAm` (mit Offset) → Antwort zeigt UTC; einmal `lat` ohne `lon` → `400`. `sw.js` weiterhin `'v5'`.
- Kurzbericht. Keine Folgeaufträge schreiben — Hermes stellt `MYS-10-03` aus der Warteschlange.
