# Protokoll WP-05 Teil 6: Aushang anlegen (M06) — Ablauf und HTTP-Endpunkt

Kennung: MYS-05-06 · Rolle: Schnittstelle · 26.12.2026

## Umfang

Umgesetzt ist der fehlende Anlegevorgang für einen Aushang (M06, E29; `docs/01-mys-schnittstelle.md`
§ 2, Zeile „Anlegen (Aushang)“). Keine Oberfläche, kein SignalR-Hinweis, keine Bearbeitung, keine
Löschung/Widerruf, kein Antwort-Endpunkt, kein Thema, keine Schemaänderung, kein neuer Endpunkt und
kein neues Feld. Der Ablauf ruft die vorhandenen Bausteine in der Reihenfolge E29 auf:
`BeitragRepository.SichernAsync` → `BeitragAblaeufe.IndexierenAsync` →
`BeitragAblaeufe.VeroeffentlichenAsync`.

## Bausteine

- `Mys.Data/BeitragAblaeufe.cs` (erweitert, sonst unverändert):
  - `BeitragAnlegenFehler` (`Keiner`, `Eingabe`, `Konflikt`, `Ausfall`) und
    `BeitragAnlegenErgebnis(BeitragId, Neu, Veroeffentlicht, Fehler)`.
  - `AnlegenAsync(verfasserKontoId, ortId, art, text, idempotenzSchluessel, cancellationToken)`:
    prüft Text (`BeitragRegeln.IstTextGueltig`, 10–2.000) und Art (nicht leer) sowie den Schlüssel
    (Pflicht); baut einen `BeitragEintrag` (`zustand = unveroeffentlicht`,
    `veroeffentlichungs_status = nicht_indexiert`, `verfasser_konto_id`, `ort_id`, `art`, `text`,
    `erstellt_am`, `idempotenz_schluessel`) und ruft `SichernAsync` (Idempotenz/Konflikt liegen
    dort). Danach `IndexierenAsync` und bei Erfolg `VeroeffentlichenAsync`. Ein Wurf der
    Zugriffsnaht oder ein Fehlschlag wird als `Ausfall` gemeldet; der Beitrag bleibt lokal gesichert.
    „Neu“ wird über das beim Sichern gesetzte `erstellt_am` erkannt (vorhandene Zeile behält ihr
    altes `erstellt_am`).
- `Mys.Web/BeitragEndpunkte.cs` (neu): `MapGroup("/api/mys/v1")`, `Cache-Control: no-store`,
  `SitzungFilter`, `SitzungKontextAus(http)`, `ProblemHelfer.Fehler`. Ein Endpunkt:
  - `POST /api/mys/v1/beitraege` — Aushang anlegen. Recht: `KontoRegeln.DarfSchreiben`, sonst `403`.
    Eingabe (JSON): `text`, `art`, `idempotenz_schluessel` (alle Pflicht). Der Ort ist die
    bestätigte Ortszugehörigkeit des Kontos (`konto.ort_id`), kein Ortsfeld in der Eingabe.
    Erfolg: `201` neu / `200` schon vorhanden; Body `{ beitrag_id, zustand, veroeffentlicht_am }`.
    Fehler: `400` (Eingabe), `401` (keine Sitzung), `403` (nicht bestätigt), `409` (gleicher
    Schlüssel, anderer Inhalt), `503` (RWI-Ausfall, Body trägt die `beitrag_id`, `zustand =
    unveroeffentlicht`). Kein SignalR-Aufruf.
- `Mys.Web/DependencyInjection.cs`: in `MapMysApi` nach `InitiativeEndpunkte.Map(endpoints);` die
  Zeile `BeitragEndpunkte.Map(endpoints);` ergänzt (sonst unverändert).
- `tests/Mys.Tests/BeitragEndpunktTests.cs` (neu): echte Prüfdatenbank und
  `WebApplicationFactory<Program>`; die RWI-Naht über ein Test-Doppel (`IRwiZugriff`) im Testwirt.

## Fälle: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Anlegen | Bestätigtes Konto, Text ≥ 10, Art gesetzt, Schlüssel gesetzt → `201` mit `beitrag_id`; genau eine Beitragszeile, `zustand = veroeffentlicht`; genau eine Indexkarte über die Naht. (Test `Anlegen_erfolgreich_201_und_veroeffentlicht`) | — |
| Eingabe | Text 9 oder 2.001 Zeichen, Art leer, Schlüssel fehlt → `400`; keine Beitragszeile, keine Indexkarte. (Test `Anlegen_ungueltige_eingabe_400`) | — |
| Recht | Ohne Sitzung → `401`; ohne bestätigte Ortszugehörigkeit → `403`; keine Beitragszeile. (Test `Anlegen_ohne_bestaetigung_403_und_ohne_sitzung_401`) | — |
| Wiederholung | Gleicher Schlüssel + gleicher Inhalt → `200` mit derselben `beitrag_id`, keine zweite Zeile, keine zweite Indexkarte. (Test `Anlegen_wiederholt_gleicher_schluessel_gleicher_inhalt_200`) | — |
| Konflikt | Gleicher Schlüssel + anderer Inhalt → `409`; weiterhin eine Zeile. (Test `Anlegen_gleicher_schluessel_anderer_inhalt_409`) | — |
| RWI-Ausfall (Wurf) | Doppel wirft → `503` mit `beitrag_id`; Beitrag bleibt `unveroeffentlicht`/`nicht_indexiert`. (Test `Anlegen_rwi_ausfall_doppel_wirft_503_und_lokal_gesichert`) | — |
| RWI-Ausfall (Ergebnis) | Doppel antwortet `Ausfall` → `503` mit `beitrag_id`; Beitrag bleibt `unveroeffentlicht`/`nicht_indexiert`. (Test `Anlegen_rwi_ausfall_ergebnis_503_und_lokal_gesichert`) | — |
| Kein SignalR | `BeitragEndpunkte` hat kein Feld vom Typ `Hub`/`SignalR`. (Test `KeinSignalRInBeitragEndpunkten`) | — |

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet test --project tests/Mys.Tests/Mys.Tests.csproj
  --filter-class "*BeitragEndpunktTests"` vor der Umsetzung: **8 gesamt, 8 fehlgeschlagen**
  (`POST /api/mys/v1/beitraege` → `404`).
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **195 gesamt, 195 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (1m 31s).
  Davon 8 neue Tests in `tests/Mys.Tests/BeitragEndpunktTests.cs`; die bisherigen 187 Tests
  bleiben grün.

## Offene Punkte

- SignalR-Hinweis nach erfolgreicher Veröffentlichung (E29) folgt mit WP-06a.
- Bearbeiten, Löschen/Widerruf, Antworten und Thema folgen in späteren Paketen.
