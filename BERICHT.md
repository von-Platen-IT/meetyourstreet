# Rückmeldung von Zoo Code

Kennung: MYS-11-01
Status: FERTIG

## Auftrag

WP-11-0 · mys-Vertrag der RWI-Zusammenarbeit fortschreiben (nur Dokumente), E-MYS-142/E-MYS-143.
Einzelheiten in `AUFTRAG.md` (Kennung MYS-11-01).

## Ergebnis

WP-11-0 umgesetzt (nur Dokumente, kein Programmcode).

**Geänderte Dateien:**

- `README.md` — neuer § 1.7 „Zusammenarbeit mit dem RWI — mys führt die Inhalte, der RWI die Beziehungen" `[ENT]` (Zeilen 172–198, 27 Zeilen) mit Unterabschnitt „Was in mys bleibt und was der RWI führt" (Zeile 186); Verweis auf E-MYS-140/141, WP-11, `datastructure.md` § 52, `docs/01-mys-schnittstelle.md` § 10; E1/E2 und RWI-Ausfall fortgeschrieben.
- `datastructure.md` — neuer § 52 „RWI-Bezug (Zielbild, geplant)" (Zeilen 975–993, 20 Zeilen): anwendungsinterne Knoten (`quelle='mys'`, `schluessel='<art>:<id>'`, `guid=UUIDv5` über `mys|<art>:<id>`), Tabelle „Bestand in mys → Zielbild RWI", Wahrheit/Rechte, private Verhältnisse nicht exportiert, Widerruf/Nachhol-Liste.
- `docs/01-mys-schnittstelle.md` — neuer § 10 „RWI-Anbindung (Zielbild, geplant)" (Zeilen 253–269, 20 Zeilen): heutiger Stand `KarteAnlegenAsync`, geplante `VerhaeltnisAnlegenAsync`/`MitgliedEintragenAsync`/`MitgliedAustragenAsync` (Feldnamen `[VOR]`), deterministische Kennungen, Idempotenz, RWI-Ausfall, Widerruf; Fassung 0.19 → 0.20, Stand 31.12.2026.
- `docs/06-betrieb-fuer-fremde.md` — neuer Unterabschnitt „RWI-Anbindung (geplant)" in § 6 (Zeilen 133–147, 15 Zeilen): RwiAdresse, Dienstschlüssel (Vorschlag), Bedienbarkeit ohne RWI, keine anwendungsinternen Knoten ohne Dienstschlüssel.

**Prüfung:**

- `git diff --stat`: 4 Dateien, 81 Einfügungen, 1 Löschung (Fassungszeile).
- Begriffe (`grep -c`, je Datei README/datastructure/01/06): Knoten 6/2/5/3; Verhältnis 11/6/7/3; Bezug 5/17/1/0; „anwendungsinterner Knoten" 0/1/0/0 (dazu flektiert „anwendungsinternen Knoten" README 1, „anwendungsinterne Knoten" 01 1, „anwendungsinternen Knoten" 06 1); „geschlossene Welt" 1/2/1/1.
- Widerspruchsfreiheit: `grep -n "RWI" README.md | head -20` zeigt E30 (Zeile 14), E1/E2 (Zeile 9–10), § 3.5 unverändert; neuer Text (172–198) schreibt fort und hebt nicht auf. `datastructure.md` § 32 (RWI-Ausfall) und § 25 (E30) unverändert; § 52 verweist darauf.
- `find . -newermt '-3 hours' …`: außer den vier Dateien nur Hermes-eigene (`AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md`) und frühere WP-10-Stände; keine Änderung an `src/`, `wwwroot/`, `db/`, `tests/`, `uistructure.md`.
- Kein Build/Test nötig (keine Codeänderung).

**Fehlende Nachweise:**

- Keine.

**Blockierende Frage:**

- Keine.
