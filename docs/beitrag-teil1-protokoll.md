# Protokoll WP-05 Teil 1: Beitrag dauerhaft sichern (Datenhaltung)

Kennung: MYS-05-01 · Rolle: Datenhaltung · 26.12.2026

## Umfang

Umgesetzt ist der erste Schritt der Reihenfolge E29: einen Beitrag dauerhaft in mys sichern
(Tabelle `beitrag`, Kern-Regeln, Ablage). Kein RWI-Schreibweg, keine Indexierung, kein Abgleichlauf,
kein Endpunkt, keine Oberfläche, keine Tabellen `thema`, `hilfegesuch`, `termin`, `anlege_schutz`.

## Schema-Gegenprobe `beitrag` (datastructure.md § 26 ↔ db/mys-schema.sql)

| Spalte | datastructure.md § 26 | db/mys-schema.sql | Typ / Null |
|---|---|---|---|
| `beitrag_id` | ja | ja | uuid PK DEFAULT uuidv7() |
| `verfasser_konto_id` | ja | ja | uuid, leer erlaubt, FK konto |
| `ort_id` | ja | ja | uuid NOT NULL, FK ort |
| `art` | ja | ja | text NOT NULL |
| `text` | ja | ja | text, leer erlaubt, 10–2000 |
| `elternbeitrag_id` | ja | ja | uuid, leer erlaubt, FK beitrag |
| `thema_id` | ja | ja | uuid, leer erlaubt (ohne FK, Tabelle `thema` nicht in diesem Teil) |
| `zustand` | ja | ja | text NOT NULL, 5 Werte |
| `veroeffentlichungs_status` | ja | ja | text NOT NULL, 4 Werte |
| `veroeffentlicht_am` | ja | ja | timestamptz, leer erlaubt |
| `bearbeitet_am` | ja | ja | timestamptz, leer erlaubt |
| `widerrufen_am` | ja | ja | timestamptz, leer erlaubt |
| `geloescht_am` | ja | ja | timestamptz, leer erlaubt |
| `rwi_kennung` | ja | ja | text, leer erlaubt, eindeutig soweit nicht leer |
| `rwi_adresse` | ja | ja | text, leer erlaubt |
| `rwi_veroeffentlicht_am` | ja | ja | timestamptz, leer erlaubt |
| `rwi_widerrufen_am` | ja | ja | timestamptz, leer erlaubt |
| `widerruf_status` | ja | ja | text NOT NULL, 4 Werte |
| `idempotenz_schluessel` | ja | ja | text, Pflicht solange aktiv |
| `erstellt_am` | ja | ja | timestamptz NOT NULL |
| `zuletzt_geaendert_am` | ja | ja | timestamptz NOT NULL |

Gegenprobe in beide Richtungen: 21 Spalten in § 26, 21 Spalten im Schema, keine zusätzliche Spalte.
Der Test `SchemaEnthaeltAlleSpaltenAusDatastructure` prüft die Spaltenliste gegen `information_schema.columns`.

### Suchwege und Indizes (§ 31)

| Suchweg | Index |
|---|---|
| Pinnwand | `ix_beitrag_pinnwand (ort_id, zustand, veroeffentlicht_am, beitrag_id)` |
| Zeitachse | `ix_beitrag_zeitachse (ort_id, veroeffentlicht_am, beitrag_id)` |
| Art-Filter | `ix_beitrag_art (ort_id, art, veroeffentlicht_am, beitrag_id)` |
| Antworten | `ix_beitrag_antworten (elternbeitrag_id, erstellt_am, beitrag_id)` |
| Abgleich | `ix_beitrag_abgleich (veroeffentlichungs_status, zuletzt_geaendert_am)` |
| Idempotenz | `ux_beitrag_idempotenz_aktiv (idempotenz_schluessel)` WHERE aktiv |
| RWI-Kennung | `ux_beitrag_rwi_kennung (rwi_kennung)` WHERE NOT NULL |

## Schlüssel: Beispiel und Gegenbeispiel

- **Idempotenz, gleicher Inhalt/Konto:** Zweiter `SichernAsync` mit `schluessel-1` liefert dieselbe
  `beitrag_id`; `count(*) = 1`. (Test `DoppelterIdempotenzSchluesselGleicherInhaltLiefertDenselbenBeitrag`)
- **Idempotenz, abweichender Inhalt:** Zweiter `SichernAsync` mit `schluessel-2` und anderem Text wirft
  `BeitragKonfliktException` (409). (Test `AbweichenderInhaltMitDemselbenSchluesselIstKonflikt`)
- **Idempotenz, anderes Konto:** Derselbe Schlüssel mit Konto B wirft `BeitragKonfliktException`, die
  fremde `beitrag_id` wird nicht genannt und nicht zurückgegeben; weiterhin `count(*) = 1`.
  (Test `DerselbeSchluesselBeiAnderemKontoLiefertKeinenFremdenBeitrag`)
- **`rwi_kennung`:** Zweite gleiche Kennung verletzt den Unique-Index (`PostgresException`); leere
  Kennung ist mehrfach erlaubt. (Test `RwiKennungIstEindeutigLeerMehrfachErlaubt`)
- **Keyset-Pagination:** Fünf veröffentlichte Beiträge, Seitengröße 2, Fortsetzung über
  `(veroeffentlicht_am, beitrag_id)`; 2 + 2 + 1, keine Doppeleinträge, absteigende Reihenfolge.
  (Test `KeysetPaginationLiefertKeineDoppeleintraege`)

## Zustandsübergänge: Beispiel und Gegenbeispiel

Erlaubt nach § 30: `entwurf` → `unveroeffentlicht`/`widerrufen`/`geloescht`;
`unveroeffentlicht` → `veroeffentlicht`/`widerrufen`/`geloescht`;
`veroeffentlicht` → `widerrufen`/`geloescht`; `widerrufen` → `geloescht`; `geloescht` → nichts.

- **Beispiel:** `unveroeffentlicht` → `widerrufen` setzt `widerrufen_am`, leert `text` und
  `verfasser_konto_id`, setzt `widerruf_status = ausstehend` und entfernt den Anlegeschlüssel.
  (Test `WiderrufLeertTextUndVerfasser`)
- **Gegenbeispiel:** `geloescht` → `veroeffentlicht` wird mit `InvalidOperationException` abgewiesen.
  (Test `UnerlaubterZustandsuebergangWirdAbgewiesen`)
- **Textlänge:** 9 Zeichen und 2.001 Zeichen ungültig, 10 und 2.000 gültig (M06).
  (Test `TextlaengeWirdGeprueft`)

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet build Mys.slnx` mit `BeitragTests.cs` vor der Umsetzung:
  `CS0246: BeitragEintrag nicht gefunden` (Tabelle/Typ fehlte).
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`, Port 5435):
  **78 gesamt, 78 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (18,8 s).
  Davon 10 neue Tests in `tests/Mys.Tests/BeitragTests.cs`; die bisherigen 68 Tests bleiben grün.
- Die `DROP`-Liste der Schemaaufbauten in den vorhandenen Testdateien wurde um `beitrag` ergänzt,
  damit die neue Tabelle bei jedem Schemaaufbau sauber neu entsteht.

## Offene Punkte

- `thema_id` hat noch keinen Fremdschlüssel, weil die Tabelle `thema` nicht Teil dieses Pakets ist.
- `anlege_schutz` (IDEMPOTENZ-01) und der RWI-Widerruf folgen in späteren Teilen.
