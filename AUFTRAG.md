# Auftrag an Zoo Code

Kennung: MYS-12-10
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-10 · Vertrag schließen, zweiter Durchgang: die Unterhaltungs-Zeilen aus dem Vertrag nehmen

Rolle: **reine Doku.** Grundlage: **E-MYS-151** (Chats bleiben lokal, `12-06B` entfällt), **E-MYS-153**
(nur Verhältnisse zwischen zwei verschiedenen öffentlichen Knoten ohne personenbezogene Kennung),
**E-MYS-154** (Prüfung von `MYS-12-09`; die Entscheidung steht in `docs/entscheidungen.md` — **diese
Datei ist nicht Teil des Pakets und bleibt unberührt**).

**Kein Programmcode, keine Prüfdatei, keine Änderung an `sw.js`, `db/mys-schema.sql`, am Dienst oder an
der Oberfläche.** Kein Build nötig (nichts Kompiliertes ändert sich); der Bericht belegt die Änderungen
per `grep -n` und Zeilenangabe.

**Warum:** `MYS-12-09` hat die drei § 52-Zeilen und die README-Tabelle geschlossen, aber **vier Stellen**
versprechen weiterhin RWI-Verhältnisse für Unterhaltungen, obwohl E-MYS-151 sie ausdrücklich ausschließt.
Damit steht doppelte Wahrheit im Vertrag (E-MYS-144).

### 0. Befund (im Bericht bestätigen — nachprüfen, nicht neu erfinden)

1. `datastructure.md` Z. 980 (Absatz „**Grundlage:**" in § 52) endet mit: „Die übrigen Verhältnisse
   (Gespräche, Initiative, Termin, Hilfe) folgen mit `12-06B` und späteren Paketen." — `12-06B` ist
   entfallen, und die Tabelle derselben Nummer (Z. 1013–1015) sagt für alle vier „bleibt lokal".
2. `README.md` Z. 195 (Tabelle „Was in mys bleibt und was der RWI führt"): Zeile
   `| Gruppe/Teilnehmer, Nachricht | … die **Beziehungen** geschlossener Unterhaltungen … führt der RWI
   als anwendungsinterne Knoten … `[ENT]` |`.
3. `README.md` Z. 706 (Tabelle der RWI-Karten, Zeile „private Nachricht"): „die Beziehungen der
   Unterhaltung führt der RWI als anwendungsinterne Knoten in der geschlossenen Welt (E-MYS-141) …
   `[ENT]`".
4. `README.md` Z. 989–991 (Aufzählung „Keine Werbung …"): „**Inhalte** (Texte, Nachrichten) gehen nie in
   den RWI. Der RWI führt die **Beziehungen** auch geschlossener Unterhaltungen (Teilnehmer, Verlauf,
   Bezug) als anwendungsinterne Knoten in der geschlossenen Welt (`quelle=mys`, Dienstschlüssel) —
   E-MYS-141. `[ENT]`".

Gegenstelle, die recht hat: `datastructure.md` Z. 1017 („Gespräche, Teilnehmerlisten und Nachrichten
werden **nicht** in den RWI geschrieben; die RWI-Arten `chat_teilnehmer`, `chat_nachricht`, `chat_zu`
bleiben im Katalog, mys nutzt sie nicht") und `README.md` Z. 186 („Unterhaltungen werden **nicht** in den
RWI geschrieben (`[ENT]` E-MYS-151)").

### 1. Die Regel, die überall gilt (E-MYS-151/153)

**Inhalte und Beziehungen geschlossener Unterhaltungen bleiben in mys.** Teilnehmer eines Gesprächs
ließen sich nur personenbezogen abbilden (E30), und ein Gespräch ist kein öffentlicher Inhalt (P1).
Der RWI führt nur Verhältnisse zwischen zwei verschiedenen **öffentlichen** Knoten ohne personenbezogene
Kennung. Die RWI-Arten `chat_teilnehmer`, `chat_nachricht`, `chat_zu` bleiben im Katalog des RWI und
stehen anderen Anwendungen offen — mys nutzt sie nicht.

### 2. `datastructure.md` (Fassung **0.13 → 0.14**)

- **Z. 980**, letzten Satz ersetzen durch: „Die übrigen Verhältnisse entstehen nur, wenn zwei
  verschiedene öffentliche Knoten ohne personenbezogene Kennung zu verknüpfen sind; Gespräche werden
  nicht exportiert (`[ENT]` E-MYS-151), für Initiative, Termin, Terminwahl, Hilfegesuch und Zusage
  entstehen keine Verhältnisse (`[ENT]` E-MYS-153)."
- Sonst nichts in `datastructure.md` — insbesondere Z. 1013–1017 (aus `MYS-12-09`) unverändert lassen.

### 3. `README.md` (Fassung **0.15 → 0.16**)

- **Z. 195** (Tabelle „Was in mys bleibt und was der RWI führt") ersetzen durch:
  `| Gruppe/Teilnehmer, Nachricht | **Inhalte und Beziehungen** bleiben in mys — ein Gespräch ist kein öffentlicher Inhalt, Teilnehmer wären nur personenbezogen abbildbar (P1, E30; `[ENT]` E-MYS-151) |`
- **Z. 706** (`private Nachricht`) ersetzen durch:
  `| private Nachricht | — | **kein RWI-Objekt**, auch kein Beziehungsgeflecht: Inhalt und Beziehungen der Unterhaltung bleiben in mys (P1, E30; `[ENT]` E-MYS-151) |`
- **Z. 989–991** ersetzen durch: „- **Inhalte** (Texte, Nachrichten) und die **Beziehungen** geschlossener
  Unterhaltungen gehen nie in den RWI (P1, E30; `[ENT]` E-MYS-151). Der RWI führt nur Verhältnisse
  öffentlicher Knoten."
- **Paketliste in § 1.8 (Z. 222–227)** fortschreiben: bei **12-02**, **12-03**, **12-04**, **12-05** und
  **12-06A** den Vermerk „(gebaut)" ergänzen und **12-09** Vertragsschluss „(gebaut)" aufnehmen; **12-10**
  erst nach Abnahme (nicht eintragen).
- Sonst nichts in `README.md` — Z. 186 bleibt, wie es ist.

### 4. Nicht ändern

`docs/01-mys-schnittstelle.md` ist bereits richtig (Z. 258: „Gespräche werden nicht exportiert
(`[ENT]` E-MYS-151)") und bleibt unberührt. Ebenso unberührt: `uistructure.md`, `docs/entscheidungen.md`,
`db/mys-schema.sql`, jeder Quelltext, jede Prüfdatei, `sw.js`.

### 5. Erlaubter Änderungsumfang (nicht mehr)

`datastructure.md`, `README.md`, `BERICHT.md`. Nichts sonst.

### 6. Abnahme und Bericht

- Belegen mit `grep -n`: die neue Zeile in `datastructure.md` Z. 980, die drei README-Stellen, die
  fortgeschriebene Paketliste; beide Fassungszeilen (Z. 3) nennen.
- Gegenprobe 1: `grep -rn "12-06B" --include="*.md" .` liefert **nur** `docs/entscheidungen.md`
  (nicht Teil des Pakets).
- Gegenprobe 2: `grep -n "anwendungsinterne Knoten" README.md` liefert **keinen** Treffer mehr.
- Gegenprobe 3: `grep -n "nicht in den RWI geschrieben" README.md datastructure.md` nennt weiterhin
  Z. 186 bzw. Z. 1017.
- Zeilenbereiche je Datei, keine neuen `[ENT]`-Nummern erfinden (nur E-MYS-151/153/154 zitieren).
- Offene Punkte nur, wenn wirklich eine äußere Grenze erreicht ist.
