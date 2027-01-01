# Rückmeldung von Zoo Code

Kennung: MYS-12-23
Status: FERTIG

## Auftrag

WP-12-23 · Eine Antwort auf deinen Beitrag — „Neue Antworten auf deine Beiträge“

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-167.

## Ausgangslage (belegt)

- `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` berechnete vier Gruppen in fester Reihenfolge (`nachrichten`, `erinnerungen`, `absagen`, `neuigkeiten`); Schwelle `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am` (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 68–204 vor der Änderung).
- Antworten stehen in `beitrag` mit `elternbeitrag_id` (`db/mys-schema.sql` Z. 269, Index `ix_beitrag_antworten` Z. 308); `PinnwandAblaeufe`/`BeitragVerlaufAblaeufe` lesen sie bereits so.
- Eine Antwort auf einen eigenen Beitrag wurde nicht gezielt gemeldet; sie erschien höchstens als Neuigkeit.

## Umsetzung

- **Abfrage** (`src/Mys.Data/BenachrichtigungAblaeufe.cs`): Hilfsklasse `AntwortTreffer` Z. 70–74; fünfte, berechnete Gruppe `antworten` Z. 118–152 (nach `nachrichten`, vor `erinnerungen`), `art = "antwort"`, `titel = "Neue Antworten auf deine Beiträge"`, `anzahl` = Trefferzahl, `zeit` = jüngste Antwort (`treffer[0].VeroeffentlichtAm`), Ausblende-`NOT EXISTS` auf `a.beitrag_id`, Elternteil `veroeffentlicht`, keine Filter auf `sperre`/Reichweite/`kreis`, keine Antworten auf Antworten.
- **Antwortform** (`src/Mys.Data/BenachrichtigungAblaeufe.cs`): `BenachrichtigungListe` mit Feld `antworten` zwischen `nachrichten` und `erinnerungen` Z. 22–29; leerer Rückweg fünf Listen Z. 88–92; `gesamt` = Summe aller fünf `anzahl` Z. 243–247.
- **Anzeige** (`src/Mys.Web/wwwroot/index.html`): fünftes `<template x-if="hinweise.antworten.length > 0">` zwischen Nachrichten und Erinnerungen Z. 114–116; `app.js` unberührt; `sw.js` bleibt `FASSUNG = 'v20'` (index.html nicht gelistet).
- **Doku:** `uistructure.md` Fassung 0.44 (Z. 3), § 19.9 Z. 1056, UI-02 Z. 478 (Eintrag MYS-12-23 mit `index.html` `b9abb1bb87b69ab5ea02e9b6118a37cf7b6d6331b7cfd1ad9c8c6c02af2864a6`, `sw.js` Fassung `v20` `6235169d834b5e39bbbbf4a874f436cbfef3e1014078624b07d26f947a1c55e9`); `docs/01-mys-schnittstelle.md` Fassung 0.36 (Z. 3), Z. 46 (Feld `antworten`, `art = "antwort"`, `gesamt` über fünf Listen); `datastructure.md` Fassung 0.23 (Z. 3), Satz Z. 626; `README.md` Fassung 0.27 (Z. 3), Paketliste Z. 237.
- **Prüffälle** (`tests/Mys.Tests/BenachrichtigungTests.cs`): `BeitragAnlegenAsync` um `Guid? elternbeitragId = null` erweitert Z. 142; `ReihenfolgeNachrichtenAbsagenNeuigkeiten` erweitert Z. 629; neu `AntwortAufEigenenBeitragErgibtAntwortZeile` Z. 682, `EigeneAntwortAufEigenenBeitragErgibtKeineAntwortZeile` Z. 714, `AntwortVorDerSchwelleErgibtKeineAntwortZeile` Z. 739, `AntwortAufFremdenBeitragErgibtKeineAntwortZeile` Z. 766, `AusgeblendeteOderNichtVeroeffentlichteAntwortErgibtKeineAntwortZeile` Z. 792, `ZweiAntwortenErgebenEineZeileMitAnzahlZweiUndJuengsterZeit` Z. 825.

## Prüfung

- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Prüflauf mit frischer eigener Prüfdatenbank `mys_test_1223` (Container `mys-mys-db-1`, Port 5435): **507 gesamt, 507 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (9m 07s). Die neuen Fälle sind grün.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.

## Hinweise (keine blockierende Frage)

- **Doppelzählung:** Die Antwort erscheint zusätzlich in der unveränderten Gruppe `neuigkeiten` (sie ist ein veröffentlichter Beitrag im Ort; Ausgangslage 3). `gesamt` ist daher in Fall (a) 2, in (f) 4, in (g) 6; die Prüffälle sind entsprechend gesetzt. Die vier vorhandenen Gruppen wurden auftragsgemäß nicht umgebaut.
- **Doku-Ort:** Der Satz zur Antwortgruppe steht in `datastructure.md` § 31 bei den übrigen Hinweis-Sätzen (Absage Z. 622, Erinnerung Z. 624), nicht in § 29 (Tabelle `termin`); inhaltlich gleichwertig.
