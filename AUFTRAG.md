# Auftrag an Zoo Code

Kennung: MYS-12-17
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-17 · „Art: Termin" wird ein echter Kalendereintrag — Beginn, Ende, ganztägig in Ortszeit

Rolle: **keine Schemaänderung, eine Kernregel, ein Datenweg, zwei Endpunkte (Prüfung), Oberfläche,
Prüffälle, Doku.**
Grundlage: `uistructure.md` A4 (§ 12.9) und A11 (§ 14, „Nur lesend"); `datastructure.md` § 29 und
BEITRAG-07 (Z. 659); `docs/01-mys-schnittstelle.md`; `docs/entscheidungen.md` **E-MYS-161** —
diese Datei und `AUFTRAG.md`/`docs/entscheidungen.md` sind **nicht** Teil des Pakets.

### Ausgangslage (im Bericht mit Zeilen belegen)
1. `src/Mys.Web/wwwroot/schreiben.js` `aushangSenden()` (Z. 389 ff.) sendet **immer**
   `POST /api/mys/v1/beitraege` — auch wenn im Composer `art = 'Termin'` gewählt ist
   (Auswahl in `schreiben.html` Z. 152 ff.). Es entsteht nur ein Beitrag; ein `termin`-Datensatz
   und damit ein Eintrag in A11 (`termine.html`) entsteht **nie**. Wer „Termin" wählt, bekommt
   keinen Kalendereintrag.
2. `POST /api/mys/v1/termine` (`src/Mys.Web/TerminEndpunkte.cs` Z. 87 →
   `TerminAblaeufe.AnlegenAsync`) legt Beitrag **und** Termin an (Art fest „Termin"), verlangt
   `titel`, `beschreibung`, `beginn_am`, `ende_am`, `zeitzone`, `sichtbarkeit`,
   `idempotenz_schluessel` und antwortet `{ termin_id, beitrag_id }` (Z. 39–41).
3. `ganztaegig` wird heute nur gespeichert (`db/mys-schema.sql` Z. 583) — es gibt **keine** Regel
   (Beginn/Ende dürfen beliebig sein) und **keine** Anzeige; `datastructure.md` Z. 659 führt
   BEITRAG-07 als Vorschlag (`[VOR]`).
4. Die Tagesabfrage rechnet bereits in Ortszeit: `TerminEndpunkte.cs` Z. 156–159 wandelt `von`/`bis`
   mit der IANA-Zeitzone in UTC-Grenzen um. A11 zeigt je Termin aber nur
   „bis <Uhrzeit>" (`termine.html` Z. 150) und kennt „ganztägig" nicht.

### Entscheidung (E-MYS-161, genau so umsetzen)
1. **Composer:** In `schreiben.html` erscheint bei `art === 'Termin'` ein eigener Block mit
   „Beginn" und „Ende" (`<input type="datetime-local">`), einem Schalter „Ganztägig" und dem Satz
   „Beginn und Ende sind Pflicht." Außerhalb der Art `Termin` bleibt der Block verborgen
   (`x-show`), bestehende Felder und Zurücksetzen bleiben unverändert.
2. **Senden:** In `schreiben.js` `aushangSenden()` sendet bei `art === 'Termin'`
   `POST /api/mys/v1/termine` statt `/beitraege` mit
   `{ ort_id, titel (erster Absatz des Textes, nach Trim 1–200 Zeichen), beschreibung (voller Text),
   beginn_am, ende_am, zeitzone, ganztaegig, sichtbarkeit: 'oeffentlich', idempotenz_schluessel }`.
   `beginn_am`/`ende_am` gehen als ISO-8601 **mit Zeitzonen-Versatz** aus dem Gerät
   (`new Date(wert)`, Umrechnung nicht im Browser nachbauen, U2). `zeitzone` =
   `Intl.DateTimeFormat().resolvedOptions().timeZone`, Ersatzwert `Europe/Berlin`. Bei
   `ganztaegig = true` werden aus dem Datum lokale Mitternacht (`00:00` des Tages) und `00:00` des
   Folgetags. Die Textprüfung (10–2000 Zeichen) bleibt wie heute; fehlende Zeiten ergeben
   „Bitte gib Beginn und Ende an." ohne Aufruf.
3. **Erfolg und Fehler:** Erfolg zeigt die bestehende Bestätigung mit Verweis auf
   `beitrag.html?id=<antwort.beitrag_id>`; ein `400` zeigt den `detail`-Text der Problem-Antwort
   (M16, einfache Sprache) und den Code klein darunter. `409` (Idempotenz) bleibt wie bei
   `/beitraege` behandelt.
4. **Ganztägig-Regel im Dienst:** neue reine Regel
   `TerminRegeln.IstGanztagsZeitraumGueltig(DateTimeOffset beginn, DateTimeOffset ende, string zeitzone)`
   — bei `ganztaegig` muss der Beginn in `zeitzone` genau `00:00` sein und das Ende genau `00:00`
   des **folgenden** Kalendertags; die Tageslänge darf 23, 24 oder 25 Stunden betragen
   (Zeitumstellung). Angewendet **zweifach**: in `TerminEndpunkte.AnlegenAsync` vor dem Aufruf
   (eigene `400`-Antwort „Bei einem ganztägigen Termin müssen Beginn und Ende auf Mitternacht in
   der Zeitzone des Termins liegen.") und in `TerminAblaeufe.AnlegenAsync` (sowie in
   `BearbeitenAsync`, wenn `ganztaegig` gesetzt ist) als `TerminAblaufFehler.Eingabe` — die
   Aufzählung `TerminAblaufFehler` bleibt unverändert, damit bestehende Prüfungen weiterlaufen.
5. **Anzeige A11:** `termine.js` bekommt `zeitraumText(t)` (Formatierung, keine Fachlogik):
   `ganztaegig` → „Ganztägig", sonst wie heute „bis <Uhrzeit>"; `termine.html` Z. 150 auf diese
   Funktion umstellen.
6. **`sw.js`:** `FASSUNG = 'v17'` → `'v18'` (Z. 9); die Fassungsprüfungen in
   `tests/Mys.Tests/OberflaecheTests.cs` (Z. 1221), `KontoVoreinstellungenOberflaecheTests.cs`
   (Z. 144) und `VerlaufOberflaecheTests.cs` (Z. 154) mitziehen und UI-02 fortschreiben.
7. **Prüffälle** in neuer Datei `tests/Mys.Tests/TerminGanztagsTests.cs` (Aufbau und Helfer wie
   `tests/Mys.Tests/TerminEndpunkteTests.cs`: `RegistriereUeberEndpunktAsync`, `MitCookie`):
   (a) ganztägig `2027-03-28 00:00` bis `2027-03-29 00:00` Europe/Berlin (Frühjahrs-Umstellung,
   23 h) → 201, `ganztaegig: true`, Ende `2027-03-28T22:00:00Z`;
   (b) ganztägig `2027-10-31 00:00` bis `2027-11-01 00:00` (Herbst-Umstellung, 25 h) → 201;
   (c) ganztägig mit Beginn `09:00` → 400 mit der Meldung aus Punkt 4;
   (d) Termin `20:00–22:00` erscheint in der Tagesliste **desselben** Tages (`von`/`bis` = Tag);
   (e) Termin `23:00–01:00` erscheint an **beiden** Tagen;
   (f) `POST /termine/{id}/absagen` → `zustand = abgesagt`, der Termin bleibt mit `absage_grund`
   in der Tagesliste.
8. **Doku:** `datastructure.md` BEITRAG-07 von `[VOR]` auf `[ENT]` (Wahl und Begründung in einem
   Satz) und die Zeile `ganztaegig` in § 29 auf die Regel verweisen, Fassung hoch;
   `uistructure.md` A4 (Termin-Felder im Composer, „gebaut mit `MYS-12-17`") und A11 (Anzeige
   „Ganztägig"), UI-02 mit den neuen Prüfsummen (`schreiben.html`, `schreiben.js`, `termine.js`,
   `sw.js` Fassung `v18`), Fassung hoch; `docs/01-mys-schnittstelle.md` (POST `/termine`: Felder,
   ganztaegig-Regel, beide `400`-Fälle), Fassung hoch; `README.md` § 1.8 Punkt 3 („Termine aus dem
   Composer, ganztägig in Ortszeit") und Paketliste um `12-17`, Fassung hoch.

### Erlaubte Dateien (nur diese)
`src/Mys.Core/TerminRegeln.cs`, `src/Mys.Data/TerminAblaeufe.cs`, `src/Mys.Web/TerminEndpunkte.cs`,
`src/Mys.Web/wwwroot/schreiben.html`, `src/Mys.Web/wwwroot/schreiben.js`,
`src/Mys.Web/wwwroot/termine.html`, `src/Mys.Web/wwwroot/termine.js`,
`src/Mys.Web/wwwroot/sw.js`, `tests/Mys.Tests/TerminGanztagsTests.cs` (neu),
`tests/Mys.Tests/OberflaecheTests.cs`, `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`,
`tests/Mys.Tests/VerlaufOberflaecheTests.cs`, `datastructure.md`, `uistructure.md`, `README.md`,
`docs/01-mys-schnittstelle.md`, `BERICHT.md`.
**Nicht anfassen:** `docs/entscheidungen.md`, `AUFTRAG.md`, `db/mys-schema.sql` (keine
Schemaänderung), alles unter `src/Mys.Core/Rwi/`, `scripts/`, `TerminwahlEndpunkte.cs`,
`BeitragEndpunkte.cs`, `tests/Mys.Tests/TerminEndpunkteTests.cs` (nur lesen).

### Prüfungen (im Bericht mit Zahlen)
- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler).
- Voller Lauf mit **eigener frischer** Prüfdatenbank (`CREATE DATABASE mys_test_… OWNER mys`,
  `ALTER USER mys PASSWORD` vorher, `MYS_TEST_CONNECTION=…` Port 5435) — Ausgangslage **465**,
  danach 465 + die neuen Fälle, 0 fehlgeschlagen. Keine neuen Tabellen → kein neuer Aufräum-Block.
- `grep`-Belege: `IstGanztagsZeitraumGueltig` in `TerminRegeln.cs` und an **beiden** Aufrufstellen;
  `POST`-Zweig `/termine` in `schreiben.js`; „Ganztägig" in `termine.js`; `FASSUNG = 'v18'`;
  Gegenprobe `grep -rn "v17" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer.
- Prüfsummen in UI-02 selbst nachrechnen (`sha256sum`) und im Bericht nennen.
