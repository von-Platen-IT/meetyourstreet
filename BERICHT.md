# Rückmeldung von Zoo Code

Kennung: MYS-12-03
Status: FERTIG

## Auftrag

WP-12-03: Eingabe wie ein Chat-Client (Composer in `schreiben.html`/`schreiben.js`, Chips aus den
Konto-Voreinstellungen `GET/PATCH /api/mys/v1/konto/voreinstellungen`, sofort sichtbarer Beitrag,
`FASSUNG = 'v7'`, Oberflächenprüfungen) mit kleiner Doku-Nachbesserung in `uistructure.md`
(§ 12.9, § 12.8, § 7.9, Fassung 0.27). Einzelheiten in `AUFTRAG.md` (Kennung MYS-12-03).

## Ergebnis

### 0. Doku-Nachbesserung `uistructure.md` (Fassung 0.26 → 0.27, Stand 31.12.2026)

- § 12.9 (Z. 581–583): Überschrift `[VOR]` → `[ENT]`; Satz „Der bisherige Formular-Ablauf …" ersetzt durch „Umgesetzt in `MYS-12-03`: der Ablauf mit „Speichern"-Knopf ist abgelöst; die Eingabezeile unten gilt."
- § 12.8 (Z. 575): Tab-Reihenfolge „Kopf → Text → Chips (Art, Ort, Zeit, Empfängerkreis) → „Senden" → Rückweg"; „Speichern" durch „Senden" ersetzt.
- § 7.9 (Z. 439): Satz fortgeschrieben — Chips in A4 binden jetzt an `GET/PATCH /api/mys/v1/konto/voreinstellungen`; eigene Seite „Meine Voreinstellungen" in A6 bleibt `[VOR]` (folgt mit 12-04/12-05).
- Fassung Z. 3: 0.26 → 0.27. `README.md`, `datastructure.md`, `docs/01-mys-schnittstelle.md` unverändert.

### 1. Oberfläche `src/Mys.Web/wwwroot/schreiben.html`

- Eingabezeile unten (`position: sticky`, Klasse `.composer-sticky` in `app.css`), `<textarea id="aushang-text">` einzeilig beginnend, wächst per JS bis 40 % Fensterhöhe, dann rollt es innen (`.composer-text`).
- Enter sendet (`enterGedrueckt`), Umschalt+Enter bricht um; Senden-Knopf `type="button"`, `aria-label="Senden"`, Text „Senden", `disabled` bei leerem Feld oder laufendem Versand.
- Vier Chips über der Eingabezeile: Art, Ort, Zeit, Empfängerkreis; jeder mit sichtbarem Rückwegelement („Standard"/„Keine Angabe"). Antippen öffnet den vorhandenen Editor (`aushang-art`, `aushang-ort`, Ortsname/Koordinaten, `aushang-zeit`), ohne die Seite zu verlassen.
- Empfängerkreis-Chip `heimatort`/`nachbarschaft` ändert nur die Voreinstellung (PATCH); Hinweis „Öffentlich für alle — der Empfängerkreis gilt nur als Voreinstellung für neue Beiträge." Der Beitrag trägt weiterhin keinen Kreis (E-MYS-147).
- Sofort sichtbare vorläufige Karte („Dein Beitrag · wird gesendet"), nach `201` Bestätigung mit Verweis „Beitrag öffnen" (`/beitrag.html?id=…`); bei Fehler Karte zurückgenommen, Text wieder im Feld, bestehende Fehlermeldung.
- Gast/nicht schreibberechtigt: Eingabezeile und Chips sichtbar-abgeschaltet mit bestehendem Hinweis.

### 2. Logik `src/Mys.Web/wwwroot/schreiben.js`

- `GET /api/mys/v1/konto/voreinstellungen` beim Laden (nur mit Sitzung) belegt Art, Ort, Zeit, Empfängerkreis vor; ohne Sitzung/`401` bleiben die Vorgaben (`nicht_bestimmt`, Heimatort, keine Zeit, `nachbarschaft`), Chips abgeschaltet.
- Chip-Änderung setzt den Zustand und sendet `PATCH` mit genau dem geänderten Feld; `400` wird freundlich angezeigt, Chip auf zuletzt bestätigten Wert zurückgestellt. Kein `PATCH` beim reinen Vorbelegen.
- Optimistic UI: `laeuft` sperrt doppeltes Senden; vorläufige Karte nur im Speicher, kein Eintrag in einer Ablage.
- Meldung für „gespeichert, RWI-Ausfall (`503`)" inhaltlich erhalten.
- Kein `app.js`-Umbau, kein neuer Endpunkt, kein Eingriff in `beitrag.js`.

### 3. Service Worker `src/Mys.Web/wwwroot/sw.js`

- `FASSUNG` von `'v6'` auf `'v7'` erhöht (Z. 9); Positivliste unverändert, `schreiben.js` steht bereits darin. Keine neue Datei angelegt.

### 4. Prüfungen `tests/Mys.Tests/`

- `OberflaecheTests.cs`: bestehende Prüfungen auf „Senden" umgestellt; neuer Prüffall `SchreibseiteComposerMitChipsUndSenden` (genau eine `textarea` mit `id="aushang-text"`, `aria-label="Senden"`, vier Chip-Beschriftungen, Gegenbeispiel „Speichern" als Knopf nicht mehr); `SwFassungIstV6` → `SwFassungIstV7`; Hilfsmethode `Zaehle` ergänzt.
- `PwaOfflineTests.cs`: `PositivlisteHatKeineTotenEintraege` belegt zusätzlich `schreiben.js` in der Positivliste.
- `EinbaupfadTests.cs` unberührt (prüft keine Seitenliste).
- Keine neue Tabelle; Aufräum-Blöcke unverändert: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **47**.

### 5. Nachweise

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener Prüfdatenbank `mys_test` (Container `mys-mys-db-1`, Port 5435, Passwort per `ALTER USER mys PASSWORD …` gesetzt): **415 gesamt, 415 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (6 m 36 s). Vorher 414; +1 neuer Oberflächenprüffall.
- `grep -n "FASSUNG = 'v7'" src/Mys.Web/wwwroot/sw.js` → Z. 9.
- `grep -n "Art:\|Ort:\|Zeit:\|Empfängerkreis:" src/Mys.Web/wwwroot/schreiben.html` → Z. 106, 114, 122, 130.
- `grep -n "0.27\|Umgesetzt in .MYS-12-03\|Chips (Art, Ort, Zeit, Empfängerkreis)\|Chips in A4" uistructure.md` → Z. 3, 439, 575, 583.
- `git diff --stat`: `app.css` +13, `schreiben.html` +144/−, `schreiben.js` +285/−, `sw.js` 2, `OberflaecheTests.cs` +55, `PwaOfflineTests.cs` +1, `uistructure.md` 10.

### 6. Eigene Entscheidungen `[ENT]`

- **Zeit-Vorbelegung:** Die Voreinstellung speichert `zeitVon`/`zeitBis` als Tageszeit (`HH:mm`), das Formularfeld ist `datetime-local`. Beim Vorbelegen wird das heutige Datum mit `zeitVon` gesetzt; beim Ändern des Zeit-Chips werden `zeitVon` und `zeitBis` auf die gewählte Uhrzeit gesetzt (bzw. `null` bei leer). Begründung: einzige vorhandene Zeitbindung, kein neues Feld.
- **Ort-Vorbelegung:** `ortId` = Heimatort → Auswahl leer („Keine Angabe (mein Ort)"); `ortId` eines Nachbarn → `nachbar:<Name>`; „Anderer Ort"/„Standort" senden `ortId = null`. Begründung: Voreinstellung kennt nur eine Orts-ID.
- **Art/Ort/Zeit nach Erfolg:** `formularZuruecksetzen()` wendet die Voreinstellungen erneut an (statt hart auf `nicht_bestimmt`/leer), damit der Composer für den nächsten Beitrag vorbelegt bleibt.
- **Chips abgeschaltet:** `disabled`, solange `!darfSchreiben() || !voreinstellungenAktiv || laeuft`; `voreinstellungenAktiv` wird nur bei erfolgreichem `GET` gesetzt.
