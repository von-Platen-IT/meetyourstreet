# Protokoll WP-05 Teil 3: Beitrag veröffentlichen (Datenhaltung/Zugriff)

Kennung: MYS-05-03 · Rolle: Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt ist Schritt 3 der Reihenfolge E29: den indexierten Beitrag in mys sichtbar schalten
(`zustand = veroeffentlicht`, `veroeffentlichungs_status = veroeffentlicht`). Kein SignalR-Hinweis,
kein Abgleichlauf, kein `DELETE`/Widerruf, kein Endpunkt, keine Oberfläche, keine Änderung an
`db/mys-schema.sql`.

## Bausteine

- `Mys.Data/BeitragRepository.cs`: `VeroeffentlichenAsync(beitragId, veroeffentlichtAm, jetzt)` setzt
  `zustand = veroeffentlicht`, `veroeffentlichungs_status = veroeffentlicht`,
  `veroeffentlicht_am = @VeroeffentlichtAm` und `zuletzt_geaendert_am`. Nur aus
  `entwurf`/`unveroeffentlicht` mit `veroeffentlichungs_status = indexiert`; bei
  `widerrufen`/`geloescht` keine Änderung. Ein bereits `veroeffentlichter` Beitrag wird nicht
  getroffen (idempotent).
- `Mys.Data/BeitragAblaeufe.cs`: `VeroeffentlichenAsync(beitragId)` liest den Beitrag; ist er bereits
  `veroeffentlicht`, meldet der Ablauf Erfolg ohne Änderung. Nur aus `entwurf`/`unveroeffentlicht`
  mit `veroeffentlichungs_status = indexiert`; `veroeffentlicht_am = rwi_veroeffentlicht_am`, nur
  wenn dieser leer ist der aktuelle Zeitpunkt (E-MYS-14). `IndexierenAsync` bleibt unverändert.

## Übergänge: Beispiel und Gegenbeispiel

| Übergang | Beispiel | Gegenbeispiel |
|---|---|---|
| `indexiert` → `veroeffentlicht` | `VeroeffentlichenAsync` setzt `zustand = veroeffentlicht`, `veroeffentlichungs_status = veroeffentlicht`, `veroeffentlicht_am = rwi_veroeffentlicht_am`. (Test `Veroeffentlichen_setzt_zustand_status_und_zeitpunkt_aus_rwi`) | Ohne `indexiert` keine Veröffentlichung. |
| Idempotenz | Zweiter Aufruf ändert nichts und meldet Erfolg; `zuletzt_geaendert_am` bleibt gleich. (Test `Veroeffentlichen_zweiter_Aufruf_ist_idempotent`) | — |
| `nicht_indexiert` | Keine Veröffentlichung, `zustand` bleibt `unveroeffentlicht`. (Test `Veroeffentlichen_ohne_indexiert_erfolgt_nicht`) | — |
| `fehlgeschlagen` | Keine Veröffentlichung, `zustand` bleibt `unveroeffentlicht`. (Test `Veroeffentlichen_bei_fehlgeschlagen_erfolgt_nicht`) | — |
| `widerrufen`/`geloescht` | Keine Änderung, Zustand bleibt erhalten. (Test `Veroeffentlichen_bei_widerrufen_und_geloescht_erfolgt_nicht`) | — |
| `rwi_veroeffentlicht_am` leer | Aktueller Zeitpunkt wird gesetzt. (Test `Veroeffentlichen_ohne_rwi_zeitpunkt_nimmt_aktuellen_zeitpunkt`) | — |

## Sichtbarkeit: Nachweis vor/nach dem Veröffentlichen

- **Vorher:** Die Pinnwandabfrage `PinnwandAsync(ortId, null, null, 10)` liefert den indexierten,
  aber noch nicht veröffentlichten Beitrag nicht (leere Liste).
- **Nachher:** Nach `VeroeffentlichenAsync` liefert die Pinnwandabfrage beide Beiträge genau einmal,
  absteigend nach `veroeffentlicht_am` geordnet (jüngerer zuerst).
  (Test `Pinnwand_zeigt_Beitrag_vor_Veröffentlichen_nicht_und_danach_genau_einmal`)

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet build Mys.slnx` mit `BeitragVeroeffentlichungTests.cs` vor der
  Umsetzung: 10× `CS1061: BeitragAblaeufe enthält keine Definition für VeroeffentlichenAsync`.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **99 gesamt, 99 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (24,7 s).
  Davon 7 neue Tests in `tests/Mys.Tests/BeitragVeroeffentlichungTests.cs`; die bisherigen 92 Tests
  bleiben grün.

## Offene Punkte

- SignalR-Hinweis (WP-06a), Abgleichlauf und Widerruf/`DELETE` folgen in späteren Teilen.
