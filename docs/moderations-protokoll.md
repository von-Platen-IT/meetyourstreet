# Protokoll WP-05a Teil 3: Moderation (M26; MELDUNG-01 als E-MYS-25)

Kennung: MYS-05A-03 · Rolle: Kern-Regeln, Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt ist die Tabelle `moderationsentscheidung` nach `datastructure.md` § 43 sowie die
Regeln und Abläufe für Sehen und Entscheiden einer Meldung (M26; E-MYS-25). **Kein** Endpunkt,
**keine** Route, **keine** Oberfläche, **kein** SignalR, **kein** RWI-Aufruf. Die Ausblende-Wirkung
auf `beitrag`/`nachricht` folgt mit MYS-05A-04. Löschfristen wurden nicht erfunden
(GESPRAECH-01, GESPRAECH-02 bleiben offen).

## Bausteine

- `db/mys-schema.sql`: Tabelle `moderationsentscheidung` mit Spalten und fachlichen Typen
  (`uuid`, `timestamptz`), Primärschlüssel `entscheidung_id`, Fremdverweisen `meldung_id` auf
  `meldung` und `moderator_konto_id` auf `konto`, CHECKs (`entscheidung` in
  `ausblenden`/`sperren`/`keine_massnahme`; `begruendung` nicht leer).
- `datastructure.md` § 48: MELDUNG-01 von `[OFF]` auf `[ENT]` gesetzt, Entscheidungstendenz auf
  E-MYS-25 (aktive Rolle `moderator`). Sonst keine Änderung an `datastructure.md`.
- `src/Mys.Core/ModerationsRegeln.cs` (neu): Entscheidungskonstanten (`ausblenden`, `sperren`,
  `keine_massnahme`), Rollenname `moderator`, Prüfung der Entscheidungswerte und des Rollennamens.
  Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/ModerationsRepository.cs` (neu): Anlegen mit Pflichtprüfung, Lesen je Meldung
  (stabile Sortierung nach `erstellt_am`, dann `entscheidung_id`).
- `src/Mys.Data/ModerationsAblaeufe.cs` (neu): `ModerationsAblaeufe` mit `SeenAsync` und
  `EntscheidenAsync` sowie Ergebnistypen (`MeldungSicht`, `MeldeSichtErgebnis`,
  `ModerationsEntscheidungErgebnis`). Rechteprüfung über `RolleRepository.RollenJeKontoAsync`
  (aktive Rolle `moderator`, `gueltig_bis IS NULL`). `EntscheidenAsync` schreibt genau eine
  `moderationsentscheidung`-Zeile, setzt die Meldung über `MeldungAblaeufe.EntscheidenAsync` auf
  `entschieden` und sperrt bei `sperren` das betroffene Konto über `KontoAblaeufe.SperrenAsync`
  (Sitzungen widerrufen). `MeldungAblaeufe` aus Teil 2 bleibt unverändert.
- `tests/Mys.Tests/ModerationsTests.cs` (neu): 4 Tests zu Sehen, Entscheiden, Sperren und
  fehlendem RWI-Aufruf.
- `tests/Mys.Tests/*.cs` (vorhanden): je Datei die `DROP TABLE`-Liste um
  `moderationsentscheidung` mit `CASCADE` ergänzt (Schritt 0).

## Fälle: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Sehen | Ein aktiver `moderator` liest Meldung mit Grund, meldender Person, `ziel_art`, `ziel_id`, Zustand und Zeiten. (Test `SehenLiefertMeldungNurFuerAktivenModerator`) | Ein Konto ohne aktive Rolle `moderator` und ein Konto mit abgelaufener Rollenzuordnung (`gueltig_bis` gesetzt) werden abgewiesen; kein öffentlicher Weg zu Meldung oder meldender Person. |
| Entscheiden | Ein aktiver `moderator` entscheidet mit `ausblenden` und Begründung; es entsteht genau eine `moderationsentscheidung`-Zeile, die Meldung steht auf `entschieden` mit `entschieden_von_konto_id` = Moderator und `entschieden_am`. (Test `EntscheidenNurDurchModeratorUndGenauEineZeile`) | Nicht-Moderator, unbekannte Entscheidung (`loeschen`), leere Begründung und ein zweiter Entscheid werden abgewiesen; keine zweite Zeile. |
| Sperren | `entscheidung = sperren` setzt das betroffene Konto (Verfasser des gemeldeten Beitrags) auf `zustand = gesperrt` und widerruft dessen Sitzungen (`widerrufen_grund = sperre`). (Test `SperrenSperrtBetroffenesKontoUndWiderruftSitzungen`) | Ein nicht auflösbares Ziel (z. B. `gruppe`) oder ein gelöschtes Konto wird abgewiesen; die Meldung bleibt unentschieden. |
| Kein RWI-Aufruf | `ModerationsAblaeufe` hält keinen `IRwiZugriff`. (Test `ModerationsAblaeufeNutzenKeinenRwiZugriff`) | — |

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet build Mys.slnx` schlug mit
  `CS0246: ModerationsAblaeufe nicht gefunden` fehl, weil die neuen Typen noch fehlten.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container
  `mys-mys-db-1`, Port 5435): **138 gesamt, 138 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**
  (46,2 s). Davon 4 neue Tests in `tests/Mys.Tests/ModerationsTests.cs`; die bisherigen 134 Tests
  bleiben grün.
- Hinweis zur Prüfdatenbank: Das Passwort der Rolle `mys` im Container passte nicht zum
  Container-Env; es wurde in der eigenen Prüfdatenbank auf den Env-Wert gesetzt, ohne Ausgabe.

## Offene Punkte

- Löschfristen für Meldungen und Moderationsentscheidungen (GESPRAECH-02) bleiben offen; nicht
  erfunden.
- Ausblende-Wirkung auf `beitrag`/`nachricht` und Endpunkt, Route, Oberfläche, SignalR folgen mit
  MYS-05A-04 bzw. späteren Paketen.
- Auflösung des betroffenen Kontos bei `ziel_art = gruppe` ist offen, weil es noch keine
  Gruppentabelle gibt; `sperren` wird dort abgewiesen.
