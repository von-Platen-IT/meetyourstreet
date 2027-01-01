# Rückmeldung von Zoo Code

Kennung: MYS-13-06
Status: FERTIG

## Auftrag

WP-13-06: Gruppen — Anlegen mit eindeutigem öffentlichen Namen, Sichtbarkeiten
(`oeffentlich_kommentierbar`/`oeffentlich_lesbar`/`privat`), Gruppentreffpunkt, Mitglieder,
Beiträge mit `gruppe_id`, Mitgliedschaft als geschlossenes RWI-Verhältnis `mitglied_von`.

## Ergebnis

Umgesetzt: Schema (`gruppe`, `gruppe_mitglied`, `beitrag.gruppe_id`), Kernregeln
(`GruppenRegeln`, `KnotenKennung.Gruppe`, `VerhaeltnisKennung.MitgliedVon`), Datenhaltung
(`GruppeRepository`, `GruppeAblaeufe`, RWI-`mitglied_von`), neun Endpunkte
(`GruppenEndpunkte`), `gruppeId` in `POST /beitraege` mit Schreibrechtsprüfung, Ausblendung
`gruppe_id IS NULL` in Pinnwand/Relevanz/Suche/Themen/persönlichem Treffpunkt, Oberfläche
(`gruppen.html`/`gruppe.html`, Abschnitt auf `ort.html`, `?gruppe=` im Composer, Bereichsleiste,
`sw.js` v30), Doku fortgeschrieben, `GruppenTests.cs` (10 Prüfungen) und Aufräum-Blöcke in allen
60 Prüfdateien.

## Geänderte Dateien

- `db/mys-schema.sql`
- `src/Mys.Core/GruppenRegeln.cs` (neu), `src/Mys.Core/Rwi/KnotenKennung.cs`, `src/Mys.Core/Rwi/VerhaeltnisKennung.cs`
- `src/Mys.Data/GruppeEintrag.cs`, `GruppeRepository.cs`, `GruppeAblaeufe.cs` (neu), `BeitragEintrag.cs`, `BeitragRepository.cs`, `BeitragAblaeufe.cs`, `RwiVerhaeltnisAblaeufe.cs`, `DependencyInjection.cs`
- `src/Mys.Web/GruppenEndpunkte.cs` (neu), `BeitragEndpunkte.cs`, `DependencyInjection.cs`
- `src/Mys.Web/wwwroot/gruppen.html`, `gruppen.js`, `gruppe.html`, `gruppe.js` (neu), `ort.html`, `ort.js`, `schreiben.html`, `schreiben.js`, `index.html`, `sw.js`
- `datastructure.md`, `uistructure.md`, `docs/01-mys-schnittstelle.md`, `README.md`
- `tests/Mys.Tests/GruppenTests.cs` (neu), `OberflaecheTests.cs`, `PwaOfflineTests.cs`, `TreffpunkteRwiTests.cs`, `BeitragTests.cs`, 60 Aufräum-Blöcke

## Belegzeilen

- `db/mys-schema.sql`: `CREATE TABLE IF NOT EXISTS gruppe`, `ux_gruppe_name_norm`, `gruppe_mitglied`, `ALTER TABLE beitrag ADD COLUMN IF NOT EXISTS gruppe_id`, `ix_beitrag_gruppe`.
- `src/Mys.Data/BeitragRepository.cs`: `GruppenBeitraegeAsync`, `AND b.gruppe_id IS NULL` in Pinnwand/Relevanz/Suche/Themen/Personen.
- `src/Mys.Data/RwiVerhaeltnisAblaeufe.cs`: `EinreihenMitgliedVonAsync`, `EinreihenMitgliedVonAustrittAsync`.
- `src/Mys.Web/GruppenEndpunkte.cs`: neun `Map`-Aufrufe (POST/GET `/gruppen`, Kopf, Beiträge, Beitritt, Mitglieder).
- `src/Mys.Web/wwwroot/sw.js`: `var FASSUNG = 'v30';`, `gruppen.html`, `gruppe.html` in Positivliste.

## [ENT] Entscheidungen

- Gruppenbeiträge werden zusätzlich zu A2/A14 auch aus Suche, Themen und persönlichem Treffpunkt ausgeblendet (`gruppe_id IS NULL`), damit sie nur im Gruppentreffpunkt erscheinen.
- `GET /gruppen/{id}/beitraege` nutzt dieselbe Zeilenform/Keyset wie die Pinnwand, ohne Reichweitenprüfung (E-MYS-158), da der Gruppenbeitrag ortsgebunden nur im Gruppentreffpunkt sichtbar ist.
- `GruppeZeile.Mitgliederzahl` wird per `::int`-Cast aus `COUNT(*)` gelesen (Dapper-Materialisierung).

## Fehlende Nachweise

- Keine. `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler. Voller Prüflauf gegen frische eigene Prüfdatenbank `mys_test_zoo_1798842267` (Port 5435, Passwort per `ALTER USER` aus `~/.mys-db-pw`, kein `DROP DATABASE`): 589 gesamt, 0 fehlgeschlagen, 0 übersprungen (vorher 579). Aufräum-Blöcke: 60 Dateien, beide neuen Tabellen in jeder. `~/webprojects/rwi` unberührt (`git status --short` leer).
