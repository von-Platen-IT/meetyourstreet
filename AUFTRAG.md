# Auftrag an Zoo Code

Kennung: MYS-12-22
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-22 · Eine Erinnerung vor dem Termin — wer zugesagt hat, sieht „Termin steht bevor“

Rolle: **eine Abfrage, ein Antwortfeld, eine Anzeige, Prüffälle, Doku.** Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration.
Grundlage: `db/mys-schema.sql` (`zusage` Z. 555–567, `termin` Z. 574–596); `datastructure.md` § 29; `uistructure.md` § 19.9; `docs/01-mys-schnittstelle.md` (`GET /benachrichtigungen`, Z. 46); `README.md` § 1.8; `docs/entscheidungen.md` **E-MYS-166**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 60–134) berechnet zwei gespeicherte Gruppen und eine berechnete: `nachrichten` (Z. 86–99), `absagen` (Z. 101–134, seit `MYS-12-21`), `neuigkeiten` (Z. 136–153). Schwelle ist `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am` (Z. 84). Datensätze `BenachrichtigungZeile` (Z. 10–15) und `BenachrichtigungListe` (Z. 21–27).
2. Die Methode bekommt **`DateTimeOffset jetzt`** schon übergeben (Z. 62; Aufrufer `src/Mys.Web/BenachrichtigungEndpunkte.cs` Z. 48–49 mit `DateTimeOffset.UtcNow`) — dieser Wert wird heute nicht ausgewertet und ist die Grundlage für das Zeitfenster.
3. Eine Absage erreicht die Zusager (`MYS-12-21`). Eine **Erinnerung vor** dem Termin gibt es nicht: `termin.beginn_am` (Z. 583) wird nur gelesen, wenn der Zusager den Beitrag oder A11 selbst öffnet. Wer zugesagt hat, muss den Termin aus dem Gedächtnis treffen.

### Umsetzung
1. **Abfrage (`src/Mys.Data/BenachrichtigungAblaeufe.cs`):** in `BenachrichtigungenLesenAsync` eine vierte, **berechnete** Gruppe `erinnerungen` ermitteln, **nach** `nachrichten` und **vor** `absagen`:
   `SELECT t.titel, t.beginn_am FROM termin t JOIN beitrag b ON b.beitrag_id = t.beitrag_id JOIN zusage z ON z.beitrag_id = t.beitrag_id WHERE z.konto_id = @KontoId AND z.zustand = 'zugesagt' AND t.zustand IN ('geplant', 'bestaetigt') AND t.beginn_am > @Jetzt AND t.beginn_am <= @Jetzt + interval '24 hours' AND t.beginn_am - interval '24 hours' > @Schwelle AND b.zustand = 'veroeffentlicht' AND NOT EXISTS (…ausblenden wie in `PinnwandAsync`, Z. 475–505…) ORDER BY t.beginn_am ASC`.
   `@Jetzt` = der übergebene Parameter, `@Schwelle` = vorhandene Schwelle. Verdichtung zu **höchstens einer** Zeile: `art = "erinnerung"`, `titel = "Termin steht bevor"`, `anzahl` = Anzahl der Treffer, `zeit` = **nächster** Beginn (`treffer[0].BeginnAm`). Eigene kleine Hilfsklasse `ErinnerungTreffer` (`Titel`, `BeginnAm`) neben `AbsageTreffer` (Z. 54–58). Eine eigene Abfrage, kein Umbau der drei vorhandenen Gruppen. **Kein** Filter auf `sperre`, Reichweite oder `termin.sichtbarkeit`: die Zusage ist die eigene Handlung des Lesers (gleiche Begründung wie E-MYS-165); Lesbarkeit (`veroeffentlicht`, nicht ausgeblendet) bleibt Bedingung.
2. **Antwortform:** `BenachrichtigungListe` bekommt das Feld `erinnerungen` (JsonPropertyName `"erinnerungen"`) **zwischen** `nachrichten` und `absagen`; `gesamt` = Summe der `anzahl` aller vier Listen; der leere Rückweg (Z. 79–82) bleibt vier Listen. `gesehen_am`, `nachrichten`, `absagen`, `neuigkeiten` unverändert.
3. **Anzeige (`src/Mys.Web/wwwroot/index.html`, Hinweisbalken):** ein weiteres `<template x-if="hinweise.erinnerungen.length > 0">` **zwischen** dem Nachrichten- und dem Absagen-Template, Text nach dem vorhandenen Muster (`titel + ' (' + anzahl + ')'`). Nur `index.html`; `app.js` bleibt unberührt. `index.html` steht **nicht** in der Positivliste `sw.js` — bleibt `FASSUNG = 'v20'`. Wird doch eine gelistete Datei geändert, `FASSUNG` erhöhen (E-MYS-127).
4. **Doku:** `uistructure.md` § 19.9 (feste Reihenfolge: Nachrichten, **Erinnerungen**, Absagen, Neuigkeiten; Erinnerung ab 24 Stunden vor dem Beginn, nur für Zusager, verschwindet mit dem Lesestand), `docs/01-mys-schnittstelle.md` Z. 46 (Feld `erinnerungen`, `art = "erinnerung"`, `gesamt` über vier Listen), `datastructure.md` § 29 (ein Satz: die Erinnerung ist berechnet, kein Schreibweg; Grundlage `zusage` + `termin.beginn_am`, Fenster 24 Stunden, Lesestand als Schwelle), `README.md` § 1.8 (Paketliste `12-22`, Satz „eine Erinnerung vor dem Termin“).
5. **Doku-Häppchen (im selben Paket):** in `uistructure.md` UI-02 fehlt der Eintrag für `MYS-12-21` (dort wurde `index.html` geändert, aber keine Prüfsumme gebucht). Ergänze **einen** Eintrag „eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-21/12-22)“ mit `sha256sum` von `index.html` **nach** dieser Änderung und dem Stand `sw.js` Fassung `v20` samt Prüfsumme. Fassungen der vier Dokumente fortschreiben.

### Prüffälle (in `tests/Mys.Tests/BenachrichtigungTests.cs` ergänzen, Muster dort; keine neue Tabelle, die Aufräum-Blöcke bleiben unverändert)
(a) Zusage (`zugesagt`), Termin in **2 Stunden**, Schwelle 1 Tag zurück → `erinnerungen` enthält genau eine Zeile mit `art = "erinnerung"`, `anzahl = 1`, `titel = "Termin steht bevor"`, und `gesamt` zählt sie mit.
(b) Termin in **30 Stunden** → keine Erinnerung.
(c) Termin in der **Vergangenheit** → keine Erinnerung.
(d) Termin in 2 Stunden, aber **abgesagt** (`zustand = 'abgesagt'`, `abgesagt_am` gesetzt) → keine Erinnerung.
(e) **Zurückgezogene** Zusage (`zurueckgezogen`) → keine Erinnerung.
(f) **Lesestand:** Termin in 2 Stunden, `konto.benachrichtigungen_gesehen_am` **nach** dem Fensterbeginn (also innerhalb der letzten 24 Stunden vor dem Termin) → keine Erinnerung; mit zurückgesetzter Schwelle → Erinnerung (Lesestand wirkt).
(g) **Ausgeblendeter** bzw. nicht veröffentlichter Beitrag mit Termin in 2 Stunden → keine Erinnerung.
(h) **Reihenfolge:** der Fall `ReihenfolgeNachrichtenAbsagenNeuigkeiten` wird erweitert — mit neuer Nachricht, Erinnerung, Absage und neuer Neuigkeit zugleich steht `nachrichten` vor `erinnerungen` vor `absagen` vor `neuigkeiten` (Reihenfolge im Antwortkörper), und `gesamt` = Summe aller vier.
Prüfe alle vorhandenen `TerminAnlegenAsync`-Aufrufe in dieser Datei: liegt ein Termin in der Zukunft und besteht eine Zusage, kann die Schwelle den Fall auslösen — dann den Fall auf die neue Regel einstellen (Schwelle setzen), nicht die Erwartung verbiegen.

### Abnahme
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank: **mindestens 501 gesamt (494 + 7 neue Fälle), 0 fehlgeschlagen**; die genaue Zahl im Bericht.
- Belege im Bericht mit Zeilennummern: Abfrage, Antwortfeld, Anzeige in `index.html`, `sw.js`-Stand (weiter `v20`), `gesamt`-Berechnung, UI-02-Eintrag.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.

### Grenzen
- Kein Mail- und kein Push-Versand (Stufe 2 hat keinen Versandweg), keine Vorlaufzeit-Einstellung je Konto, keine wiederkehrenden Termine.
- Keine gespeicherten Hinweiszeilen, kein neues Feld in `konto`, kein Papierkorb, keine Änderung an `zusage` oder `termin`.
- Kein Filter auf Sperre, Reichweite oder `termin.sichtbarkeit` in dieser Gruppe (E-MYS-166).
