# Protokoll WP-05 Teil 7: Beitrag beantworten (M08) — Ablauf und HTTP-Endpunkt

Kennung: MYS-05-07 · Rolle: Schnittstelle · 26.12.2026

## Umfang

Umgesetzt ist der Vorgang „Antworten“ (M08, E-MYS-37; `docs/01-mys-schnittstelle.md` § 2, Zeile
„Antworten“). Keine Oberfläche, kein SignalR-Hinweis, kein Bearbeiten, kein Löschen/Widerruf-Endpunkt,
kein Thema, keine Schemaänderung, kein neuer Endpunkt und kein neues Feld. Der Ablauf ruft die
vorhandenen Bausteine in der Reihenfolge E29 auf: `BeitragRepository.SichernAsync` →
`BeitragAblaeufe.IndexierenAsync` → `BeitragAblaeufe.VeroeffentlichenAsync`.

## Bausteine

- `Mys.Data/BeitragAblaeufe.cs` (erweitert, sonst unverändert):
  - `BeitragAnlegenFehler` um `NichtGefunden` erweitert.
  - `AntwortenAsync(elternbeitragId, verfasserKontoId, text, idempotenzSchluessel, cancellationToken)`:
    lädt den Elternteil (`BeitragRepository.LesenAsync`); unbekannt oder nicht `veroeffentlicht` →
    `NichtGefunden`. Prüft Text (`BeitragRegeln.IstTextGueltig`, 10–2.000) und Schlüssel (Pflicht).
    Baut einen `BeitragEintrag` (`zustand = unveroeffentlicht`,
    `veroeffentlichungs_status = nicht_indexiert`, `verfasser_konto_id` = antwortendes Konto,
    `ort_id` = Ort des Elternteils, `art` = Art des Elternteils, `text`, `elternbeitrag_id`,
    `erstellt_am`, `idempotenz_schluessel`) und ruft `SichernAsync` (Idempotenz/Konflikt liegen
    dort). Danach `IndexierenAsync` und bei Erfolg `VeroeffentlichenAsync`. Ein Wurf der
    Zugriffsnaht oder ein Fehlschlag wird als `Ausfall` gemeldet; die Antwort bleibt lokal gesichert.
    „Neu“ wird über das beim Sichern gesetzte `erstellt_am` erkannt.
- `Mys.Web/BeitragEndpunkte.cs` (erweitert, die Route `POST /beitraege` bleibt unverändert):
  - `BeitragAntwortAnfrage(text, idempotenz_schluessel)` und
    `BeitragAntwortAntwort(beitrag_id, elternbeitrag_id, zustand, veroeffentlicht_am)`.
  - `POST /api/mys/v1/beitraege/{beitragId:guid}/antworten` — Aushang beantworten. Aufrufer:
    Nachbar. Recht: `KontoRegeln.DarfSchreiben`, sonst `403`. Eingabe (JSON): `text` (Pflicht),
    `idempotenz_schluessel` (Pflicht) — kein Art-Feld, kein Ortsfeld. Erfolg: `201` neu / `200`
    schon vorhanden; Body `{ beitrag_id, elternbeitrag_id, zustand, veroeffentlicht_am }`.
    Fehler: `400` (Eingabe), `401` (keine Sitzung), `403` (nicht bestätigt), `404` (Elternteil
    unbekannt oder nicht veröffentlicht), `409` (gleicher Schlüssel, anderer Inhalt), `503`
    (RWI-Ausfall, Body trägt die `beitrag_id`, `zustand = unveroeffentlicht`). Kein SignalR-Aufruf.
- `tests/Mys.Tests/BeitragAntwortTests.cs` (neu): echte Prüfdatenbank und
  `WebApplicationFactory<Program>`; die RWI-Naht über ein Test-Doppel (`IRwiZugriff`) im Testwirt.

## Fälle: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Antworten | Bestätigtes Konto, Elternteil veröffentlicht, Text ≥ 10, Schlüssel gesetzt → `201` mit `beitrag_id`; `elternbeitrag_id` gesetzt; `art` und `ort_id` gleich dem Elternteil; `zustand = veroeffentlicht`; genau zwei Beitragszeilen; genau eine Indexkarte. (Test `Antworten_erfolgreich_201_und_veroeffentlicht`) | — |
| Eingabe | Text 9 oder 2.001 Zeichen, Schlüssel fehlt → `400`; keine neue Zeile, keine Indexkarte. (Test `Antworten_ungueltige_eingabe_400`) | — |
| Recht | Ohne Sitzung → `401`; ohne bestätigte Ortszugehörigkeit → `403`; keine neue Zeile. (Test `Antworten_ohne_bestaetigung_403_und_ohne_sitzung_401`) | — |
| Unbekannter Elternteil | Zufällige `beitrag_id` → `404`; keine Zeile, keine Indexkarte. (Test `Antworten_unbekannter_elternteil_404`) | — |
| Unveröffentlichter Elternteil | Elternteil `unveroeffentlicht` → `404`; keine neue Zeile, keine Indexkarte. (Test `Antworten_unveroeffentlichter_elternteil_404`) | — |
| Wiederholung | Gleicher Schlüssel + gleicher Inhalt → `200` mit derselben `beitrag_id`, keine zweite Zeile, keine zweite Indexkarte. (Test `Antworten_wiederholt_gleicher_schluessel_gleicher_inhalt_200`) | — |
| Konflikt | Gleicher Schlüssel + anderer Inhalt → `409`; weiterhin zwei Zeilen. (Test `Antworten_gleicher_schluessel_anderer_inhalt_409`) | — |
| Antwort auf Antwort | Elternteil ist selbst eine veröffentlichte Antwort → `201`; `elternbeitrag_id` zeigt auf die erste Antwort. (Test `Antworten_auf_antwort_201`) | — |
| RWI-Ausfall (Wurf) | Doppel wirft → `503` mit `beitrag_id`; Antwort bleibt `unveroeffentlicht`/`nicht_indexiert`. (Test `Antworten_rwi_ausfall_doppel_wirft_503_und_lokal_gesichert`) | — |
| RWI-Ausfall (Ergebnis) | Doppel antwortet `Ausfall` → `503` mit `beitrag_id`; Antwort bleibt `unveroeffentlicht`/`nicht_indexiert`. (Test `Antworten_rwi_ausfall_ergebnis_503_und_lokal_gesichert`) | — |
| Kein SignalR | `BeitragEndpunkte` hat keine Methode mit `Hub`/`SignalR` in Parametern oder Rückgabe. (Test `KeinSignalRInBeitragAntwortEndpunkten`) | — |

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet test --project tests/Mys.Tests/Mys.Tests.csproj
  --filter-class "*BeitragAntwortTests"` vor der Umsetzung: **11 gesamt, 8 fehlgeschlagen,
  3 erfolgreich** (`POST /api/mys/v1/beitraege/{id}/antworten` → `404`).
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **206 gesamt, 206 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (1m 40s).
  Davon 11 neue Tests in `tests/Mys.Tests/BeitragAntwortTests.cs`; die bisherigen 195 Tests
  bleiben grün.

## Offene Punkte

- SignalR-Hinweis nach erfolgreicher Veröffentlichung (E29) folgt mit WP-06a.
- Bearbeiten, Löschen/Widerruf und Thema folgen in späteren Paketen.
