# Rückmeldung von Zoo Code

Kennung: MYS-12-19
Status: FERTIG

## Auftrag

WP-12-19 · Termin ändern im eigenen Beitrag: Zeitraum korrigieren, ohne zweiten Weg

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-163.

## Umsetzung

- **Lese-Feld:** `BeitragTerminKopf` trägt zusätzlich `titel`, `beschreibung`, `sichtbarkeit`
  (`src/Mys.Data/BeitragVerlaufAblaeufe.cs` Z. 37, 38, 43); gefüllt in `VerlaufLesenAsync` aus
  demselben `TerminEintrag` (Z. 140–152). Keine Spalte, kein Endpunkt.
- **Beitragsseite:** Knopf „Termin ändern“ bei `eigener_beitrag` und nicht abgesagtem Termin
  (`src/Mys.Web/wwwroot/beitrag.html` Z. 222–224), Formular mit Titel, Beginn, Ende
  (`datetime-local`) und Schalter „Ganztägig“ (Z. 249–286).
- **Verhalten:** `darfTerminAendern()` (`beitrag.js` Z. 292), `terminBearbeitenOeffnen`,
  `terminGanztagsUmschalten` (Mitternacht → Folgetag in Ortszeit, Muster `terminKoerperBauen`),
  `terminAenderungSenden` sendet `PATCH /api/mys/v1/termine/{termin_id}` mit `titel`,
  `beschreibung` (= `beitrag.text`), `beginn_am`, `ende_am`, `zeitzone` (= `termin.zeitzone`),
  `ganztaegig`, `sichtbarkeit` (= `termin.sichtbarkeit`) (`beitrag.js` Z. 406–480, PATCH Z. 437);
  `200` lädt den Beitrag neu, `400`/`403`/`404` zeigt `detail`-Text mit Code klein darunter.
- **A11/A3:** `uistructure.md` Z. 219 (Aktion 11), Z. 230 (Datenbindung), Z. 706 (A11-Satz);
  UI-02 um die Prüfsummen der geänderten Dateien ergänzt.
- **`sw.js`:** `FASSUNG = 'v20'` (Z. 9); Fassungsprüfungen in `OberflaecheTests.cs`,
  `KontoVoreinstellungenOberflaecheTests.cs`, `VerlaufOberflaecheTests.cs` mitgezogen.
- **Doku:** `docs/01-mys-schnittstelle.md` Z. 28 (Antwortfelder `termin`), Z. 82 (`PATCH` vom
  Beitrag genutzt); `datastructure.md` § 29 Z. 581; `README.md` § 1.8 Z. 216–217 und Paketliste
  Z. 234.
- **Prüffälle:** neue Datei `tests/Mys.Tests/TerminBearbeitenTests.cs` (5 Fälle a–e); Nachtrag in
  `tests/Mys.Tests/TerminGanztagsTests.cs` (Herbstumstellung prüft jetzt `ende_am`).

## Prüfung

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank `mys_test` (Container `mys-mys-db-1`, Port 5435):
  **482 gesamt, 482 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (8m 01s).
- Gegenprobe: `grep -rn "v19" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → leer.
- Belege: `BeitragTerminKopf` Z. 37/38/43; Knopf `beitrag.html` Z. 224; `PATCH` `beitrag.js`
  Z. 437; `FASSUNG = 'v20'` `sw.js` Z. 9.

## Fehlende Nachweise

- Keine. Kein neuer Endpunkt, keine Tabelle, keine Spalte, keine Änderung unter
  `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.
