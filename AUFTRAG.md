# Auftrag an Zoo Code

Kennung: MYS-12-21
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-21 · Eine Absage erreicht die Zusager — „Termin abgesagt“ erscheint bei ihnen

Rolle: **eine Abfrage, ein Antwortfeld, eine Anzeige, Prüffälle, Doku.** Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration.
Grundlage: `db/mys-schema.sql` (`zusage` Z. 555–567, `termin` Z. 574–596); `datastructure.md` § 29; `uistructure.md` § 19.9; `docs/01-mys-schnittstelle.md` (`GET /benachrichtigungen`, Z. 46); `README.md` § 1.8; `docs/entscheidungen.md` **E-MYS-165**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 52–110) berechnet heute zwei Gruppen: `nachrichten` aus `GespraechRepository.EigeneAktiveAsync` und `neuigkeiten` aus `PinnwandAblaeufe.PinnwandLesenAsync` (Schwelle `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am`). Datensätze: `BenachrichtigungZeile(art, anzahl, titel, zeit)` (Z. 10–14) und `BenachrichtigungListe(gesehen_am, nachrichten, neuigkeiten, gesamt)` (Z. 20–25).
2. Eine Absage ist im Beitrag sichtbar (`MYS-12-18`), erreicht die Zusager aber nicht: `termin.zustand = 'abgesagt'` mit `abgesagt_am` (`db/mys-schema.sql` Z. 587–595) wird nur gelesen, wenn der Zusager den Beitrag selbst wieder öffnet. `zusage` (Z. 555–567) kennt nur `zugesagt`/`zurueckgezogen`.
3. Folge: Wer zugesagt hat, steht ohne Vorwarnung vor einem abgesagten Termin.

### Umsetzung
1. **Abfrage (`src/Mys.Data/BenachrichtigungAblaeufe.cs`):** in `BenachrichtigungenLesenAsync` eine dritte, **berechnete** Gruppe `absagen` ermitteln, **nach** `nachrichten` und **vor** `neuigkeiten`:
   `SELECT t.titel, t.abgesagt_am FROM termin t JOIN beitrag b ON b.beitrag_id = t.beitrag_id JOIN zusage z ON z.beitrag_id = t.beitrag_id WHERE z.konto_id = @KontoId AND z.zustand = 'zugesagt' AND t.zustand = 'abgesagt' AND t.abgesagt_am IS NOT NULL AND t.abgesagt_am > @Schwelle AND b.zustand = 'veroeffentlicht' AND NOT EXISTS (…ausblenden wie in `PinnwandAsync`, Z. 475–505…) ORDER BY t.abgesagt_am DESC`.
   Verdichtung zu **höchstens einer** Zeile: `art = "absage"`, `titel = "Termin abgesagt"`, `anzahl` = Anzahl der Treffer, `zeit` = jüngstes `abgesagt_am`. **Kein** Filter auf `sperre` und **kein** Reichweitenfilter (E-MYS-165: die Zusage ist die eigene Handlung des Lesers); Lesbarkeit (`veroeffentlicht`, nicht ausgeblendet) ist Bedingung. Eine eigene Abfrage, kein Umbau der beiden vorhandenen Gruppen.
2. **Antwortform:** `BenachrichtigungListe` bekommt das Feld `absagen` (JsonPropertyName `"absagen"`, `IReadOnlyList<BenachrichtigungZeile>`) **zwischen** `nachrichten` und `neuigkeiten`; `gesamt` = Summe der `anzahl` aller drei Listen. `gesehen_am`, `nachrichten`, `neuigkeiten` bleiben unverändert (keine Umbenennung, keine andere Reihenfolge).
3. **Anzeige (`src/Mys.Web/wwwroot/index.html`, Hinweisbalken Z. 108–119):** ein drittes `<template x-if="hinweise.absagen.length > 0">` **zwischen** dem Nachrichten- und dem Neuigkeiten-Template, Text nach dem vorhandenen Muster (`titel + ' (' + anzahl + ')'`). Nur `index.html`; `app.js` bleibt unberührt — `index.html` steht **nicht** in der Positivliste `sw.js` (Z. 13–40), also bleibt `FASSUNG = 'v20'`. Wird doch eine gelistete Datei geändert, `FASSUNG` erhöhen (E-MYS-127).
4. **Doku:** `uistructure.md` § 19.9 (feste Reihenfolge: Nachrichten, **Absagen**, Neuigkeiten; die Absage sieht nur, wer zugesagt hat), `docs/01-mys-schnittstelle.md` Z. 46 (Antwortfeld `absagen`, `art = "absage"`), `datastructure.md` § 29 (ein Satz: der Hinweis auf eine Absage ist berechnet, kein Schreibweg; Grundlage `zusage` + `termin.abgesagt_am`), `README.md` § 1.8 (Paketliste `12-21`, Satz „eine Absage erreicht die Zusager“). Fassungen fortschreiben.

### Prüffälle (in `tests/Mys.Tests/BenachrichtigungTests.cs` ergänzen, Muster dort; neue Tabelle entsteht nicht, die Aufräum-Blöcke bleiben unverändert)
(a) Zusage (`zustand = 'zugesagt'`) + Termin abgesagt **nach** der Schwelle → `absagen` enthält genau eine Zeile mit `art = "absage"`, `anzahl = 1`, `titel = "Termin abgesagt"`, und `gesamt` zählt sie mit.
(b) Zusage, Termin **nicht** abgesagt → keine Absage-Zeile.
(c) Absage **vor** der Schwelle → keine Absage-Zeile.
(d) Zurückgezogene Zusage (`zurueckgezogen`) → keine Absage-Zeile.
(e) Reihenfolge: mit neuer Nachricht, Absage und neuer Neuigkeit zugleich → `nachrichten` vor `absagen` vor `neuigkeiten` (Reihenfolge im Antwortkörper).
(f) Ausgeblendeter Beitrag bzw. nicht veröffentlichter Beitrag → keine Absage-Zeile; widerrufener Beitrag hat keinen Termin mehr (`MYS-12-20`) → ebenfalls keine.
Die bestehenden Fälle in `BenachrichtigungTests.cs` müssen grün bleiben; der Antwortkörper ohne Absage trägt `absagen: []`.

### Abnahme
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank: **488 + 6 = 494 gesamt, 0 fehlgeschlagen**.
- Belege im Bericht mit Zeilennummern: Abfrage, Antwortfeld, Anzeige in `index.html`, `sw.js`-Stand (weiter `v20`), `gesamt`-Berechnung.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.

### Grenzen
- Keine Erinnerung **vor** dem Termin, kein Mail- und kein Push-Versand (Stufe 2 hat keinen Versandweg).
- Keine gespeicherten Hinweiszeilen, kein Papierkorb, keine Zusage-Liste ändern.
- Kein Filter auf Sperre oder Reichweite in dieser Gruppe (E-MYS-165).
