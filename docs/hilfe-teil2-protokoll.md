# Protokoll WP-05b Teil 2: Nachbarschaftshilfe und Zusagen — HTTP-Endpunkte (M32, M34)

Kennung: MYS-05B-02 · Rolle: Schnittstellen (HTTP) · 26.12.2026

## Umfang

Umgesetzt sind die HTTP-Endpunkte für Nachbarschaftshilfe (M34) und Zusagen (M32; E-MYS-31,
E-MYS-32) unter der Basis `/api/mys/v1`. **Keine** Oberfläche, **kein** SignalR, **kein**
RWI-Aufruf, **keine** neue Tabelle, **keine** Schemaänderung, keine Initiative und keine
Terminwahl. `src/Mys.Core` und `src/Mys.Data` blieben unverändert; die Endpunkte rufen
ausschließlich `HilfeAblaeufe` und `ZusageAblaeufe` auf (V2).

## Bausteine

- `src/Mys.Web/HilfeEndpunkte.cs` (neu): sechs Endpunkte, jeder mit `SitzungFilter`,
  Schreibvorgänge zusätzlich mit `KontoRegeln.DarfSchreiben`, Antworten `Cache-Control: no-store`,
  Fehler als Problem Details über `ProblemHelfer`.
  - `POST /beitraege/{beitragId}/hilfegesuch` — eröffnen (`201` neu / `200` schon vorhanden).
  - `GET /hilfegesuche` — offene Liste (`stand = gesucht`, neueste zuerst).
  - `PATCH /hilfegesuche/{hilfegesuchId}` — Stand setzen (`hilfe_gefunden`, `erledigt`, `gesucht`).
  - `POST /beitraege/{beitragId}/zusagen` — zusagen (`201` neu / `200` schon zugesagt).
  - `DELETE /beitraege/{beitragId}/zusagen` — Zusage zurücknehmen (`204`, wiederholt idempotent).
  - `GET /beitraege/{beitragId}/zusagen` — Zusageliste (nur Verfasser/Organisation).
- `src/Mys.Web/DependencyInjection.cs`: `HilfeEndpunkte.Map(endpoints);` in `MapMysApi` ergänzt.
- `tests/Mys.Tests/HilfeEndpunktTests.cs` (neu): 5 Tests über den HTTP-Client mit echter
  Prüfdatenbank.
- `docs/01-mys-schnittstelle.md`: § 2 um die bestätigten Vorgänge ergänzt (Zusagen, Zusage
  zurücknehmen, Hilfegesuch eröffnen, Offene Hilfegesuche, Hilfegesuch: Stand setzen,
  Zusageliste); § 7 API-01 und API-04 auf `[ENT]` für Nachbarschaftshilfe und Zusagen nachgezogen.

## Übergänge: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Eröffnen | Eigener, veröffentlichter Beitrag → `201`; zweiter Aufruf → `200` mit demselben Hilfegesuch, eine Zeile. (Test `EroeffnenUndOffeneListe`) | Fremder Beitrag → `403`; unveröffentlichter eigener Beitrag → `403`. |
| Offene Liste | Nur `stand = gesucht` erscheint. (Test `EroeffnenUndOffeneListe`) | Nach `hilfe_gefunden` verschwindet das Hilfegesuch aus der Liste. |
| Stand setzen | Suchende Person setzt `hilfe_gefunden` → `erledigt`; `geschlossen_am` gesetzt. (Test `StandSetzenNurSuchendePersonUndUebergaenge`) | Ein Dritter → `403`; unzulässiger Übergang `gesucht` → `erledigt` → `409`; unbekannt → `404`. |
| Zusage | `201` neu, `200` doppelt (eine Zeile); `DELETE` → `204`, wiederholt `204`; erneutes Zusagen reaktiviert dieselbe Zeile. (Test `ZusageUndZusageliste`) | Es entsteht keine zweite Zeile. |
| Zusageliste | Verfasser → `200` mit Liste. (Test `ZusageUndZusageliste`) | Ein Dritter → `403`. |
| Sitzung und Ortszugehörigkeit | Ohne Sitzung → `401`. (Test `OhneSitzungUndOhneBestaetigteOrtszugehoerigkeit`) | Ohne bestätigte Ortszugehörigkeit → `403` bei Schreibvorgängen. |
| Kein RWI-Aufruf | `HilfeEndpunkte` hält kein `IRwiZugriff`-Feld. (Test `KeinRwiZugriffInHilfeEndpunkten`) | — |

## Ausgeführte Prüfläufe

- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **164 gesamt, 164 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (1m 05s).
  Davon 5 neue Tests in `tests/Mys.Tests/HilfeEndpunktTests.cs`; die bisherigen 159 Tests bleiben grün.

## Offene Punkte

- Oberfläche, Vorlage und SignalR folgen in späteren Paketen.
- Initiative, Gruppenraum, Terminwahl und Kalender folgen mit WP-05c.
