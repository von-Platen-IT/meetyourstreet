# Rückmeldung von Zoo Code

Kennung: MYS-12-21
Status: FERTIG

## Auftrag

WP-12-21 · Eine Absage erreicht die Zusager — „Termin abgesagt“ erscheint bei ihnen

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-165.

## Ausgangslage (belegt)

- `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` berechnete zwei Gruppen: `nachrichten` (Z. 86–99) und `neuigkeiten` (Z. 136–153); Schwelle `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am` (Z. 84).
- `BenachrichtigungListe` trug `gesehen_am, nachrichten, neuigkeiten, gesamt` (vorher Z. 20–24).
- `termin.zustand = 'abgesagt'` mit `abgesagt_am` (`db/mys-schema.sql` Z. 587–595) und `zusage` (Z. 555–567) wurden nur beim Öffnen des Beitrags gelesen.

## Umsetzung

- **Abfrage** `src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 101–134: dritte, berechnete Gruppe `absagen` zwischen `nachrichten` und `neuigkeiten`; `termin JOIN beitrag JOIN zusage`, `z.zustand = 'zugesagt'`, `t.zustand = 'abgesagt'`, `t.abgesagt_am > @Schwelle`, `b.zustand = 'veroeffentlicht'`, Ausblenden ausgeschlossen (Z. 117–124), kein Sperre-/Reichweitenfilter; Verdichtung zu höchstens einer Zeile `art = "absage"`, `titel = "Termin abgesagt"`, `anzahl = treffer.Count`, `zeit = treffer[0].AbgesagtAm` (Z. 129–133).
- **Antwortfeld** `BenachrichtigungListe` Z. 21–26: `absagen` zwischen `nachrichten` und `neuigkeiten`; `gesamt` = Summe aller drei Listen (Z. 155–156); Konstruktoraufrufe Z. 80–81 und Z. 157–158.
- **Anzeige** `src/Mys.Web/wwwroot/index.html` Z. 114–116: drittes `<template x-if="hinweise.absagen.length > 0">` zwischen Nachrichten- und Neuigkeiten-Template.
- **`sw.js`** unverändert, `FASSUNG = 'v20'` (Z. 9); `index.html` steht nicht in der Positivliste.
- **Doku:** `uistructure.md` § 19.9 (Fassung 0.42), `docs/01-mys-schnittstelle.md` Z. 46 (Fassung 0.34), `datastructure.md` § 29 (Fassung 0.21), `README.md` § 1.8 (Fassung 0.25).
- **Prüffälle** `tests/Mys.Tests/BenachrichtigungTests.cs`: sechs neue Fälle (a)–(f) plus Helfer `TerminAnlegenAsync`, `ZusageAnlegenAsync`, `BeitragAusblendenAsync`, `BeitragZustandSetzenAsync`.

## Prüfung

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank (`mys_test2`): **494 gesamt, 494 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (8m 29s).
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.

## Fehlende Nachweise

Keine.
