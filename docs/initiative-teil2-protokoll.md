# Protokoll WP-05c Teil 2: Initiative und Mitgliedschaft — HTTP-Endpunkte (M33, M37)

Kennung: MYS-05C-02 · Rolle: Schnittstelle · 26.12.2026

## Umfang

Umgesetzt sind die fünf HTTP-Endpunkte für Gründen, Beitreten, Austreten, Abschließen und
Weiterführen auf Basis `/api/mys/v1` nach `docs/01-mys-schnittstelle.md` § 2. Die Endpunkte sind
dünn: Rechte aus der Sitzung prüfen, die Abläufe aus Teil 1 unverändert aufrufen, Ergebnis auf HTTP
abbilden. **Keine** Oberfläche, **kein** SignalR, **kein** RWI-Aufruf, **keine** Terminwahl und kein
Kalender, **kein** „Ergebnis veröffentlichen“, **kein** Leitungswechsel, **keine** Nachrichtenfunktion
im Gruppenraum. `src/Mys.Core`, `src/Mys.Data`, `db/mys-schema.sql`, `README.md`,
`datastructure.md`, `uistructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` und
`docs/01-mys-schnittstelle.md` blieben unverändert.

## Bausteine

- `src/Mys.Web/InitiativeEndpunkte.cs` (neu): `MapGroup("/api/mys/v1")` mit
  `Cache-Control: no-store`, `SitzungFilter`, `SitzungKontextAus(http)`, `ProblemHelfer.Fehler`.
  Fünf Endpunkte:
  - `POST /api/mys/v1/initiativen` — Gründen; `ursprung_beitrag_id` Pflicht, optional `titel`, `ziel`;
    `201` neu / `200` schon vorhanden mit `initiativeId`; `400`, `401`, `403`, `404`, `409`.
  - `POST /api/mys/v1/initiativen/{initiativeId:guid}/mitglieder` — Beitreten; bestätigte
    Ortszugehörigkeit; `201` neu / `200` schon Mitglied; `401`, `403`, `404`, `409`.
  - `DELETE /api/mys/v1/initiativen/{initiativeId:guid}/mitglieder/{kontoId:guid}` — Austreten;
    nur eigenes Konto, sonst `403`; `204` auch wiederholt; `401`, `403`, `404`.
  - `POST /api/mys/v1/initiativen/{initiativeId:guid}/abschliessen` — Abschließen; nur Leitung;
    optional `ergebnisBeitragId`; `200` mit `zustand = abgeschlossen`; `401`, `403`, `404`, `409`.
  - `POST /api/mys/v1/initiativen/{initiativeId:guid}/weiterfuehren` — Weiterführen; nur Leitung aus
    `abgeschlossen`; `200` mit `zustand = aktiv`, `abgeschlossenAm = null`; aus `aktiv` → `409`;
    `401`, `403`, `404`, `409`.
  Jede Antwort ist JSON; die Mitgliederliste bleibt intern.
- `src/Mys.Web/DependencyInjection.cs`: in `MapMysApi` nach `HilfeEndpunkte.Map(endpoints);` die
  Zeile `InitiativeEndpunkte.Map(endpoints);` ergänzt (sonst unverändert).
- `tests/Mys.Tests/InitiativeEndpunktTests.cs` (neu): 5 Tests mit echter Prüfdatenbank und
  `WebApplicationFactory<Program>`.

## Beispiel und Gegenbeispiel je Fall

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Gründen | Eigener, veröffentlichter Beitrag → `201` mit `initiativeId`, genau eine Initiative und ein Gruppenraum. (Test `GruendenNurEigenerVeroeffentlichterBeitragUndIdempotent`) | Fremder Beitrag → `403`; unveröffentlichter eigener Beitrag → `403`; unbekannter Beitrag → `404`. |
| Gründen idempotent | Zweiter Aufruf → `200` mit derselben `initiativeId`, weiterhin eine Zeile. | Es entsteht keine zweite Initiative. |
| Beitreten | Erste Mitgliedschaft → `201`; zweite → `200`, keine zweite aktive Zeile. (Test `BeitretenUndAustreten`) | Ohne bestätigte Ortszugehörigkeit → `403`; unbekannte Initiative → `404`; abgeschlossene oder geschlossene Initiative → `403`/`409`. |
| Austreten | Eigene Mitgliedschaft → `204`, `gueltig_bis`/`ausgetreten_am` gesetzt, Gruppenteilnahme endet; wiederholt → `204`. | Fremdes Konto → `403`. |
| Abschließen | Leitung → `200`, `zustand = abgeschlossen`, bleibt in `ListeAktiverAsync`. (Test `AbschliessenUndWeiterfuehren`) | Nicht-Leitung → `403`; fremder oder unveröffentlichter Ergebnisbeitrag → `403`; unbekannte Initiative → `404`. |
| Weiterführen | Leitung aus `abgeschlossen` → `200`, wieder `aktiv`, `abgeschlossen_am` geleert. | Nicht-Leitung → `403`; aus `aktiv` → `409`. |
| Sitzung | Ohne Sitzung → `401` an allen fünf Endpunkten. (Test `OhneSitzung`) | — |
| Kein RWI-Aufruf | `InitiativeEndpunkte` hält kein `IRwiZugriff`-Feld. (Test `KeinRwiZugriffInInitiativeEndpunkten`) | — |

## Ausgeführte Prüfläufe

- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **187 gesamt, 187 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (1m 22s).
  Davon 5 neue Tests in `tests/Mys.Tests/InitiativeEndpunktTests.cs`; die bisherigen 182 Tests
  bleiben grün.

## Offene Punkte

- Oberfläche, SignalR und „Ergebnis veröffentlichen“ folgen in späteren Paketen.
- Terminwahl und Kalender (M35/M36) folgen später.
- Leitungswechsel mit Zustimmung (INITIATIVE-02) bleibt offen; Löschfristen (INITIATIVE-01)
  bleiben `[OFF]`.
