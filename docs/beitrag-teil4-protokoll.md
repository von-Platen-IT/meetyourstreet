# Protokoll WP-05 Teil 4: Beitrag widerrufen (RWI-Karte widerrufen)

Kennung: MYS-05-04 · Rolle: Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt ist der Widerruf einer bereits indexierten RWI-Karte (`DELETE /api/v1/rwi/{guid}`,
„Widerrufen, nicht löschen“, `204`/`404`) und die Bestätigung in mys (`widerruf_status`,
`rwi_widerrufen_am`). Kein Abgleichlauf/Wiederanlauf, kein SignalR-Hinweis, kein `PUT`, kein
Endpunkt, keine Route, keine Oberfläche, keine Änderung an `db/mys-schema.sql`.

## Bausteine

- `Mys.Core/Rwi/IRwiZugriff.cs`: neuer Ergebnistyp `RwiWiderrufErgebnis` (`Bestaetigt`,
  `Unbrauchbar`, `Ausfall`) und Methode `KarteWiderrufenAsync(string kennung, CancellationToken)`.
- `Mys.Web/Rwi/HttpRwiZugriff.cs`: `DELETE api/v1/rwi/{kennung}` (Kennung URL-kodiert als
  Pfadanteil). `204` und `404` → `Bestaetigt`; `400` → `Unbrauchbar`; sonst/Netzfehler → `Ausfall`.
- `Mys.Data/BeitragRepository.cs`: `WiderrufFortschreibenAsync(beitragId, widerrufStatus, jetzt)`
  setzt `widerruf_status` und `zuletzt_geaendert_am`; bei `bestaetigt` zusätzlich
  `rwi_widerrufen_am = @Jetzt`. Ein bereits bestätigter Widerruf wird nicht erneut getroffen.
- `Mys.Data/BeitragAblaeufe.cs`: `WiderrufenAsync(beitragId)` liest den Beitrag; ist
  `widerruf_status = bestaetigt`, Erfolg ohne Änderung und ohne Aufruf der Zugriffsnaht. Ohne
  `rwi_kennung` wird `nicht_erforderlich` gesetzt (kein Netzaufruf). Sonst
  `KarteWiderrufenAsync(rwi_kennung)` und Ergebnis fortschreiben. `IndexierenAsync` und
  `VeroeffentlichenAsync` bleiben unverändert.

## Übergänge: Beispiel und Gegenbeispiel

| Übergang | Beispiel | Gegenbeispiel |
|---|---|---|
| `ausstehend` → `bestaetigt` (`204`) | `WiderrufenAsync` ruft die Naht mit der `rwi_kennung` auf, setzt `widerruf_status = bestaetigt` und `rwi_widerrufen_am`. (Test `Widerrufen_204_setzt_bestaetigt_und_zeitpunkt`) | — |
| `ausstehend` → `bestaetigt` (`404`) | Keine Karte mehr vorhanden, dennoch `bestaetigt` + `rwi_widerrufen_am`. (Test `Widerrufen_404_setzt_bestaetigt`) | — |
| `ausstehend` → `ausstehend` (Ausfall) | Kein Netz/Zeitüberschreitung: keine Änderung, `rwi_widerrufen_am` bleibt leer, nachholbar. (Test `Widerrufen_Ausfall_laesst_ausstehend`) | — |
| ohne `rwi_kennung` → `nicht_erforderlich` | Nie indexierter Beitrag: `nicht_erforderlich`, Zugriffsnaht wird **nicht** aufgerufen. (Test `Widerrufen_ohne_rwi_kennung_setzt_nicht_erforderlich_ohne_aufruf`) | — |
| Idempotenz | Zweiter Aufruf nach bestätigtem Widerruf ändert nichts und ruft die Naht nicht erneut auf. (Test `Widerrufen_zweiter_Aufruf_ist_idempotent`) | — |
| HTTP `DELETE` | `204`/`404` → `Bestaetigt`, `400` → `Unbrauchbar`, `500`/Wurf → `Ausfall`; Kennung URL-kodiert. (Tests `KarteWiderrufen_*`) | — |

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet build Mys.slnx` mit `BeitragWiderrufTests.cs` vor der
  Umsetzung: 3× `CS0246: RwiWiderrufErgebnis nicht gefunden`.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **109 gesamt, 109 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (24,4 s).
  Davon 10 neue Tests in `tests/Mys.Tests/BeitragWiderrufTests.cs`; die bisherigen 99 Tests
  bleiben grün.

## Offene Punkte

- Abgleichlauf/Wiederanlauf (WP-05 Teil 5), SignalR-Hinweis (WP-06a) folgen in späteren Teilen.
