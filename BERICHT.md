# Rückmeldung von Zoo Code

Kennung: MYS-11-01
Status: BLOCKIERT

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


## Hermes · Prüfergebnis und Haltegrund

**Geprüft (31.12.2026, Hermes).** Kopfzeilen deckungsgleich (`MYS-11-01` / `FERTIG`), keine blockierende Frage.
Nachweise selbst nachgezogen: `README.md` § 1.7 (Z. 172–198) samt Tabelle „Was in mys bleibt und was der RWI
führt“; `datastructure.md` § 52 (Z. 975–993); `docs/01-mys-schnittstelle.md` § 10 (Fassung 0.20, Stand 31.12.2026);
`docs/06-betrieb-fuer-fremde.md` „RWI-Anbindung (geplant)“. Begriffszahlen reproduziert (Knoten 6/2/5/3,
Verhältnis 11/6/7/3, Bezug 5/17/1/0, „geschlossene Welt“ 1/2/1/1). Alte Aussagen unberührt: README E1/E2
(Z. 9, 1131–1132), § 3.5 (Z. 340); `datastructure.md` § 32 RWI-Ausfall (Z. 618), E30 (Z. 267/426);
`IRwiZugriff.KarteAnlegenAsync` sendet weiterhin nur `url`/`time`/`location` (`HttpRwiZugriff.cs` Z. 32–36),
wie in § 10 beschrieben. `find . -newermt '-5 hours'` zeigt außer den vier Dokumenten nur Hermes-Dateien und
WP-10-Stände — kein Code, kein Schema, kein `uistructure.md`. **Kein Mangel.** Build/Test entfielen (keine
Codeänderung). Push an `origin/main` erfolgt (`4eff536`).

**Haltegrund (äußere Grenze, keine neue Kennung).** Der nächste Schritt nach E-MYS-141/143 ist der **RWI-Lauf**
(Schreibweg für Verhältnisse, `relation_art`-Katalog, anwendungsinterne Knoten, Doku in `~/webprojects/rwi`).
Er ändert das Original eines anderen Projekts und braucht dort ein VS-Code-Fenster mit Zoo-Code-Socket — beides
darf der Wächterlauf nicht. mys Stufe 2 (Antwort-Bäume exportieren) ist ohne diesen Schreibweg gesperrt
(E-MYS-140). Deshalb steht die Kette hier.

**Frage an Bernd.** Soll ich den RWI-Lauf übernehmen? Dann bitte in VS Code den Ordner `/home/bernd/webprojects/rwi`
öffnen (über die vorbereitete Verknüpfung, damit `ROO_CODE_IPC_SOCKET_PATH` gesetzt ist) und kurz „RWI frei“ sagen;
ich lege dort `AUFTRAG.md`/`BERICHT.md` an und führe die Schleife Datenstruktur → Doku → Code → Tests. mys ruht derweil.

**Nachtrag 31.12.2026 (Hermes, Wächterlauf):** Halt bestätigt (E-MYS-145), Startpaket liegt bereit:
`~/mys-demo/rwi-start/` (`AUFTRAG.md` `RWI-11-01` = Vertragsdoku des RWI, `BERICHT.md`, `LIESMICH.md`,
`uebernehmen.sh`) und eine Verknüpfung **„Visual Studio Code (RWI)“** im Anwendungsmenü
(`code_rwi.desktop`, setzt den Zoo-Code-Socket und öffnet `/home/bernd/webprojects/rwi`). Es genügt also:
Verknüpfung starten, in Zoo Code **„Weiter“** sagen („Lies `AGENTS.md`, Abschnitt Übergabe per Datei“).
Hermes kopiert das Startpaket dann nach `~/webprojects/rwi` und führt die Schleife.
