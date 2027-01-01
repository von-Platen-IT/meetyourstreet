# Auftrag an Zoo Code

Kennung: MYS-12-24
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-24 · Jemand möchte dich kontaktieren — „Neue Kontaktanfragen“

Rolle: **eine Abfrage, ein Antwortfeld, eine Anzeige, Prüffälle, Doku.** Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration.
Grundlage: `db/mys-schema.sql` (`kontaktanfrage` Z. 333 ff., Felder `von_konto_id`, `an_konto_id`, `zustand`, `erstellt_am`); `src/Mys.Data/KontaktanfrageRepository.cs` (`EigeneOffeneAsync` Z. 77 ff.); `datastructure.md` § 31; `uistructure.md` § 19.9; `docs/01-mys-schnittstelle.md` (`GET /benachrichtigungen`, Z. 46); `README.md` § 1.8; `docs/entscheidungen.md` **E-MYS-168**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 76 ff.) berechnet nach `MYS-12-23` fünf Gruppen in fester Reihenfolge: `nachrichten` (Z. 103 ff.), `antworten` (Z. 118 ff., Hilfsklasse `AntwortTreffer` Z. 70), `erinnerungen`, `absagen`, `neuigkeiten`. Schwelle ist `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am`. Datensätze `BenachrichtigungZeile` (`art`, `anzahl`, `titel`, `zeit`) und `BenachrichtigungListe` (Feld `antworten` Z. 26).
2. Eine Kontaktanfrage steht in `kontaktanfrage` mit `zustand = 'offen'` (`db/mys-schema.sql` Z. 338), gerichtet an `an_konto_id`, mit `erstellt_am`. `KontaktanfrageRepository.EigeneOffeneAsync(kontoId)` (Z. 77 ff.) liefert alle offenen Anfragen **in beide Richtungen** als `KontaktanfrageEintrag` (`AnKontoId`, `VonKontoId`, `ErstelltAm`, `Zustand`).
3. Wer eine Anfrage bekommt, erfährt es heute nur auf der Konto-Seite (`GET /api/mys/v1/kontaktanfragen`, `src/Mys.Web/KontaktEndpunkte.cs` Z. 287). Die Hinweiszeile der Startseite meldet sie nicht — dieselbe Lücke, die `MYS-12-23` für Antworten geschlossen hat.

### Umsetzung
1. **Abfrage (`src/Mys.Data/BenachrichtigungAblaeufe.cs`):** in `BenachrichtigungenLesenAsync` eine sechste, **berechnete** Gruppe `anfragen` ermitteln, **nach** `nachrichten` und **vor** `antworten`:
   `var offene = new KontaktanfrageRepository(_db).EigeneOffeneAsync(kontoId);` danach im Dienst filtern auf `f.AnKontoId == kontoId` (nur **eingehende** Anfragen) und `f.ErstelltAm > schwelle`; Sortierung absteigend nach `ErstelltAm`. Keine neue Abfrage, keine neue Methode im Repository — die vorhandene wiederverwenden (`KontaktanfrageRepository` wird mit `new …(_db)` erzeugt, wie in `KontaktEndpunkte.cs`; keine Registrierung ändern).
   Verdichtung zu **höchstens einer** Zeile: `art = "anfrage"`, `titel = "Neue Kontaktanfragen"`, `anzahl` = Anzahl der Treffer, `zeit` = **jüngste** Anfrage. Ausgehende offene Anfragen (`VonKontoId == kontoId`) zählen **nicht**. Kein Filter auf `sperre`, Reichweite oder `kreis` (dieselbe Begründung wie E-MYS-165/166/167); die Anfrage ist an mein Konto gerichtet.
2. **Antwortform (`src/Mys.Data/BenachrichtigungAblaeufe.cs`):** `BenachrichtigungListe` bekommt das Feld `anfragen` (JsonPropertyName `"anfragen"`) **zwischen** `nachrichten` und `antworten`; `gesamt` = Summe der `anzahl` aller **sechs** Listen; der leere Rückweg (Konto unbekannt) bleibt sechs Listen. `gesehen_am`, `nachrichten`, `antworten`, `erinnerungen`, `absagen`, `neuigkeiten` unverändert.
3. **Anzeige (`src/Mys.Web/wwwroot/index.html`, Hinweisbalken):** ein weiteres `<template x-if="hinweise.anfragen.length > 0">` **zwischen** dem Nachrichten- und dem Antworten-Template, Text nach dem vorhandenen Muster (`titel + ' (' + anzahl + ')'`). Nur `index.html`; `app.js` bleibt unberührt. `index.html` steht **nicht** in der Positivliste `sw.js` — bleibt `FASSUNG = 'v20'`. Wird doch eine gelistete Datei geändert, `FASSUNG` erhöhen (E-MYS-127).
4. **Doku:** `uistructure.md` § 19.9 (feste Reihenfolge: Nachrichten, **Kontaktanfragen**, Antworten, Erinnerungen, Absagen, Neuigkeiten; Anfragen sieht nur, wer Empfänger einer offenen Anfrage ist, seit dem Lesestand), `docs/01-mys-schnittstelle.md` Z. 46 (Feld `anfragen`, `art = "anfrage"`, `gesamt` über sechs Listen), `datastructure.md` § 31 (ein Satz: die Anfragegruppe ist berechnet, kein Schreibweg; Grundlage `kontaktanfrage` mit `zustand = 'offen'` und `an_konto_id`, Lesestand als Schwelle), `README.md` § 1.8 (Paketliste `12-24`, Satz „eine offene Kontaktanfrage wird gemeldet“).
5. **Doku-Häppchen (im selben Paket):** in `uistructure.md` UI-02 einen Eintrag „eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-24)“ mit `sha256sum` von `index.html` **nach** dieser Änderung und dem Stand `sw.js` Fassung `v20` samt Prüfsumme. Fassungen der vier Dokumente fortschreiben.

### Prüffälle (in `tests/Mys.Tests/BenachrichtigungTests.cs` ergänzen, Muster dort; keine neue Tabelle, die Aufräum-Blöcke bleiben unverändert)
(a) Fremdes Konto stellt eine Kontaktanfrage an mich, `erstellt_am` **nach** der Schwelle → `anfragen` enthält genau eine Zeile mit `art = "anfrage"`, `anzahl = 1`, `titel = "Neue Kontaktanfragen"`, und `gesamt` zählt sie mit.
(b) **Meine eigene ausgehende** Anfrage (ich bin `von_konto_id`) → keine Anfragezeile.
(c) Anfrage **vor** der Schwelle (`erstellt_am` älter als `benachrichtigungen_gesehen_am`) → keine Anfragezeile.
(d) Anfrage in anderem Zustand (`angenommen`, `abgelehnt`, `zurueckgezogen`) → keine Anfragezeile.
(e) Zwei offene Anfragen verschiedener Konten → **eine** Zeile mit `anzahl = 2`, `zeit` = jüngste Anfrage.
(f) `ReihenfolgeNachrichtenAbsagenNeuigkeiten` erweitern: `nachrichten` < `anfragen` < `antworten` < `erinnerungen` < `absagen` < `neuigkeiten` (Rohreihenfolge der JSON-Felder).
Hilfsmittel: für (a)–(e) die Anfrage direkt per SQL einfügen (`INSERT INTO kontaktanfrage (von_konto_id, an_konto_id, zustand, erstellt_am) VALUES (…)`) — es gibt keinen zweckfreien Weg über die Oberfläche, und der Endpunkt prüft Rechte, die hier nicht der Prüfgegenstand sind. Die Konten mit `RegistriereUndMeldeAnAsync` anlegen.

### Abnahme
- `dotnet build Mys.slnx -c Release` ohne Warnung und Fehler.
- Voller Prüflauf mit **frischer eigener** Prüfdatenbank (Port 5435), Zahl im Bericht; die neuen Fälle müssen grün sein.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.
- Im Bericht: Zeilenangaben zu Abfrage, Antwortform, Template, Doku und Prüffällen; die selbst gerechneten `sha256sum`-Werte.
