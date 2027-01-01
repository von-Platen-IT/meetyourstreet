# Rückmeldung von Zoo Code

Kennung: MYS-13-04
Status: AUSSTEHEND

## Auftrag

WP-13-04: Persönlicher Treffpunkt (A13) und Ortstreffpunkt (A14) mit Verlautbarung —
`GET /api/mys/v1/personen/{kontoId}/beitraege` (nur `persoenlich_und_ort`, Keyset, Ausblendung/Sperre,
kein Ortsfilter), `GET /api/mys/v1/personen/{kontoId}` (`konto_id`/`anzeigename`/`ort_name`),
`verfasser_konto_id` am Einzelbeitrag, Seiten `person.html`/`person.js` (`/person/<kennung>`) und
`ort.html`/`ort.js`, Schalter „Nur auf dem Ortstreffpunkt veröffentlichen" im Composer
(`?nur_ort=1`), Kennzeichnung „Nur auf dem Ortstreffpunkt", Nav-Eintrag „Ortstreffpunkt",
`sw.js`-Fassung, Prüfungen und Doku (A13, A14, § 59.1, docs/01, README). Keine Datenbankänderung.
Einzelheiten in `AUFTRAG.md` (Kennung MYS-13-04).
