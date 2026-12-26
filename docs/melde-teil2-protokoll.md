# Protokoll WP-05a Teil 2: Melden und Blockieren, Zutritt (M25, M27)

Kennung: MYS-05A-02 · Rolle: Kern-Regeln, Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt sind die zwei Tabellen `meldung` und `sperre` nach `datastructure.md` § 43 sowie die
Regeln und Abläufe für Melden, Prüfen, Entscheiden, Sperren, Aufheben und die Sperrprüfung
(M25, M27; E-MYS-23, E-MYS-24). **Kein** Endpunkt, **keine** Route, **keine** Oberfläche, **kein**
SignalR, **kein** RWI-Aufruf. Die Tabelle `moderationsentscheidung` gehört zu M26 und wurde
**nicht** angelegt. Löschfristen wurden nicht erfunden (GESPRAECH-01 bis GESPRAECH-03 bleiben
offen); die Moderationsrechte (MELDUNG-01) bleiben offen und folgen mit M26.

## Bausteine

- `db/mys-schema.sql`: die zwei Tabellen `meldung` und `sperre` mit Spalten, fachlichen Typen
  (`uuid`, `timestamptz`), Primärschlüsseln, Fremdverweisen auf `konto`, CHECKs
  (`meldung.zustand` in `offen`/`geprueft`/`entschieden`; `geprueft` setzt `bearbeitet_am`;
  `entschieden` verlangt `entscheidung`, `entschieden_von_konto_id` und `entschieden_am`;
  `sperre` mit `aufgehoben_am`, sobald `gueltig_bis` gesetzt ist; keine Selbstsperre) und den
  Nachlade-Indizes aus § 45 (`ix_meldung_offen`, `ix_sperre_aktiv`). Eindeutigkeit der aktiven
  Sperre je `(sperrer_konto_id, gesperrtes_konto_id)` über `ux_sperre_aktiv ... WHERE gueltig_bis IS NULL`.
- `src/Mys.Core/MeldeRegeln.cs` (neu): Ziel-Arten, Zustandskonstanten und Übergangsprüfungen für
  `meldung` und `sperre` (`offen → geprueft → entschieden`, `offen → entschieden`; `entschieden`
  ist endgültig), Aktivitäts- und Zweiseitigkeitsregel der Sperre. Kein Datenbank- oder
  Oberflächenbezug (V2).
- `src/Mys.Data/MeldungRepository.cs` (neu): Anlegen mit Pflichtprüfung, Lesen, optimistisches
  Setzen des Zustands aus dem erwarteten Ausgangszustand.
- `src/Mys.Data/SperreRepository.cs` (neu): Anlegen, Lesen, aktive Sperre derselben Richtung,
  zweiseitige Blockierprüfung, Aufheben (`gueltig_bis` und `aufgehoben_am`).
- `src/Mys.Data/MeldeAblaeufe.cs` (neu): `MeldungAblaeufe` (melden, prüfen, entscheiden) und
  `SperreAblaeufe` (sperren, aufheben, Sperre prüfen) mit Ergebnistypen.
- `src/Mys.Data/PrivatAblaeufe.cs` (geändert): `KontaktAblaeufe.StellenAsync` prüft die Sperre vor
  dem Anlegen und weist mit `Blockiert` ab (E-MYS-24). Die Änderung ist durch die fachliche
  Vorgabe E-MYS-24 gedeckt, auch wenn die Datei nicht in der Dateiliste des Auftrags stand.
- `tests/Mys.Tests/MeldeTests.cs` (neu): 6 Tests zu Pflichtfeldern, Zustand, Übergängen,
  zweiseitiger Sperre, Eindeutigkeit, Aufhebung, Zutritt, fehlendem öffentlichen Weg und
  fehlendem RWI-Aufruf.
- `tests/Mys.Tests/*.cs` (vorhanden): je Datei die `DROP TABLE`-Liste um `meldung` und `sperre`
  mit `CASCADE` ergänzt (Schritt 0).

## Übergänge: Beispiel und Gegenbeispiel

| Übergang | Beispiel | Gegenbeispiel |
|---|---|---|
| Melden (`offen`) | `ziel_art`, `ziel_id` und `grund` sind Pflicht; gespeichert wird `zustand = offen`. (Test `MeldenVerlangtPflichtfelderUndSpeichertZustandOffen`) | Fehlender Grund, fehlendes Ziel, unbekannte Ziel-Art oder fehlender Melder werden abgewiesen. |
| Prüfen (`offen` → `geprueft`) | `bearbeitet_am` wird gesetzt. (Test `EntscheidenSetztFelderUndVerbietetRueckweg`) | — |
| Entscheiden (`geprueft` → `entschieden`) | `entscheidung`, `entschieden_von_konto_id` und `entschieden_am` werden gesetzt. (Test `EntscheidenSetztFelderUndVerbietetRueckweg`) | Der Übergang von `entschieden` zurück (Prüfen oder erneutes Entscheiden) ist abgewiesen. |
| Sperren | Eine aktive Sperre blockiert neue Kontaktanfragen in **beide** Richtungen. (Test `SperreBlockiertKontaktanfrageInBeideRichtungenUndIstEindeutig`) | Eine zweite aktive Sperre derselben Richtung entsteht nicht (Eindeutigkeit, `Konflikt`). |
| Aufheben | `gueltig_bis` und `aufgehoben_am` werden gesetzt; danach ist die Anfrage wieder möglich. (Test `SperreBlockiertKontaktanfrageInBeideRichtungenUndIstEindeutig`) | Nur die sperrende Person darf aufheben. |
| Zutritt (M27) | Ein Dritter mit bekannter Gesprächskennung bleibt abgewiesen. (Test `DritterMitBekannterGespraechskennungBleibtAbgewiesen`) | Meldungen und Sperren haben keinen öffentlichen Lese- oder Schreibweg. (Test `MeldungUndSperreHabenKeinenOeffentlichenWeg`) |
| Kein RWI-Aufruf | `MeldungAblaeufe`/`SperreAblaeufe` halten keinen `IRwiZugriff`. (Test `MeldeAblaeufeNutzenKeinenRwiZugriff`) | — |

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `MeldeTests.EntscheidenSetztFelderUndVerbietetRueckweg` schlug
  fehl (`Expected: Abgewiesen, Actual: Erfolg`), weil `MeldeRegeln.IstMeldungUebergangErlaubt`
  den Selbstübergang `entschieden → entschieden` zuließ. Die Ausnahme wurde entfernt.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **134 gesamt, 134 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (42,3 s).
  Davon 6 neue Tests in `tests/Mys.Tests/MeldeTests.cs`; die bisherigen 128 Tests bleiben grün.

## Offene Punkte

- Löschfristen für Meldungen und Moderationsentscheidungen (GESPRAECH-02) bleiben offen; nicht
  erfunden.
- Dauer und Aufhebung einer Blockierung (GESPRAECH-03) bleiben offen; umgesetzt ist unbefristet
  bis Aufhebung mit sofortiger Wirkung.
- Moderationsrechte und Rollen (MELDUNG-01) folgen mit M26 (MYS-05A-03); die Tabelle
  `moderationsentscheidung` wird dort angelegt.
- Endpunkt, Route, Oberfläche und SignalR folgen in späteren Paketen.
