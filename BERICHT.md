# Rückmeldung von Zoo Code

Kennung: MYS-12-06A
Status: IN_ARBEIT

## Auftrag

WP-12-06A: RWI-Verhältnisse schreiben (Naht, Dienstschlüssel, Kommentar-Thread, ohne Oberfläche) —
Doku zuerst (`datastructure.md` § 52, `db/mys-schema.sql`, `docs/01` § 10, `README.md` § 1.7/1.8,
`docs/06`), dann Kern (`IRwiVerhaeltnisse`, Kennungsrechnung nach Z4), Web (`HttpRwiVerhaeltnisse`,
`X-Rwi-Schluessel`), Daten (`rwi_nachhol`, `RwiNachholRepository`, `RwiVerhaeltnisAblaeufe`,
Haken in `BeitragAblaeufe`) und die Prüfungen in `tests/Mys.Tests/RwiVerhaeltnisTests.cs`.
Nicht in diesem Paket: geschlossene Unterhaltungen (12-06B), Oberfläche (`sw.js` bleibt `'v9'`),
`IRwiZugriff` unverändert. Einzelheiten in `AUFTRAG.md` (Kennung MYS-12-06A).

## Umsetzung

## Belege

## Eigene Entscheidungen `[ENT]`

## Offene Punkte (für 12-06B)
