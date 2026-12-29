# Rückmeldung von Zoo Code

Kennung: MYS-09-08
Status: FERTIG

## Auftrag

WP-09l: Stufe-1-Durchlauf über die HTTP-Schnittstelle der laufenden Testinstanz — Hilfe mit Zusage,
Gruppe mit Terminwahl und öffentlicher Vorschau, privates Einzelgespräch, Melden/Blockieren,
RWI-Grenze. Prüf- und Nachweisarbeit, kein Programmcode. Einzelheiten in `AUFTRAG.md`
(Kennung MYS-09-08).

## Ergebnis

### Geänderte Dateien

- `docs/wp-09l-durchlauf.md` (neu): Durchlaufprotokoll mit Aufrufen, Statuscodes, Wirkungsproben, Befunden und nicht geprüften Schritten.
- `docs/08-abnahmeprotokoll.md`: nur Verweiszeilen auf das neue Protokoll bei M23, M25, M32, M33, M34, M36 und in der Abnahmeempfehlung; keine Statusänderung.
- `BERICHT.md`.
- Prüfskript außerhalb des Projekts: `/home/bernd/mys-demo/durchlauf0908.py` (Python 3, nur Standardbibliothek; Passwörter nur dort).

### Prüfungen

- `dotnet build Mys.slnx`: **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (`mys-mys-db-1`, Port 5435, `mys_test`): **404 gesamt, 404 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**.
- `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l`: **46** (unverändert, keine neue Tabelle).
- `FASSUNG` in `src/Mys.Web/wwwroot/sw.js`: **`'v4'` unverändert**; **keine Positivlisten-Datei geändert**.
- Durchlauf über die laufende Instanz (`127.0.0.1:5088`): vier Wege gefahren; Ergebnisse im Protokoll. Hilfe/Zusage: doppelte Betätigung erzeugt keine zweite Zusage (200, dieselbe `zusageId`). Gruppe/Termin: Beitritt, Terminwahl, Stimme, Austritt; öffentliche Vorschau ohne Mitgliederliste, Stimmen und Austritt; Terminwahl ohne Sitzung 401. Privates Einzelgespräch: Ablehnung erzeugt kein Gespräch, Sendeversuch 404; Annahme mit Konto C belegt, je eine Nachricht; öffentlicher Beitrag ohne private Freigabe. Melden/Blockieren: Meldung 201, Sperre 201, Kontaktanfrage danach 403, Meldeeingang für A 403. RWI-Feed: nur veröffentlichte Aushänge, keine Gruppe/Teilnehmer/Abstimmung/Meldung/private Nachricht.

### Abweichungen

- **B1:** `POST /api/mys/v1/initiativen/{id}/terminwahl/vorschlaege` mit `beginn_am`/`ende_am` als ISO-Zeitpunkt mit Offset (`+01:00`) liefert **500** (`InvalidCastException`, Npgsql akzeptiert nur UTC). Mit `Z` (Weg der Oberfläche, `toISOString()`) liefert derselbe Aufruf **200**. Fundstelle: `docs/01-mys-schnittstelle.md` § 2 „Terminwahl: Vorschläge“; `src/Mys.Data/TerminwahlRepository.cs:81`.
- **B2:** Nach Ablehnung einer Kontaktanfrage liefert eine zweite Anfrage an dasselbe Konto – auch zu einem anderen Beitrag – **403 blockiert**. Durch `datastructure.md` § 715/912 gedeckt, weicht aber von der Auftragserwartung „Zweite Anfrage zu einem anderen Beitrag → B stimmt zu“ ab; Annahme-Weg mit Konto C belegt.
- **B3:** Die Antwort auf `POST .../hilfegesuch` trägt `eroeffnetAm` und `standGeaendertAm` als `0001-01-01T00:00:00+00:00` (Default), obwohl das Hilfegesuch angelegt wurde. Fundstelle: `docs/01-mys-schnittstelle.md` § 2 „Hilfegesuch eröffnen“.

### Blockierende Frage

- Keine.
