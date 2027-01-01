# Rückmeldung von Zoo Code

Kennung: MYS-12-22
Status: FERTIG

## Auftrag

WP-12-22 · Eine Erinnerung vor dem Termin — wer zugesagt hat, sieht „Termin steht bevor“

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-166.

## Ausgangslage (belegt)

- `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 60–134 vorher) berechnete `nachrichten`, `absagen` und `neuigkeiten`; Schwelle `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am` (Z. 84). `jetzt` wurde übergeben (Z. 62), aber nicht ausgewertet.
- `BenachrichtigungListe` (Z. 21–27 vorher) trug `gesehen_am`, `nachrichten`, `absagen`, `neuigkeiten`, `gesamt`.
- `index.html` Z. 111–119 (vorher) hatte drei Templates (Nachrichten, Absagen, Neuigkeiten).
- `sw.js` Z. 9 `FASSUNG = 'v20'`; `index.html` steht nicht in der Positivliste.

## Umsetzung

- **Abfrage:** `src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 110–144: vierte, berechnete Gruppe `erinnerungen` zwischen `nachrichten` und `absagen`; `termin JOIN beitrag JOIN zusage`, `z.zustand = 'zugesagt'`, `t.zustand IN ('geplant','bestaetigt')`, `t.beginn_am > @Jetzt`, `t.beginn_am <= @Jetzt + interval '24 hours'`, `t.beginn_am - interval '24 hours' > @Schwelle`, `b.zustand = 'veroeffentlicht'`, Ausblende-`NOT EXISTS` wie in `PinnwandAsync`; `ORDER BY t.beginn_am ASC`. Verdichtung zu höchstens einer Zeile `art = "erinnerung"`, `titel = "Termin steht bevor"`, `anzahl = treffer.Count`, `zeit = treffer[0].BeginnAm` (Z. 141–142). Hilfsklasse `ErinnerungTreffer` Z. 62–66.
- **Antwortform:** `BenachrichtigungListe` Z. 25 trägt `erinnerungen` zwischen `nachrichten` und `absagen`; leerer Rückweg Z. 84–88 vier Listen; `gesamt` Z. 200–201 Summe aller vier Listen; Rückgabe Z. 202–203.
- **Anzeige:** `src/Mys.Web/wwwroot/index.html` Z. 114–116: `<template x-if="hinweise.erinnerungen.length > 0">` zwischen Nachrichten- und Absagen-Template; `app.js` unberührt. `sw.js` Z. 9 weiter `v20` (keine gelistete Datei geändert).
- **Doku:** `uistructure.md` § 19.9 (Z. 1054) und UI-02 (Z. 478, Eintrag MYS-12-21/12-22 mit `index.html` `83356bc0…` und `sw.js` `v20` `6235169d…`), Fassung 0.43; `docs/01-mys-schnittstelle.md` Z. 46 (Feld `erinnerungen`, `art = "erinnerung"`, `gesamt` über vier Listen), Fassung 0.35; `datastructure.md` Z. 624 (Erinnerung berechnet, kein Schreibweg), Fassung 0.22; `README.md` § 1.8 Z. 237 (Paket `12-22`), Fassung 0.26.
- **Prüffälle:** `tests/Mys.Tests/BenachrichtigungTests.cs` um sieben Fälle ergänzt (a–g) und `ReihenfolgeNachrichtenAbsagenNeuigkeiten` um Erinnerung erweitert (h); Hilfsmethoden `TerminMitBeginnAnlegenAsync` und `GesehenAmSetzenAsync`; Aufräum-Blöcke unverändert. Bestehende `TerminAnlegenAsync`-Aufrufe geprüft: keiner löst die neue Regel aus (Beginn in Vergangenheit bzw. `zustand = 'abgesagt'`).

## Prüfung

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit frischer eigener Prüfdatenbank `mys_test_h0632` (Port 5435): **501 gesamt, 501 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (8m 39s).
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.

## Fehlende Nachweise

- Keine.
