# Auftrag an Zoo Code

Kennung: MYS-12-07
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-07 · Verlauf mit inline-Antworten und Tagestrennern (A3 wird ein Gespräch) — und Vertragskorrektur „Chats bleiben lokal"

Rolle: **Doku, Oberfläche, Prüfungen.** Grundlage: **E-MYS-144** (Chat-Gefühl statt Formular),
**E-MYS-147** (Eingabezeile, Chips, sofort sichtbar — mit 12-03 gebaut), **E-MYS-151** (Chats bleiben
lokal, `12-06B` entfällt), `uistructure.md` § 5.2/§ 5.5/§ 12.9, `README.md` § 1.8.

**Neu gebaut wird in diesem Paket genau eines:** die Beitragsseite **A3** zeigt ihren Verlauf wie ein
Gespräch — Antworten **inline** (Antwort auf Antwort eingerückt unter ihrer Elternantwort),
**Tagestrenner** dazwischen und die **Eingabezeile unten** statt des Formulars mit „Antwort senden".
Kein neuer Endpunkt, keine Spalte, keine Migration.

**Nicht in diesem Paket:** Gespräche A8, Startseite A2/„Für dich", Chips auf A3, neue Arten oder
Sichtbarkeiten, Änderungen am RWI, alles unter `12-06` (mit E-MYS-151 erledigt).

### 0. Doku zuerst (Vertragskorrektur aus E-MYS-151)

1. **`datastructure.md` § 52** (Fassung **0.11 → 0.12**): in der Tabelle „Bestand in mys → Zielbild
   RWI" die Zeile `gespraech` / `gespraech_teilnehmer` / `nachricht` von „`graph`/`chat_teilnehmer`
   bzw. `baum`/`chat_nachricht`" auf **„bleibt lokal — kein Verhältnis (P1, E30; `[ENT]` E-MYS-151)"**
   umstellen, Spalte „wird Verhältnis (Bezug)" dort auf „—" setzen. Den Absatz „Wahrheit und Rechte"
   um einen Satz ergänzen: Gespräche, Teilnehmerlisten und Nachrichten werden **nicht** in den RWI
   geschrieben; die RWI-Arten `chat_teilnehmer`, `chat_nachricht`, `chat_zu` bleiben im Katalog,
   mys nutzt sie nicht. Sonst nichts in § 52 ändern.
2. **`README.md`** (Fassung **0.12 → 0.13**): § 1.7 — den Halbsatz zu `12-06B` („Unterhaltungen folgen
   mit `12-06B`") durch „Unterhaltungen werden **nicht** in den RWI geschrieben (`[ENT]` E-MYS-151)"
   ersetzen. § 1.8 — `12-06B` aus der Paketliste nehmen (kein Ersatzpaket, keine Umnummerierung) und
   bei **12-07** „gebaut" vermerken.
3. **`docs/01-mys-schnittstelle.md`** (Fassung **0.24 → 0.25**): § 10 — den Satz zu den übrigen
   Verhältnissen („Gespräche, Initiative, Termin, Hilfe") auf „Gespräche werden nicht exportiert
   (`[ENT]` E-MYS-151); Initiative, Termin und Hilfe folgen in eigenen Paketen" ändern. Pfade, Codes
   und Feldnamen bleiben Zeichen für Zeichen gleich; **kein** neuer Endpunkt.
4. **`uistructure.md`** (Fassung **0.29 → 0.30**): § 5.2 Punkt 4 (Antworten/Verlauf), § 5.3, § 5.5
   (Bullet „Antworten"), § 12.9 (Absatz „Sofort sichtbar") auf den gebauten Stand ziehen und im
   Prüfkatalog eine Zeile **UI-15 „Verlauf auf A3"** `[ENT]` ergänzen: Antworten inline, Einrückung
   eine Ebene, Tagestrenner „Heute"/„Gestern"/`TT.MM.JJJJ` aus `veroeffentlicht_am` in Ortszeit des
   Browsers, Eingabezeile unten, sofortige vorläufige Antwort (Optimistic UI), keine Fachlogik im
   Browser. Fassung und Prüfsumme der geänderten Dateien in UI-02 nachziehen.

### 1. Oberfläche A3 (`src/Mys.Web/wwwroot/`)

1.1 **`beitrag.html`** (Block „Antworten", Z. 115–131): jede Antwort als **Blase** mit Anzeigename,
   Zeit und Text; eine Antwort auf eine Antwort wird **eine Ebene** eingerückt unter ihrer
   Elternantwort gezeigt (`elternbeitrag_id`), tiefere Ebenen stehen auf derselben Ebene (flach) —
   kein Baum-Layout, keine Einrückung über eine Ebene hinaus. Gelöschte Elternbeiträge bleiben
   neutraler Platzhalter ohne Namen und Text (bestehende Regel, unverändert).
1.2 **Tagestrenner:** vor dem ersten Eintrag jedes Kalendertags ein Trenner in Ortszeit des Browsers —
   `Heute`, `Gestern`, sonst Datum `TT.MM.JJJJ`; Grundlage ist `veroeffentlicht_am` (Beitrag und
   Antworten in einer Liste, chronologisch aufsteigend). Reine Anzeige, kein Feld, kein Endpunkt.
   Die Berechnung steht **einmal** in `beitrag.js` (eine Funktion, die die Einträge mit einem
   `trenner`-Feld für die Vorlage anreichert); keine zweite Kopie in `app.js`.
1.3 **Eingabezeile unten** statt des bisherigen Formulars mit „Antwort senden": `<textarea rows="1">`
   (wächst mit dem Text, höchstens ~6 Zeilen, dann rollt es), **Enter sendet**, **Umschalt+Enter**
   fügt einen Zeilenumbruch ein, rechts ein **Senden-Pfeil** (Inline-SVG, keine fremde Bilddatei) mit
   `aria-label="Antwort senden"` und sichtbarem Fokus. Der Empfängerkreis steht weiter sichtbar
   daneben („Öffentlich für alle", keine Auswahl). Die Vorprüfung `darfAntworten()` und der Hinweis
   „Zum Antworten brauchst du ein Konto mit bestätigtem Ort." bleiben.
1.4 **Sofort sichtbar (Optimistic UI):** nach dem Absenden erscheint die eigene Antwort **sofort** als
   vorläufige Blase („wird gesendet …"); nach `201` wird der Verlauf über
   `GET /api/mys/v1/beitraege/{beitrag_id}` neu gelesen und die vorläufige Blase ersetzt. Bei Fehler
   verschwindet die vorläufige Blase, der **Text bleibt im Feld** (kein Textverlust), die bestehenden
   Meldungen „Deine Antwort steht jetzt im Verlauf." (Erfolg), „… gespeichert und erscheint, sobald der
   Finder wieder erreichbar ist." (`503`) und der technische Code bleiben inhaltlich erhalten.
1.5 **Unverändert:** `idempotenz_schluessel` je Sendeversuch (`crypto.randomUUID()`, Rückfall über
   `crypto.getRandomValues`, nach Erfolg verworfen, nie im `localStorage`), `POST …/antworten`, das
   Neulesen nach Erfolg, alle übrigen Aktionen der Seite (Weiterempfehlen, Antworten, Ich mache mit,
   Initiative, Beitritt, Melden, Blockieren, Bearbeiten, Löschen, „Danke… folgt"), der Kopfhinweis
   „RWI nicht erreichbar", SignalR-Abgleich, PWA-Verhalten. Kein `innerHTML`, keine fremde Quelle
   (`http://`/`https://` bleiben im Skript verboten), keine Fachlogik im Browser.
1.6 **`app.css`:** Stile für Blase, Einrückung, Tagestrenner und Eingabezeile ergänzen (Bootstrap
   bleibt die Grundlage; Farben aus den vorhandenen CSS-Variablen, `prefers-color-scheme` bleibt
   bedient, Kontrast WCAG AA). Keine neue Bibliothek.
1.7 **`src/Mys.Web/wwwroot/sw.js`:** `FASSUNG` **`'v9'` → `'v10'`** (E-MYS-127: `beitrag.js` und
   `app.css` stehen in der Positivliste). Nur diese Zeile ändern.

### 2. Prüfungen

2.1 **`tests/Mys.Tests/VerlaufOberflaecheTests.cs`** (neu, Muster `OberflaecheTests.cs`, Auslieferung
     über `TestAnwendung` + `Client`): (a) `beitrag.html` enthält die Eingabezeile als
     `<textarea rows="1"` und **keinen** Knopf mehr mit dem Text „Antwort senden" (der Pfeil trägt nur
     `aria-label="Antwort senden"`); (b) `beitrag.js` rechnet Tagestrenner (`Heute`, `Gestern`) und
     rückt Antworten über `elternbeitrag_id` ein; (c) `beitrag.js` enthält `keydown`-Behandlung mit
     `shiftKey` (Umschalt+Enter) und sendet bei Enter ohne Umschalt; (d) vorläufige Blase wird vor dem
     `fetch` gesetzt und nach Erfolg verworfen; (e) `sw.js` trägt `'v10'`; (f) Gegenprobe: die
     bestehenden Pfade `/api/mys/v1/beitraege/{id}/antworten` und `crypto.randomUUID` sind weiter im
     Skript.
2.2 **Anpassung der zwei Prüffälle, die die alte Formularform festhalten** — genau diese, sonst keine:
     `OberflaecheTests.cs` `AntwortformularWirdAusgeliefertUndAntwortOhneSitzungIst401` (Z. 227–260,
     `Assert.Contains("<textarea", html)` bleibt gültig, `Assert.Contains("Antwort senden", html)`
     bleibt über `aria-label` gültig — nur ändern, wenn es nach dem Umbau wirklich nicht mehr zutrifft,
     und die Änderung im Bericht mit Zeile nennen) und `BeitragsseiteWirdAusgeliefertUndUnbekannterBeitragIst404`
     (Z. 205–225, unverändert lassen, solange „Antworten" noch auf der Seite steht). **Keine** anderen
     Prüfdateien anfassen; `WortwahlTests.cs` muss ohne Änderung grün bleiben (kein „Aushang", kein
     „Pinnwand" in den neuen Texten).
2.3 **`dotnet build Mys.slnx`** ohne Warnung und Fehler; voller Lauf mit eigener Prüfdatenbank
     (`MYS_TEST_CONNECTION=…Port=5435…`), Zahl **> 437**, 0 fehlgeschlagen, 0 übersprungen. Neues
     Datenbankschema gibt es nicht — die Aufräum-Blöcke bleiben bei **48 = 48**
     (`grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l`).

### 3. Grenzen

- Keine Änderung an `db/mys-schema.sql`, an Endpunkten, an `Mys.Core`/`Mys.Data` oder an
  `src/Mys.Web/Rwi/`; kein neues Paket, keine neue Bibliothek, keine fremde Datei.
- Keine Änderung an `~/webprojects/rwi` und an `~/webprojects/buergerlobby`.
- Keine Zugangsdaten, keine Schlüsselwerte in Dateien oder im Bericht.
- Nicht mehr als die genannten Dateien ändern; jede weitere Datei im Bericht begründen.

### 4. Bericht

Je Änderung **Datei und Zeile**, die Belege (Build 0/0, Testzahl, `sw.js` `'v10'`, Aufräum-Blöcke
48 = 48, Fassungsnummern der fünf Doku-Dateien), jede eigene Entscheidung als `[ENT]`, die Zahl der
geänderten Dateien und am Ende die offenen Punkte der Stufe 2.
