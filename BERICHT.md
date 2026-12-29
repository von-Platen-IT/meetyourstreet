# Rückmeldung von Zoo Code

Kennung: MYS-09-09
Status: FERTIG

## Auftrag

WP-09m: Befunde B1 (Zeitpunkte mit Zeitzonen-Offset erzeugen 500) und B3 (Hilfegesuch-Antwort mit
Default-Zeitpunkten) aus dem Durchlauf MYS-09-08 beheben. B2 bleibt bewusst unverändert. Einzelheiten
in `AUFTRAG.md` (Kennung MYS-09-09).

## Ergebnis

### Geänderte Dateien

- `src/Mys.Data/Zeitpunkt.cs` (neu): `Zeitpunkt.NachUtc(DateTimeOffset)` und `Zeitpunkt.NachUtc(DateTimeOffset?)`.
- `src/Mys.Data/TerminRepository.cs`: `AnlegenAsync`, `AnlegenMitTransaktionAsync` (`BeginnAm`, `EndeAm`,
  `AbgesagtAm`), `BearbeitenAsync` (`beginnAm`, `endeAm`), `ZustandSetzenAsync` (`abgesagtAm`) über
  `Zeitpunkt.NachUtc`; Lesezugriffe unverändert.
- `src/Mys.Data/TerminwahlRepository.cs`: `VorschlagAnlegenAsync` (`BeginnAm`, `EndeAm`) über
  `Zeitpunkt.NachUtc`; übrige Schreibstellen unverändert.
- `src/Mys.Web/HilfeEndpunkte.cs`: `EroeffnenAsync` liest den angelegten Datensatz per
  `HilfegesuchRepository.LesenAsync(ergebnis.HilfegesuchId!.Value)` und gibt ihn über `Mappe(...)` zurück;
  `201` neu / `200` vorhanden bleibt über `ergebnis.Neu`.
- `tests/Mys.Tests/TerminwahlEndpunktTests.cs`, `tests/Mys.Tests/TerminEndpunktTests.cs`,
  `tests/Mys.Tests/HilfeEndpunktTests.cs`: je ein neuer Prüffall.
- `BERICHT.md`.

### Fundstellen alt/neu

- **B1 Terminwahl:** `TerminwahlRepository.VorschlagAnlegenAsync` übergab `eintrag` mit Offset direkt an
  Npgsql (`timestamp with time zone`). Neu: `eintrag.BeginnAm`/`eintrag.EndeAm` vor dem INSERT über
  `Zeitpunkt.NachUtc`.
- **B1 Ortskalender:** `TerminRepository.AnlegenAsync`/`AnlegenMitTransaktionAsync` übergaben `eintrag`
  unverändert; `BearbeitenAsync` und `ZustandSetzenAsync` übergaben `beginnAm`/`endeAm`/`abgesagt` unverändert.
  Neu: jeweils `Zeitpunkt.NachUtc` an der Schreibstelle.
- **B3 Hilfegesuch:** `HilfeEndpunkte.EroeffnenAsync` baute `HilfegesuchAntwort` mit zwei `default` für
  `EroeffnetAm`/`StandGeaendertAm`. Neu: Datensatz per `LesenAsync` laden und über `Mappe` abbilden.

### Prüfungen

- `dotnet build Mys.slnx`: **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank `mys_test` (Container `mys-mys-db-1`,
  Port 5435): **407 gesamt, 407 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (6m 17s). Stand vorher
  404 gesamt; +3 neue Fälle, keine gefallen.
- Neue Tabellen: keine. `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **46**
  (unverändert).
- `FASSUNG` in `src/Mys.Web/wwwroot/sw.js` unverändert `'v4'`; keine Positivlisten-Datei geändert.

### Prüffälle (Beispiel / Gegenbeispiel)

- **Terminwahl mit Offset** (`VorschlaegeMitOffsetWerdenUtc`): zwei Vorschläge in `+01:00` → **200**,
  `GET /api/mys/v1/terminwahl/{id}` nennt `09:00+01:00` als `08:00Z` (Ende `10:00Z`) — bestanden.
  Gegenbeispiel: Vorschlag mit `Z` → **200**, Zeitpunkt unverändert — bestanden.
- **Termin mit Offset** (`TerminMitOffsetWirdUtc`): `POST /api/mys/v1/termine` mit `+01:00` → **201**,
  `LesenAsync` zeigt `08:00Z`/`10:00Z` — bestanden. Gegenbeispiel: `PATCH /api/mys/v1/termine/{id}` mit
  Offset → **200**, gleicher Zeitpunkt in UTC — bestanden.
- **Hilfegesuch** (`EroeffnenLiefertEchteZeitpunkte`): `POST .../hilfegesuch` → **201**, `eroeffnetAm` und
  `standGeaendertAm` sind nicht `0001-01-01` und stimmen mit der Zeile in `hilfegesuch` überein; zweiter
  Aufruf → **200** mit demselben `hilfegesuchId` und denselben Zeitpunkten — bestanden. Gegenbeispiel:
  fremder Beitrag → **403** `kein_recht` — bestanden.

### Abweichungen

- Keine. Bestehende Prüffälle mussten nicht angepasst werden.

### Blockierende Frage

- Keine.
