# Auftrag an Zoo Code

Kennung: MYS-12-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-03 · Eingabe wie ein Chat-Client (Composer, Chips aus den Voreinstellungen, sofort sichtbarer Beitrag) — mit kleiner Doku-Nachbesserung

Rolle: **Oberfläche (HTML/JS), Oberflächentests, Doku.** Grundlage: **E-MYS-144** (drei Grundsätze der
Stufe 2), **E-MYS-146** (Nummerierung 12-01…12-05), **E-MYS-147** (Umfang dieses Pakets, siehe
`docs/entscheidungen.md`), **E-MYS-139** (Art weich, Standard `nicht_bestimmt`), **E-MYS-141** (RWI
führt Beziehungen, keine Inhalte). **Kein neuer Endpunkt, keine Änderung an `datastructure.md`, kein
SQL, keine Änderung am RWI.** Keine Rückfrage an den Betreiber; fachliche Zweifel selbst entscheiden
und im Bericht mit `[ENT]` begründen.

### 0. Doku-Nachbesserung aus `MYS-12-02` (klein, zuerst)

1. **`uistructure.md` § 12.9** (Z. 581–588) ist nach der Umsetzung keine Vorausschau mehr: Überschrift
   `[VOR]` → `[ENT]`, der Satz „Der bisherige Formular-Ablauf („Speichern“-Knopf) gilt bis `MYS-12-03`
   weiter und wird dann abgelöst." wird zu: „Umgesetzt in `MYS-12-03`: der Ablauf mit
   „Speichern“-Knopf ist abgelöst; die Eingabezeile unten gilt."
2. **`uistructure.md` § 12.8** (Z. 577): Tab-Reihenfolge an die neue Bedienung anpassen — Text →
   Chips (Art, Ort, Zeit, Empfängerkreis) → „Senden“ → Rückweg; „Speichern“ durch „Senden“ ersetzen.
3. **`uistructure.md` § 7.9** (Z. 439): Satz „die **Ansicht** folgt mit Paket 12-03, der Abschnitt
   bleibt bis dahin `[VOR]`" fortschreiben — die Chips in A4 binden jetzt an
   `GET/PATCH /api/mys/v1/konto/voreinstellungen`; die eigene Seite „Meine Voreinstellungen“ in A6
   bleibt `[VOR]` (folgt mit 12-04/12-05).
4. **Fassungen erhöhen** (Stand `31.12.2026`): `uistructure.md` 0.26 → **0.27**. `README.md`,
   `datastructure.md`, `docs/01-mys-schnittstelle.md` bleiben unverändert (kein neuer Vorgang, keine
   neue Tabelle).

Jede Änderung im Bericht mit Abschnitt und Zeile nennen.

### 1. Oberfläche `src/Mys.Web/wwwroot/schreiben.html`

Die bestehende Seite bleibt die Schreibseite (A4), wird aber ohne Formulargefühl bedient:

- **Eingabezeile unten:** ein `<textarea>` (`id="aushang-text"`), einzeilig beginnend, wächst mit dem
  Text bis etwa 40 % der Fensterhöhe, dann rollt es innen; die Zeile bleibt beim Rollen unten sichtbar
  (`position: sticky`, unten, mit Abstand zur Bildschirmtastatur). Keine Pflichtfelder.
- **Tasten:** **Enter sendet** (`aushangSenden()`), **Umschalt+Enter** fügt einen Zeilenumbruch ein.
  Ein **Senden-Pfeil** (Knopf `type="button"`, `aria-label="Senden"`, sichtbarer Text darf „Senden"
  sein) löst dasselbe aus; er ist `disabled`, solange das Feld leer ist oder ein Versand läuft.
- **Angaben als Chips:** über der Eingabezeile stehen vier änderbare Chips — **Art**, **Ort**, **Zeit**,
  **Empfängerkreis**. Sie zeigen die Werte aus den Konto-Voreinstellungen und öffnen beim Antippen den
  vorhandenen Editor (die bestehenden Felder `aushang-art`, `aushang-ort`, Ortsname/Koordinaten,
  `zeit`), ohne die Seite zu verlassen. Jeder Chip trägt ein sichtbares „Keine Angabe"/„Standard"-
  Rückwegelement, damit man eine Vorbelegung wieder loswird. Nichts davon ist Pflicht.
- **Empfängerkreis:** Chip mit den zwei Werten `heimatort`/`nachbarschaft`; er ändert **nur** die
  Voreinstellung (PATCH), nicht die Sichtbarkeit des laufenden Beitrags (der Beitrag trägt weiterhin
  keinen Kreis — E-MYS-147, kein Feld erfinden).
- **Sofort sichtbar:** Nach dem Senden wird der Text geleert, der Fokus bleibt im Eingabefeld, und der
  Beitrag erscheint **sofort** als vorläufige Karte über der Eingabezeile („Dein Beitrag · wird
  gesendet"); nach `201` wird sie zur Bestätigung mit Verweis „Beitrag öffnen"
  (`/beitrag.html?id=…`). Bei Fehler wird die Karte zurückgenommen, der Text wieder in das Feld
  gestellt und die bestehende Fehlermeldung angezeigt. Keine zweite Veröffentlichung, kein Doppel.
- **Gast/nicht schreibberechtigt:** Eingabezeile und Chips sichtbar-abgeschaltet mit dem bestehenden
  Hinweis „Zum Schreiben brauchst du ein Konto mit bestätigtem Ort." Kein stiller Aufruf.

### 2. Logik `src/Mys.Web/wwwroot/schreiben.js`

- Beim Laden `GET /api/mys/v1/konto/voreinstellungen` (nur mit Sitzung) lesen und Art, Ort, Zeit,
  Empfängerkreis damit vorbelegen; ohne Sitzung oder bei `401` bleiben die bisherigen Vorgaben
  (`nicht_bestimmt`, Heimatort, keine Zeit, `nachbarschaft`), die Chips sind abgeschaltet.
- Änderung eines Chips: Zustand im Formular setzen **und** `PATCH /api/mys/v1/konto/voreinstellungen`
  mit genau dem geänderten Feld senden; Fehler (`400`) freundlich anzeigen und den Chip auf den
  zuletzt bestätigten Wert zurückstellen. Kein `PATCH` beim reinen Vorbelegen.
- Optimistic UI wie in Abschnitt 1 beschrieben: Zustand `laeuft` sperrt doppeltes Senden (Knopf
  `disabled`, Enter wirkungslos), vorläufige Karte nur im Speicher, kein Eintrag in einer Ablage.
- Die vorhandene Meldung für „gespeichert, RWI-Ausfall (`503`)" bleibt inhaltlich erhalten.
- **Kein** `app.js`-Umbau, **kein** neuer Endpunkt, **kein** Eingriff in `beitrag.js`.

### 3. Programmdateien für die Ablage (Service Worker)

`src/Mys.Web/wwwroot/sw.js`: `FASSUNG` von `'v6'` auf **`'v7'`** erhöhen; die Positivliste bleibt,
`schreiben.js` steht bereits darin. Wird eine Datei neu angelegt, muss sie in die Positivliste —
sonst erreicht die Korrektur den Nutzer nie. Im Bericht nennen.

### 4. Prüfungen `tests/Mys.Tests/`

- **`OberflaecheTests.cs`** (bestehende Sammlung ergänzen, keine neue Datei nötig): Prüffälle, die
  `schreiben.html` auf `aria-label="Senden"`, auf genau eine `textarea` mit `id="aushang-text"` und auf
  die vier Chip-Beschriftungen prüfen; ein Gegenbeispiel, dass der Text „Speichern" als Knopf nicht
  mehr vorkommt.
- **`PwaTests.cs`/`PwaOfflineTests.cs`**: erwartete `FASSUNG` auf `'v7'` ziehen (die Prüfungen lesen die
  Fassung aus `sw.js`; alles, was `v6` festhält, mitziehen) und belegen, dass `schreiben.js` in der
  Positivliste steht.
- **`EinbaupfadTests.cs`** nur anfassen, wenn es die Seitenliste prüft; sonst unberührt lassen.
- **Keine neue Tabelle**, also **keine** Änderung an den Aufräum-Blöcken. Beleg im Bericht:
  `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` bleibt 47.

### 5. Prüfung/Nachweise im Bericht

`dotnet build Mys.slnx`; **vollen** Lauf mit eigener Prüfdatenbank `mys_test` (Container
`mys-mys-db-1`, Port 5435, Passwort vorher selbst per `ALTER USER mys PASSWORD …` setzen):
`MYS_TEST_CONNECTION=… dotnet test --solution Mys.slnx` — der Lauf dauert rund sieben Minuten, also
nicht nach 300 s abbrechen, sondern im Hintergrund mit Protokolldatei fahren und die Zusammenfassung
abwarten (Stand vor diesem Paket: **414 gesamt, 0 fehlgeschlagen**; die neuen Oberflächenprüfälle
kommen hinzu). Bei „Handshake failures / gesamt: 0" die Einheit direkt fahren
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll`). Dazu `grep`-Belege für `FASSUNG = 'v7'`,
die vier Chips und die geänderten Doku-Zeilen, `git diff --stat` je Datei. Alles Neue ist
`[ENT]`/`[VOR]` gekennzeichnet. Status `FERTIG` oder `BLOCKIERT`, höchstens acht Zeilen.
