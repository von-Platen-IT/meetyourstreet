# Rückmeldung von Zoo Code

Kennung: MYS-12-04
Status: IN_ARBEIT

## Auftrag

WP-12-04: Start „Für dich" mit Lesestand — Datenstruktur zuerst (`datastructure.md` § 38 Spalte
`gespraech_teilnehmer.zuletzt_gelesen_am`, § 45 Index `ix_nachricht_gespraech_gesendet`), dann
`db/mys-schema.sql`, `GespraechRepository` (`ungelesen`, `letzteNachricht`, `letzteNachrichtAm`,
`titel`, `GelesenMarkierenAsync`), dann `POST /api/mys/v1/gespraeche/{id}/gelesen` und die vier
Felder an `GET /gespraeche`, dann die Startseite (`index.html`/`app.js`: „Für dich", Block
„Nachrichten" über Block „Regionale Neuigkeiten", Gäste ohne Block 1), dann `?gespraech=<id>` in
`gespraeche.html`/`gespraeche.js`, `FASSUNG = 'v8'`, neue Prüfungen `GespraechLesestandTests.cs`,
Doku (datastructure, docs/01, uistructure § 19, README § 1.8 Nummerierung 12-04…12-07).
Einzelheiten in `AUFTRAG.md` (Kennung MYS-12-04). Nicht in diesem Paket: Wortwahl „Aushang" →
„Beitrag" (12-05), Verlauf mit inline-Antworten (12-07), RWI-Anbindung (12-06).

## Ergebnis

## Eigene Entscheidungen `[ENT]`

## Nachweise

## Offene Punkte
