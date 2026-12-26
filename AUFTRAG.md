# Auftrag an Zoo Code

Kennung: MYS-06-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 3: Orte in der Nähe und Ortssuche (M10, M11; A2/A5)

Rolle: Daten + Web. Teil 2 (Pinnwand filtern, MYS-06-02) ist abgenommen. Jetzt bekommt die Ansicht A2
ihre „Orte in der Nähe" und die Ansicht A5 den Zugang zu einem fremden Ort: **gelesen wird nur der
Ortskatalog**, der in der eigenen Datenbank steht. Das ist **keine** Schema- und **keine**
Migrationsänderung und **keine** neue Tabelle: `ort_nachbar` wird beim Ortsimport bereits vollständig
berechnet und je Lauf ersetzt (`datastructure.md` § 5, § 9; `db/mys-schema.sql`). Es gibt **keine**
Umkreissuche zur Laufzeit — die Liste wird gelesen, nicht gerechnet. Die fachliche Festlegung steht in
**E-MYS-53** (`docs/entscheidungen.md`, dort bereits protokolliert — **nicht** ändern).

**Vorab — genau lesen:**

- `src/Mys.Data/OrtRepository.cs` — `LesenAsync`, `SucheNachLandUndNameAsync(string land,
  string nameNormalisiert)`, `SucheNachLandUndPlzAsync(string land, string plz)`. Diese Abfragen
  bleiben **unverändert**; die beiden Suchwege werden gelesen, nicht umgebaut.
- `src/Mys.Data/OrtEintrag.cs`; `src/Mys.Data/Ortskatalog/OrtsImport.cs`, Abschnitt
  `NachbarPhaseAsync` (nur die nächsten `MaxNachbarn = 20` je Ort; Sortierung `entfernung_m`, dann
  `nachbar_ort_id`; `rang` 1 = nächster).
- `src/Mys.Web/BeitragEndpunkte.cs` — das Muster: `Basis`, `MapGroup` mit dem `no-store`-Endpunktfilter,
  `FuehreAus`-Hülle, `ProblemHelfer.Fehler(http, 400, "eingabe", …)`, `Results.Json(...)`.
- `src/Mys.Web/DependencyInjection.cs` — `MapMysApi`.
- `datastructure.md` § 3 (`ort`), § 5 (`ort_nachbar`: Primärschlüssel, `rang`, stabile Sortierung,
  Anzeigengrenze 20), § 31 (Suchwege).
- `db/mys-schema.sql` — `ort`, `ort_plz` (Spalten und Prüfungen!), `ort_nachbar`.
- `docs/01-mys-schnittstelle.md` § 2 (Spaltenaufbau der Zeilen) — nur zwei Zeilen ergänzen.
- `tests/Mys.Tests/PinnwandEndpunktTests.cs` — Prüfmuster (Schema anwenden, Ort über
  `OrtRepository.AnlegenAsync` anlegen, RWI-Ersatz, echter HTTP-Lauf, `ConnectionString()`).

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Data/OrtNachbarEintrag.cs` — **neu**: `public sealed class OrtNachbarEintrag` mit
   `OrtId` (Guid), `Land` (string), `Name` (string), `EntfernungM` (int), `Rang` (int). Reine Lesezeile.
2. `src/Mys.Data/OrtRepository.cs` — **additiv** genau eine neue Abfrage
   `NachbarnAsync(Guid ortId, int limit)`:
   `SELECT n.nachbar_ort_id AS OrtId, o.land, o.name, n.entfernung_m, n.rang FROM ort_nachbar n JOIN ort o ON o.ort_id = n.nachbar_ort_id WHERE n.ort_id = @OrtId ORDER BY n.rang LIMIT @Limit;`
   `limit <= 0` → `ArgumentOutOfRangeException(nameof(limit))`. Die vorhandenen Mitglieder und ihr
   Verhalten bleiben unverändert.
3. `src/Mys.Web/OrteEndpunkte.cs` — **neu**: `public static class OrteEndpunkte` mit
   `public const string Basis = "/api/mys/v1"` und `Map(IEndpointRouteBuilder)` nach dem Muster der
   anderen Endpunktdateien (Gruppe mit demselben `no-store`-Filter, `FuehreAus`-Hülle). Zwei Wege:
   - `GET /orte` (öffentlich, **kein** `SitzungFilter`): `land` Pflicht — nach `ToUpperInvariant`
     genau zwei Buchstaben `A`–`Z`, sonst `400`. Danach **genau einer** der beiden Zugänge:
     - `plz`: Text, höchstens 16 Zeichen, **keine** Ziffernprüfung; leere Werte gelten als nicht
       angegeben; `OrtRepository.SucheNachLandUndPlzAsync`.
     - `name`: über `OrtsnameNormalisierer.Normalisiere`, höchstens 100 Zeichen (Eingabe), leer → nicht
       angegeben; `OrtRepository.SucheNachLandUndNameAsync`.
     Weder `plz` noch `name` angegeben → `400`; beide angegeben → `400`. Höchstens **20** Treffer
     ausgeben (die Abfragen liefern bereits `name`, dann `ort_id`). Antwort
     `{ orte: [ { ort_id, land, name } ] }` mit `200` — auch bei leerer Liste.
   - `GET /orte/{ortId:guid}/nachbarn` (öffentlich, **kein** `SitzungFilter`): `ortId` leer oder keine
     UUID → `400`; `OrtRepository.LesenAsync` liefert nichts → `404`; sonst
     `NachbarnAsync(ortId, 20)` und Antwort `{ nachbarn: [ { ort_id, land, name, entfernung_m, rang } ] }`
     mit `200` — auch bei leerer Liste.
   Kein RWI-Aufruf, kein SignalR, keine Sperr- oder Moderationsfilter, keine Zählungen, kein
   `OptionaleKontoIdAsync`.
4. `src/Mys.Web/DependencyInjection.cs` — in `MapMysApi` **nur** die eine Zeile
   `OrteEndpunkte.Map(endpoints);`.
5. `docs/01-mys-schnittstelle.md` — in § 2 **nur** zwei neue Zeilen im vorhandenen Spaltenaufbau:
   „Ortskatalog: Orte suchen" (`GET /api/mys/v1/orte?land=&plz=|name=`; bestätigt, E-MYS-53) und
   „Ortskatalog: Orte in der Nähe" (`GET /api/mys/v1/orte/{ort_id}/nachbarn`; bestätigt, E-MYS-53).
   Sonst nichts — auch nicht die M-Tabelle, nicht `datastructure.md`, nicht `uistructure.md`.
6. `tests/Mys.Tests/OrteEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
   `WebApplicationFactory<Program>` (Muster `PinnwandEndpunktTests.cs`): Schema anwenden, **kein**
   Konto nötig. Drei Katalogorte über `OrtRepository.AnlegenAsync` (Anker, Rasterzelle, Umkreis 8000);
   `ort_plz`-Zeilen direkt per SQL (Pflichtspalten beachten); `ort_nachbar`-Zeilen direkt per SQL —
   mindestens drei Nachbarn, deren `entfernung_m` **absichtlich nicht** in Rang-Reihenfolge eingesetzt
   wird (so wird die Sortierung nach `rang` geprüft), dazu ein weiterer Nachbar mit `rang` 21, der
   nicht erscheinen darf. **Keine neue Tabelle** → **keine** Änderung an den Aufräum-Blöcken der
   übrigen Testdateien.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Nachbarn | Liste nach `rang` 1,2,3 mit steigendem `entfernung_m` (M11) | `rang` 21 fehlt; unbekannte `ort_id` → `404` |
| Ortssuche über PLZ | Treffer; mehrere Orte je PLZ → alle (M10) | weder `plz` noch `name` → `400`; beide zugleich → `400` |
| Ortssuche über Name | normalisiert (Groß-/Kleinschreibung, Umlautschreibweise) findet den Ort | unbekannter Name → `200` mit leerer Liste |
| Grenzen | `land` genau zwei Buchstaben, auch klein geschrieben → Treffer | `land` leer, zu lang oder mit Ziffern → `400`; `ort_id` ohne UUID → `400` |
| Öffentlichkeit | Gast liest Orte und Nachbarn ohne Sitzung | kein RWI-Aufruf (`app.Rwi.Aufrufe == 0`), kein Hub-Typ in der Web-Assembly |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine neue Tabelle, keine Schema- oder
Migrationsänderung, kein `GET /api/mys/v1/meta`, keine Umkreissuche zur Laufzeit, keine Beitrags- oder
Nachbarzahlen je Ort, keine Änderung an `uistructure.md`, `README.md`, `abbildung-rwi.md`,
`datastructure.md` oder `docs/entscheidungen.md`, keine Änderung an anderen Endpunktdateien als
`OrteEndpunkte.cs` (einzige Ausnahme: die eine Zeile in `DependencyInjection.cs`), keine Git-Befehle.
Nur bei echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein
nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden
(`Host=127.0.0.1;Port=5435;Database=mys_test;Username=mys;Password=<wert>`). Bei einem Fehler im
Sammelkommando an der Handshake-Stufe die Testassembly direkt ausführen
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll -noColor`) und beide Ausgaben melden.
Ausgelassene Tests getrennt melden. Derzeit sind 287 Prüffälle grün; die neuen kommen hinzu.
Bericht in `BERICHT.md` mit Kennung **MYS-06-03**, danach Stopp.
