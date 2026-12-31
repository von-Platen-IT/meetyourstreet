# Rückmeldung von Zoo Code

Kennung: MYS-12-07
Status: FERTIG

Geänderte Dateien (9 Projektdateien + BERICHT.md):
- `datastructure.md` Z. 1012, 1017 (Fassung 0.12): Zeile `gespraech`/`gespraech_teilnehmer`/`nachricht` auf „bleibt lokal — kein Verhältnis (P1, E30; `[ENT]` E-MYS-151)", Spalte „wird Verhältnis (Bezug)" = „—"; Satz in „Wahrheit und Rechte" ergänzt.
- `README.md` Z. 186, 221–225 (Fassung 0.13): § 1.7 Halbsatz zu `12-06B` durch „Unterhaltungen werden **nicht** in den RWI geschrieben (`[ENT]` E-MYS-151)" ersetzt; § 1.8 `12-06B` aus der Paketliste entfernt, `12-07` mit „(gebaut)" vermerkt.
- `docs/01-mys-schnittstelle.md` Z. 258 (Fassung 0.25): § 10 Satz zu den übrigen Verhältnissen auf „Gespräche werden nicht exportiert (`[ENT]` E-MYS-151); Initiative, Termin und Hilfe folgen in eigenen Paketen" geändert; Pfade/Codes/Feldnamen unverändert, kein neuer Endpunkt.
- `uistructure.md` Z. 189, 196–199, 224, 473, 486, 590 (Fassung 0.30): § 5.2 Punkt 4, § 5.3, § 5.5, § 12.9 auf den gebauten Stand; UI-15 „Verlauf auf A3" `[ENT]` ergänzt; UI-02 um Fassung/Prüfsummen der geänderten Dateien nachgezogen.
- `src/Mys.Web/wwwroot/beitrag.html` Z. 114–170: Antworten als Blasen mit Tagestrenner/Einrückung; Eingabezeile `<textarea rows="1">` mit Senden-Pfeil (`aria-label="Antwort senden"`), Empfängerkreis sichtbar, Meldungen erhalten.
- `src/Mys.Web/wwwroot/beitrag.js` Z. 608–749: `tagSchluessel`/`tagText`/`verlaufMitTrennern` (Heute/Gestern/TT.MM.JJJJ, Einrückung über `elternbeitrag_id`), `eingabeAnpassen`, `eingabeTaste` (Enter sendet, Umschalt+Enter Zeilenumbruch), `antwortSenden` mit vorläufiger Blase vor `fetch`, Verwerfen nach `201`/Fehler, Text bleibt bei Fehler im Feld.
- `src/Mys.Web/wwwroot/app.css` Z. 80–128: Stile für `.verlauf`, `.tagestrenner`, `.antwort-blase`, `.antwort-eingerueckt`, `.antwort-vorlaeufig`, `.eingabezeile`, `.eingabe-text`, `.senden-pfeil` (Bootstrap-Variablen, WCAG AA).
- `src/Mys.Web/wwwroot/sw.js` Z. 9: `FASSUNG` `'v9'` → `'v10'`.
- `tests/Mys.Tests/VerlaufOberflaecheTests.cs` Z. 87–163 (neu): sechs Prüffälle (Eingabezeile/kein „Antwort senden"-Knopf, Tagestrenner/Einrückung, Enter/Umschalt+Enter, vorläufige Blase vor `fetch`, `sw.js` `'v10'`, bestehende Pfade/`crypto.randomUUID`).

Eigene Entscheidungen `[ENT]`:
- `BeitragsSkriptBehandeltEnterUndUmschaltEnter` prüft `@keydown` in `beitrag.html` und `eingabeTaste`/`shiftKey`/`preventDefault` in `beitrag.js` (Z. 123–125), weil die keydown-Bindung in der Vorlage steht und die Behandlung im Skript; der erste Lauf war rot, weil der Test fälschlich das Wort „keydown" im Skript suchte.
- Tagestrenner-Berechnung einmalig in `beitrag.js` (`verlaufMitTrennern`), keine Kopie in `app.js`.
- Einrückung nur eine Ebene: `elternbeitrag_id && elternbeitrag_id !== this.beitragId`.

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (`MYS_TEST_CONNECTION=…Port=5435…`, `mys_test`): **443 gesamt, 443 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (7m 12s).
- `sw.js` trägt `'v10'`; Aufräum-Blöcke `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **48 = 48**.
- Fassungsnummern: `datastructure.md` 0.12, `README.md` 0.13, `docs/01-mys-schnittstelle.md` 0.25, `uistructure.md` 0.30; `sw.js` `v10`.
- Prüfsummen in UI-02 gegen `sha256sum` bestätigt: `beitrag.html` `43161dcf…`, `beitrag.js` `0c9d1a1e…`, `app.css` `f937a1aa…`, `sw.js` `58e071d4…`.
- `OberflaecheTests.cs` unverändert: `Assert.Contains("Antwort senden", html)` bleibt über `aria-label` gültig; `WortwahlTests.cs` ohne Änderung grün.

Noch nicht geprüft: –
Blockierende Frage: –

Offene Punkte der Stufe 2: Gespräche A8, Startseite A2/„Für dich", Chips auf A3, neue Arten/Sichtbarkeiten, RWI-Änderungen; alles unter `12-06` mit E-MYS-151 erledigt.
