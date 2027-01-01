# Rückmeldung von Zoo Code

Kennung: MYS-12-24
Status: FERTIG

## Auftrag

WP-12-24 · Jemand möchte dich kontaktieren — „Neue Kontaktanfragen“

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-168.

## Ausgangslage (belegt)

- `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 76 ff.) berechnete fünf Gruppen in fester Reihenfolge: `nachrichten` (Z. 103 ff.), `antworten` (Z. 118 ff.), `erinnerungen`, `absagen`, `neuigkeiten`; Schwelle `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am` (Z. 101).
- `KontaktanfrageRepository.EigeneOffeneAsync(kontoId)` (`src/Mys.Data/KontaktanfrageRepository.cs` Z. 77 ff.) liefert offene Anfragen in beide Richtungen (`zustand = 'offen'`, `von_konto_id`/`an_konto_id`, `erstellt_am`).
- `kontaktanfrage` (`db/mys-schema.sql` Z. 333 ff.) trägt `zustand` (Z. 338), `an_konto_id`, `erstellt_am`; die Hinweiszeile der Startseite meldete offene Anfragen nicht.

## Umsetzung

- **Abfrage** (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 121–132): sechste, berechnete Gruppe `anfragen` nach `nachrichten` und vor `antworten`; `new KontaktanfrageRepository(_db).EigeneOffeneAsync(kontoId)` (Z. 122), Filter `AnKontoId == kontoId && ErstelltAm > schwelle`, Sortierung absteigend nach `ErstelltAm`; höchstens eine Zeile `art = "anfrage"`, `titel = "Neue Kontaktanfragen"`, `anzahl`, `zeit` = jüngste Anfrage. Keine neue Repository-Methode, keine Registrierung geändert.
- **Antwortform** (`src/Mys.Data/BenachrichtigungAblaeufe.cs` Z. 27): Feld `anfragen` zwischen `nachrichten` und `antworten`; leerer Rückweg sechs Listen (Z. 96–100); `gesamt` über sechs Listen (Z. 259–264).
- **Anzeige** (`src/Mys.Web/wwwroot/index.html` Z. 114–116): `<template x-if="hinweise.anfragen.length > 0">` zwischen Nachrichten- und Antworten-Template, Text `titel + ' (' + anzahl + ')'`. `app.js` unberührt; `index.html` steht nicht in der Positivliste `sw.js`, `FASSUNG` bleibt `v20`.
- **Doku:** `uistructure.md` Fassung 0.45 (Z. 3), § 19.9 Z. 1058, UI-02 Z. 478 (Eintrag MYS-12-24 mit Prüfsummen); `docs/01-mys-schnittstelle.md` Fassung 0.37 (Z. 3), Z. 46 (Feld `anfragen`, `art = "anfrage"`, `gesamt` über sechs Listen); `datastructure.md` Fassung 0.24 (Z. 3), § 31 Z. 628 (berechnet, kein Schreibweg, Grundlage `kontaktanfrage` mit `zustand = 'offen'` und `an_konto_id`, Lesestand als Schwelle); `README.md` Fassung 0.28 (Z. 3), § 1.8 Z. 237 (Paket 12-24, „eine offene Kontaktanfrage wird gemeldet“).
- **Prüffälle** (`tests/Mys.Tests/BenachrichtigungTests.cs`): Helfer `KontaktanfrageAnlegenAsync` Z. 328; (a) `EingehendeOffeneKontaktanfrageErgibtAnfrageZeile` Z. 1126; (b) `EigeneAusgehendeKontaktanfrageErgibtKeineAnfrageZeile` Z. 1156; (c) `KontaktanfrageVorDerSchwelleErgibtKeineAnfrageZeile` Z. 1180; (d) `KontaktanfrageInAnderemZustandErgibtKeineAnfrageZeile` Z. 1205; (e) `ZweiOffeneKontaktanfragenErgebenEineZeileMitAnzahlZweiUndJuengsterZeit` Z. 1231; (f) `ReihenfolgeNachrichtenAbsagenNeuigkeiten` Z. 649 erweitert (Anfrage Z. 670, Reihenfolge `nachrichten < anfragen < antworten < erinnerungen < absagen < neuigkeiten`, `gesamt = 7`).

## Prüfung

- `dotnet build Mys.slnx -c Release`: **0 Warnungen, 0 Fehler**.
- Voller Prüflauf mit frischer eigener Prüfdatenbank `mys_test` (Port 5435, vorher neu angelegt): **512 gesamt, 512 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (9 m 12 s); die fünf neuen Fälle und der erweiterte Reihenfolgefall sind grün.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.
- Selbst gerechnete `sha256sum`-Werte: `index.html` `1577006378d411143edd2ea1f4a8d38ee43c11a026cab678dbcac98792024991`; `sw.js` Fassung `v20` `6235169d834b5e39bbbbf4a874f436cbfef3e1014078624b07d26f947a1c55e9`.

## Blockierende Frage

- keine
