# Rückmeldung von Zoo Code

Kennung: MYS-12-09
Status: FERTIG

## Auftrag

WP-12-09 · Vertrag schließen: die drei offenen Zeilen in `datastructure.md` § 52 gegen das wirkliche Schema prüfen

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).

## Bericht

**Befund bestätigt** (nachgeprüft in `db/mys-schema.sql`): `termin.beitrag_id` NOT NULL UNIQUE (Z. 573),
`hilfegesuch.beitrag_id` NOT NULL UNIQUE (Z. 534), `initiative.ursprung_beitrag_id` NOT NULL UNIQUE
(Z. 363), `initiative_mitglied.konto_id` (Z. 383) und `zusage.konto_id` (Z. 555) kontobezogen,
`terminwahl.initiative_id` (Z. 604) intern; `src/Mys.Data/InitiativeRepository.cs` Z. 103 liest über
`ursprung_beitrag_id`.

**Geänderte Dateien und Fassungen:**
- `datastructure.md` 0.12 → **0.13**: Z. 3 (Fassung), Z. 978 (§ 52-Titel), Z. 1013–1015 (drei Zeilen),
  Z. 1017 (Satz in „Wahrheit und Rechte" + Regel E-MYS-153).
- `README.md` 0.14 → **0.15**: Z. 3 (Fassung), Z. 183–185 (Verweise auf neue Titel), Z. 193–194 (Tabelle).
- `docs/01-mys-schnittstelle.md` 0.26 → **0.27**: Z. 3 (Fassung), Z. 256 (§ 10-Titel), Z. 258 (Halbsatz).
- `uistructure.md` 0.31 → **0.32**: Z. 3 (Fassung), Z. 96 (A12 „2 (gebaut)"), Z. 987 (Bindung).

**grep-Belege:** § 52-Titel `datastructure.md:978`; drei Zeilen `datastructure.md:1013–1015`; neuer Satz
`datastructure.md:1017`; README-Zeilen `README.md:193–194`; docs/01-Kopfzeile `docs/01-mys-schnittstelle.md:256`
und Halbsatz `:258`; uistructure `uistructure.md:96` und `:987`.

**Gegenprobe:** `grep -n "geplant)" datastructure.md README.md docs/01-mys-schnittstelle.md` → kein Treffer
(rc=1). `grep -c "als Verhältnis" README.md` → `1` (nur Kommentarzeile Z. 192).

Kein Code, keine Prüfdatei, kein `sw.js`, kein `db/mys-schema.sql`, kein `docs/entscheidungen.md` geändert.
Keine offenen Punkte.
