# Rückmeldung von Zoo Code

Kennung: MYS-13-04
Status: FERTIG

## Auftrag

WP-13-04: Persönlicher Treffpunkt (A13) und Ortstreffpunkt (A14) mit Verlautbarung —
`GET /api/mys/v1/personen/{kontoId}/beitraege` (nur `persoenlich_und_ort`, Keyset, Ausblendung/Sperre,
kein Ortsfilter), `GET /api/mys/v1/personen/{kontoId}` (`konto_id`/`anzeigename`/`ort_name`),
`verfasser_konto_id` am Einzelbeitrag, Seiten `person.html`/`person.js` (`/person/<kennung>`) und
`ort.html`/`ort.js`, Schalter „Nur auf dem Ortstreffpunkt veröffentlichen" im Composer
(`?nur_ort=1`), Kennzeichnung „Nur auf dem Ortstreffpunkt", Nav-Eintrag „Ortstreffpunkt",
`sw.js`-Fassung, Prüfungen und Doku (A13, A14, § 59.1, docs/01, README). Keine Datenbankänderung.

## Ergebnis

- **Aufräum-Blöcke:** vorher **59**, nachher **59** (keine neue Tabelle).
- **Build:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler.
- **Prüflauf** gegen frische eigene Prüfdatenbank (`mys_test_1798835235`, Port 5435, Passwort per
  `ALTER USER` aus `~/.mys-db-pw`, kein `DROP DATABASE`): **571 gesamt, 0 fehlgeschlagen,
  0 übersprungen** (11m 47s). Vorher 566; +5 neue Prüfungen.
- **`~/webprojects/rwi` unberührt; `db/mys-schema.sql` unberührt.**

## Geänderte Dateien

- `src/Mys.Data/BeitragRepository.cs` — neue Abfrage `PersonenBeitraegeAsync` (nur `persoenlich_und_ort`, Ausblendung/Sperre, kein Reichweitenfilter, Keyset). Kein Schreibweg.
- `src/Mys.Data/BeitragVerlaufAblaeufe.cs` — `BeitragVerlaufKopf` trägt `verfasser_konto_id` (GUID, `null` bei entferntem Verfasser); im Konstruktor gesetzt.
- `src/Mys.Web/BeitragEndpunkte.cs` — Routen und Handler `PersonenBeitraegeAsync`/`PersonenKopfAsync`, Antworttypen `PersonenAntwort`/`PersonenKopfAntwort`; rein lesend.
- `src/Mys.Web/Oberflaeche.cs` — `/person/<kennung>` (ohne weiteren Schrägstrich) liefert `person.html`.
- `src/Mys.Web/wwwroot/person.html`, `person.js` — neue Seite A13 (Kopf, Liste, „Ältere laden", „Alle Beiträge des Ortes", Zustände).
- `src/Mys.Web/wwwroot/ort.html`, `ort.js` — neue Seite A14 (Kopf, Ortsspeicher/„Ort wählen", Liste, Verlautbarungs-Kennzeichnung, „Beitrag schreiben", Zustände).
- `src/Mys.Web/wwwroot/schreiben.html`, `schreiben.js` — Schalter „Nur auf dem Ortstreffpunkt veröffentlichen" samt Hinweis; `treffpunktart` in beiden Anlegewegen (Beitrag und Termin); `?nur_ort=1` setzt die Vorauswahl, Konto-Voreinstellung bleibt unverändert.
- `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js` — Kennzeichnung „Nur auf dem Ortstreffpunkt"; Anzeigename verlinkt auf `/person/<verfasser_konto_id>`.
- `src/Mys.Web/wwwroot/index.html` — Nav-Eintrag „Ortstreffpunkt" auf `./ort.html`.
- `src/Mys.Web/wwwroot/sw.js` — `FASSUNG` `v27` → `v28`; `person.html`, `person.js`, `ort.html`, `ort.js` in die Positivliste.
- `tests/Mys.Tests/PersonTreffpunktTests.cs` — neu (4 Prüfungen: Sichtbarkeit/Keyset/limit/unbekannt, Ausblendung/Sperre, Konto-Kopf, `verfasser_konto_id`).
- `tests/Mys.Tests/OberflaecheTests.cs` — neue Oberflächenprüfung; `EigenePfade` um die vier Dateien; `v27` → `v28`.
- `tests/Mys.Tests/PwaOfflineTests.cs` — `person.html`/`ort.html` als bewusste Ausnahmen in der Positivliste.
- `tests/Mys.Tests/VerlaufOberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs` — `v27` → `v28`.
- `uistructure.md` — Fassung 0.49; A13/A14 ohne `[VOR]`, „Umgesetzt in `MYS-13-04`"; „Antworten" `[VOR]` (E-MYS-191); Relevanz/Lesung/Filter `[VOR]` (E-MYS-192); Übersichtstabelle A13/A14/A15 auf „2.5 (gebaut)".
- `datastructure.md` — Fassung 0.29; § 59 Kopf nennt `13-04` als gebaut; § 59.1 Herkunft der beiden Leseendpunkte; `ueberschrift` bleibt `[VOR]`.
- `docs/01-mys-schnittstelle.md` — Fassung 0.43; zwei neue Vorgänge (persönlicher Treffpunkt, Konto-Kopf); `verfasser_konto_id` am Einzelbeitrag; § 10 Hinweis „rein lesend, kein RWI".
- `README.md` — Fassung 0.34; §§ 1.8, 7.3 Paketliste um `13-04` (gebaut); Änderungsprotokoll.

## Belegzeilen

- Endpunkt persönlicher Treffpunkt: `src/Mys.Web/BeitragEndpunkte.cs:122` (Route), `:943` (Handler), `src/Mys.Data/BeitragRepository.cs:822` (Abfrage).
- Endpunkt Konto-Kopf: `src/Mys.Web/BeitragEndpunkte.cs:123` (Route), `:1039` (Handler).
- `verfasser_konto_id`: `src/Mys.Data/BeitragVerlaufAblaeufe.cs:34`.
- Seiten: `src/Mys.Web/wwwroot/person.html`, `ort.html`; Auslieferung `src/Mys.Web/Oberflaeche.cs:77`.
- Schalter im Composer: `src/Mys.Web/wwwroot/schreiben.html:150`.
- Kennzeichnung der Verlautbarung: `src/Mys.Web/wwwroot/ort.html:101`, `src/Mys.Web/wwwroot/beitrag.html:89`.
- `sw.js`: `src/Mys.Web/wwwroot/sw.js:9` (`FASSUNG = 'v28'`).

## [ENT] Entscheidungen

- **Verweis „Alle Beiträge des Ortes":** Der Konto-Kopf liefert auftragsgemäß nur `konto_id`/`anzeigename`/`ort_name`, keine `ort_id`. `person.html` verlinkt deshalb auf `ort.html?ort_name=<Heimatort>`; `ort.html` löst den Namen über die vorhandene Ortssuche (`GET /orte?land=DE&name=`) auf und akzeptiert zusätzlich `ort_id` sowie den Ortsspeicher (localStorage) und den Heimatort aus `GET /konto`. Begründung: kein viertes Feld am Kopf, kein neuer Endpunkt.
- **`hatMehr` auf A14:** `GET /beitraege` liefert kein `hatMehr`; `ort.js` leitet „Ältere laden" aus dem vorhandenen `vor` ab (wie A2).
- **Vorauswahl `?nur_ort=1`:** Der Schalter wird nach erfolgreichem Senden auf den Startwert zurückgesetzt; die Konto-Voreinstellung bleibt unberührt.

## Fehlende Nachweise

- Keine. Geräteprobe im Browser nicht Teil dieses Pakets.
