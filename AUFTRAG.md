# Auftrag an Zoo Code

Kennung: MYS-12-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-0 · Leitbild Stufe 2 in den mys-Vertrag schreiben (nur Dokumente)

Rolle: **Dokumentation, kein Programmcode.** Keine Änderung an `src/`, `wwwroot/`, `db/`, `tests/`.
Grundlage: Betreiberentscheidung **E-MYS-144** (MYS ist eine leichte Kommunikationsplattform mit
Chat-Gefühl; Voreinstellungen je Konto; Start „Für dich" mit Nachrichten vor regionalen Neuigkeiten,
dieselbe Reihenfolge für Benachrichtigungen; Wörter Beitrag/Nachricht/Unterhaltung), außerdem
**E-MYS-140/141** (RWI bildet Beziehungen ab, keine Inhalte; anwendungsinterne Knoten) und
**E-MYS-145** (RWI-Stand 2.4: `POST/DELETE …/mitglieder`, `ordnung=ab`, `seitPosition`, `gesamt`,
`hatMehr`, `X-Rwi-Schluessel`). Planungsnotiz: http://100.123.74.18:8080/mys-stufe2-leitbild.html.
Reihenfolge: `README.md`, dann `uistructure.md`; `datastructure.md` und
`docs/01-mys-schnittstelle.md` nur, soweit Aussagen zur RWI-Abbildung veraltet sind (siehe 4).

### 1. `README.md` § 1 — neuer Abschnitt 1.8 `[ENT]`

„Leitbild der Oberfläche (Stufe 2) — leicht, wie ein Chat-Client" mit den drei Grundsätzen aus
E-MYS-144 in klaren Worten: (1) **Voreinstellungen je Konto** — wer schreibt, schreibt Text und
sendet; Bezug/Art, Ort, Zeit, Empfängerkreis kommen aus den persönlichen Voreinstellungen; ändern
möglich, nie Pflicht. (2) **Chat-Gefühl** — Eingabezeile unten, wächst mit dem Text, Enter sendet,
Senden-Pfeil; Eintrag erscheint sofort; Antworten inline; Tagestrenner; kein Formulargefühl.
(3) **Erst Menschen, dann Region** — Start-Übersicht „Für dich": neue Nachrichten/Unterhaltungen
oben, regionale Neuigkeiten (Heimatort + Nachbarorte) darunter; Benachrichtigungen in derselben
Reihenfolge. Dazu: **Wortwahl der Oberfläche** — „Beitrag" (öffentlich), „Nachricht" (geschlossen),
„Unterhaltung" (Chat), „Nachbarschaft"/„Neuigkeiten"; „Aushang" und „Pinnwand" sind Stufe-1-Wörter.
Verweis auf E-MYS-144 und auf die Stufe-2-Pakete (12-01 … 12-05). Was noch nicht gebaut ist, als
`[VOR]` kennzeichnen.

### 2. `README.md` § 7.5 — Widersprüche fortschreiben (wichtig!)

- **„Keine Empfehlungen, kein Ranking, keine ‚für dich'-Liste"** widerspricht E-MYS-144. Fortschreiben:
  „Keine Empfehlungen, kein Ranking, keine Auswertung. Die Übersicht **‚Für dich'** folgt einer
  **festen Reihenfolge** (erst Nachrichten, dann regionale Neuigkeiten, jeweils chronologisch) —
  keine persönliche Auswahl, keine Gewichtung." `[ENT]`
- **„Kein Privatnachrichten-Verkehr über den RWI"** fortSchreiben: „**Inhalte** (Texte, Nachrichten)
  gehen nie in den RWI. Der RWI führt die **Beziehungen** auch geschlossener Unterhaltungen
  (Teilnehmer, Verlauf, Bezug) als anwendungsinterne Knoten in der geschlossenen Welt
  (`quelle=mys`, Dienstschlüssel) — E-MYS-141." `[ENT]`

### 3. `README.md` § 7.3 (Stufe 2) — Leitbild-Zeile ergänzen

Kurzer Vorspann zu § 7.3: Die Stufe-2-Funktionen folgen dem Leitbild aus § 1.8; die ersten Pakete
sind: **Konto-Voreinstellungen**, **Eingabe wie Chat-Client**, **Start „Für dich"**,
**Benachrichtigungs-Reihenfolge vorbereiten**, **RWI-Anbindung** (Kommentare/Chats). `[VOR]`

### 4. `README.md` § 5.3/§ 5.4 und `docs/01-mys-schnittstelle.md` § 10 — RWI-Abbildung auf Stand 2.4

Die Stellen „Was mys vom RWI braucht — und was der Vertrag heute nicht hergibt" sind auf dem Stand
von `MYS-11-01` (vor `RWI-11-2/11-3`). Fortschreiben auf den **jetzigen RWI-Vertrag 2.4**:
`quelle` + `schluessel` (UUIDv5 mit Präfix `anwendung:`), `sichtbarkeit` `geschlossen`,
`relation_art`-Katalog, `PUT/DELETE /api/v1/relations/{guid}`, **`POST/DELETE
/api/v1/relations/{guid}/mitglieder`** (einzelnes Anhängen/Austragen, idempotent, Position
`MAX+10`), `GET /api/v1/relations/{guid}` mit `ordnung=ab`, `seitPosition`, `gesamt`, `hatMehr`,
`GET /api/v1/relations?rwi=…`, `GET /api/v1/relation-arten`, `X-Rwi-Schluessel`
(`Rwi:Dienstschluessel`). Was jetzt noch fehlt, ehrlich benennen (z. B. Schreibschutz für interne
Knoten nur mit Schlüssel, Schlüssel je Anwendung). Verweise auf E-MYS-140/141/145.

### 5. `uistructure.md`

1. **Kopf/Geltungsbereich:** Hinweis auf das Leitbild Stufe 2 (E-MYS-144) und dass die Stufe-1-Abschnitte
   bis zur Umsetzung der Stufe-2-Pakete weiter gelten; Zielbild-Abschnitte sind mit `[VOR]`/`[ENT]`
   markiert.
2. **Neue Ansicht `A12 „Für dich"`** in der Übersicht (§ 3) und als neuer Detailabschnitt (Reihenfolge
   wie bei A1–A11: Zweck und Zugriff, Skizze für schmale Bildschirme, Unterschiede am Rechner,
   Reihenfolge und Aktionen, Datenbindungen, Rechte und Sichtbarkeit, Zustände, Tastatur/Fokus).
   Inhalt: **Block 1 „Nachrichten"** (Unterhaltungen mit ungelesenen Nachrichten, je Zeile Name,
   Vorschau, Zähler, Zeit), **Block 2 „Regionale Neuigkeiten"** (Beiträge aus Heimatort und
   Nachbarorten, chronologisch). Beide Blöcke in genau dieser Reihenfolge; leere Zustände benennen
   („Noch keine Nachrichten", „Noch nichts Neues in deiner Nachbarschaft"); Gäste sehen nur Block 2.
   **Benachrichtigungen** (Reihenfolge: persönliche Nachricht zuerst, regionale Neuigkeit danach)
   als eigener Unterpunkt, sichtbar als Vorgabe für die spätere Mobil-Fassung.
3. **A4 (§ 12) — Zielbild „Eingabe wie ein Chat-Client"** als neuer Unterabschnitt am Ende des
   Abschnitts: Eingabezeile unten, ein Feld mit wachsendem Text, Enter sendet (Umschalt+Enter =
   Zeilenumbruch), Senden-Pfeil; Angaben (Bezug/Art, Ort, Zeit, Empfängerkreis) kommen aus den
   **Konto-Voreinstellungen** und stehen als änderbare Chips daneben; nichts davon ist Pflicht; nach
   dem Senden bleibt man im Verlauf und sieht den Eintrag sofort; Antworten inline. Der bisherige
   Formular-Ablauf („Speichern"-Knopf) gilt bis `MYS-12-03` weiter und wird dann abgelöst.
4. **A6 (§ 7) — „Meine Voreinstellungen"** ergänzen: Abschnitt mit den Voreinstellungen für neue
   Beiträge (Bezug/Art, Ort mit Vorgabe Heimatort, Zeitfenster optional, Empfängerkreis), änderbar
   und jederzeit gültig; Hinweis „gilt für neue Beiträge, bestehende bleiben wie sie sind".
5. **Wörterliste** (kurz, in § 1 oder als eigener Unterabschnitt): „Beitrag" statt „Aushang"
   (öffentlich), „Nachricht" (geschlossen), „Unterhaltung" (Chat), „Nachbarschaft"/„Neuigkeiten"
   statt „Pinnwand"; Tabellennamen und Schnittstelle bleiben unverändert (`beitrag`).
6. Bestehende Zuordnungen M43–M48 und die Stufe-1-Prüffälle nicht verändern; A12 nur mit den
   M-Anforderungen versehen, die es trägt (M24 Ungelesen am Ort passt zum Nachrichten-Zähler;
   M22-Thema ist entfallen — nicht wieder einführen).

### 6. Prüfung/Nachweise im Bericht

`git diff --stat`, je Datei die geänderten Abschnitte mit Zeilen; `grep`-Beleg für die drei
Grundsätze, „A12", „Für dich", „Beitrag/Nachricht/Unterhaltung", „Voreinstellungen",
„POST/DELETE …/mitglieder"; Widerspruchsprüfung: alte Aussagen in README § 7.5 sind fortgeschrieben
(keine doppelte Wahrheit), keine Änderung an `src/`, `wwwroot/`, `db/`, `tests/`; keine erfundenen
Funktionen (alles `[ENT]`/`[VOR]` gekennzeichnet). Keine Rückfragen an den Betreiber; fachliche
Zweifel selbst entscheiden und im Bericht mit `[ENT]` begründen. Status `FERTIG` oder `BLOCKIERT`.
