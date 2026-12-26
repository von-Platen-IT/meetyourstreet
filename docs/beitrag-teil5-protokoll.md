# Protokoll WP-05 Teil 5: Abgleichlauf und Wiederanlauf

Kennung: MYS-05-05 · Rolle: Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt ist der Abgleichlauf für offene Veröffentlichungen und ausstehende Widerrufe
(`datastructure.md` § 32, E-MYS-17, E-MYS-18). Kein SignalR-Hinweis, kein Endpunkt, keine Route,
keine Oberfläche, keine Tabelle, keine Migration beim Start, kein Hintergrunddienst/Timer, kein
Takt. Die RWI-Karte wird widerrufen, nicht gelöscht. `BeitragAblaeufe` bleibt unverändert; der
Abgleich spricht ausschließlich über dessen vorhandene Methoden (V3/V4).

## Bausteine

- `Mys.Data/BeitragRepository.cs`: zwei lesende Abfragen ergänzt, alle vorhandenen Methoden
  unverändert.
  - `OffeneVeroeffentlichungenAsync(limit)`: `zustand IN ('unveroeffentlicht','veroeffentlicht')`
    **und** `veroeffentlichungs_status IN ('nicht_indexiert','indexiert','fehlgeschlagen')`,
    sortiert nach `zuletzt_geaendert_am` aufsteigend (Tiebreaker `beitrag_id`), liefert
    Beitragskennungen. `entwurf`, `widerrufen`, `geloescht` sind ausgeschlossen.
  - `AusstehendeWiderrufeAsync(limit)`: `widerruf_status IN ('ausstehend','fehlgeschlagen')`,
    sortiert nach `zuletzt_geaendert_am` aufsteigend (Tiebreaker `beitrag_id`), liefert
    Beitragskennungen; auch ohne `verfasser_konto_id`.
- `Mys.Data/BeitragAbgleich.cs` (neu): `BeitragAbgleich` mit `AbgleichenAsync(CancellationToken)`
  und `AbgleichErgebnis(Widerrufen, Indexiert, Veroeffentlicht, Offen)`. Obergrenze je Lauf und
  Abfrage: `Obergrenze = 200`.
  - Zuerst Widerrufe: je Kennung `BeitragAblaeufe.WiderrufenAsync(beitragId)`.
  - Danach Veröffentlichungen: je Kennung `BeitragAblaeufe.IndexierenAsync(beitragId)` bei
    `nicht_indexiert`/`fehlgeschlagen`; gilt danach `veroeffentlichungs_status = indexiert`, folgt
    `BeitragAblaeufe.VeroeffentlichenAsync(beitragId)`.
  - `Offen` zählt die am Ende des Laufs noch offenen Widerrufe und Veröffentlichungen.

## Übergänge: Beispiel und Gegenbeispiel

| Übergang | Beispiel | Gegenbeispiel |
|---|---|---|
| `nicht_indexiert` + `unveroeffentlicht` → `veroeffentlicht`/`veroeffentlicht` | Ein Lauf legt die Karte an (`PUT`) und veröffentlicht anschließend; `veroeffentlicht_am` gesetzt. (Test `Abgleich_nicht_indexiert_und_unveroeffentlicht_legt_Karte_an_und_veroeffentlicht`) | — |
| `indexiert` + `unveroeffentlicht` → `veroeffentlicht`/`veroeffentlicht` | Nur veröffentlicht, **kein** `PUT`. (Test `Abgleich_indexiert_und_unveroeffentlicht_veroeffentlicht_ohne_PUT`) | — |
| `entwurf` | Wird nicht fortgesetzt: kein Nahtaufruf, kein Zustandswechsel. (Test `Abgleich_entwurf_wird_nicht_fortgesetzt`) | — |
| `widerrufen`/`geloescht` mit offenem Veröffentlichungsstatus | Nicht indexiert, **kein** `PUT`; ein ausstehender Widerruf ohne `rwi_kennung` wird als `nicht_erforderlich` nachgeholt (kein Netzaufruf). (Test `Abgleich_widerrufen_und_geloescht_mit_offenem_Status_werden_nicht_indexiert`) | — |
| Ausfall beim Indexieren | Beitrag bleibt `nicht_indexiert`; ein zweiter Lauf holt nach und veröffentlicht. (Test `Abgleich_Ausfall_beim_Indexieren_holt_im_zweiten_Lauf_nach`) | — |
| Widerruf `ausstehend` mit leerem `verfasser_konto_id` | `DELETE` mit der `rwi_kennung`, danach `widerruf_status = bestaetigt` und `rwi_widerrufen_am` gesetzt. (Test `Abgleich_Widerruf_ausstehend_mit_leerem_Verfasser_widerruft_Karte`) | — |
| Wiederholung | Zweiter Lauf veröffentlicht nicht erneut und widerruft nicht erneut; `zuletzt_geaendert_am` bleibt. (Test `Abgleich_zweiter_Lauf_ist_idempotent`) | — |
| Zählwerte | Je Lauf erledigte und offene Beiträge stimmen über mehrere Beiträge. (Test `Abgleich_Zaehlwerte_stimmen_ueber_mehrere_Beitraege`) | — |

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet build Mys.slnx` mit `BeitragAbgleichTests.cs` vor der
  Umsetzung: `CS0246: BeitragAbgleich nicht gefunden`.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **117 gesamt, 117 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (26,7 s).
  Davon 8 neue Tests in `tests/Mys.Tests/BeitragAbgleichTests.cs`; die bisherigen 109 Tests
  bleiben grün.

## Offene Punkte

- SignalR-Hinweis (WP-06a), Takt/Hintergrunddienst und Endpunkt/Route folgen in späteren Paketen.
