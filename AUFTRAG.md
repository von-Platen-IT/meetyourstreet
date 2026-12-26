# Auftrag an Zoo Code

Kennung: MYS-06-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 4: Zustand im Kopf (M01; A2/A3) — `GET /api/mys/v1/meta`

Rolle: Web. Teil 3 (Orte in der Nähe und Ortssuche, MYS-06-03) ist abgenommen. A2 „Meine
Nachbarschaft“ und A3 „Beitrag“ tragen als letzte offene Datenbindung der Ansicht A2 den **Zustand im
Kopf** (M01): der Browser soll anzeigen, ob **mys** und der **RWI** erreichbar sind, und bei
RWI-Ausfall den Hinweis „Der Finder ist gerade nicht erreichbar“ zeigen, während bekannte Ortsbeiträge
über die **mys-Datenbank** lesbar bleiben. Die fachliche Festlegung steht in **E-MYS-54**
(`docs/entscheidungen.md`, dort bereits protokolliert — **nicht** ändern).

Das ist **keine** Schema- und **keine** Migrationsänderung und **keine** neue Tabelle.

**Vorab — genau lesen:**

- `src/Mys.Web/OrteEndpunkte.cs` — das aktuelle Muster: `Basis`, `MapGroup` mit dem `no-store`-Filter,
  `FuehreAus`-Hülle, `ProblemHelfer.Fehler(http, 4xx, "eingabe", …)`, `Results.Json(...)`.
- `src/Mys.Web/DependencyInjection.cs` — `AddMysWeb` (dort die RWI-Naht im `if`-Block mit
  `MeetYourStreet:RwiAdresse`) und `MapMysApi`.
- `src/Mys.Web/Rwi/HttpRwiZugriff.cs` — die Ausfall-Semantik („Kein Netz, Zeitüberschreitung,
  unlesbare Antwort: keine internen Angaben weiterreichen“).
- `src/Mys.Data/MysDb.cs` — `Oeffne()`.
- `README.md` M01 (§ 8) und § 3.5; `uistructure.md` § 4.5 („Zustand im Kopf“) und A2/A3 (Zeile der
  Ansichtstabelle); `docs/01-mys-schnittstelle.md` § 2, Zeile „Zustand im Kopf“.
- RWI-Vertrag `~/webprojects/rwi/docs/02-api-vertrag.md` — `GET /health` (`{ "status": "ok", … }`).
  Der RWI wird **nicht** geändert.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/Rwi/IRwiErreichbarkeit.cs` — **neu**:
   `public interface IRwiErreichbarkeit { Task<bool> IstErreichbarAsync(CancellationToken
   cancellationToken = default); }`. **`IRwiZugriff` bleibt unverändert** — eine neue Methode dort
   würde alle 17 Prüf-Doubles zum Umbau zwingen.
2. `src/Mys.Web/Rwi/HttpRwiErreichbarkeit.cs` — **neu**, `internal sealed`: hält einen `HttpClient`
   mit der RWI-Basisadresse; Aufruf `GET health`; `200` → `true`; jede andere HTTP-Antwort oder eine
   Ausnahme/Zeitüberschreitung → `false`. Eigener Abbruch (`OperationCanceledException` bei
   abgebrochenem `cancellationToken`) wird weitergeworfen. Keine internen Angaben weiterreichen.
3. `src/Mys.Web/MetaEndpunkte.cs` — **neu**: `public static class MetaEndpunkte` mit
   `public const string Basis = "/api/mys/v1"` und `Map(IEndpointRouteBuilder)` nach dem Muster der
   anderen Endpunktdateien (Gruppe mit demselben `no-store`-Filter, `FuehreAus`-Hülle). **Ein** Weg:
   - `GET /meta` (öffentlich, **kein** `SitzungFilter`): zuerst die **eigene** Datenbank prüfen —
     triviale Abfrage über `MysDb.Oeffne()` (z. B. `SELECT 1`); lässt sie sich nicht öffnen oder
     scheitert die Abfrage → `ProblemHelfer.Fehler(http, 503, "dienst_nicht_verfuegbar", …)`. Sonst
     `rwi = await IRwiErreichbarkeit.IstErreichbarAsync(...)` und Antwort
     `{ mys: true, rwi: <bool> }` mit `200` (**auch** wenn `rwi` `false` ist).
   - Kein SignalR, keine Zählungen, kein `OptionaleKontoIdAsync`, keine weiteren Felder.
4. `src/Mys.Web/DependencyInjection.cs` — genau drei Zeilenwirkung:
   - in `AddMysWeb` **immer** `IRwiErreichbarkeit` registrieren — bei tauglicher RWI-Adresse
     `HttpRwiErreichbarkeit` mit derselben Basisadresse und einer **kurzen** Zeitüberschreitung
     (höchstens 2 Sekunden; der Endpunkt darf nicht hängen); **ohne** taugliche Adresse eine Umsetzung,
     deren `IstErreichbarAsync` `false` liefert (mys startet auch ohne RWI-Angabe, E-MYS-09).
   - in `MapMysApi` die eine Zeile `MetaEndpunkte.Map(endpoints);`.
5. `docs/01-mys-schnittstelle.md` — in § 2 **nur** die vorhandene Zeile „Zustand im Kopf“ anpassen:
   Endpunktzelle `GET /api/mys/v1/meta` **(bestätigt, E-MYS-54)**; Erfolg `200; { mys: true, rwi:
   <bool> }`; Fehler `503 bei Ausfall der eigenen Datenbank`. Sonst nichts — nicht die M-Tabelle,
   nicht `datastructure.md`, nicht `uistructure.md`.
6. `tests/Mys.Tests/MetaEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
   `WebApplicationFactory<Program>` (Muster `OrteEndpunktTests.cs`): Schema anwenden, **kein** Konto
   nötig, `IRwiErreichbarkeit` durch ein **steuerbares** Doppel ersetzen
   (`services.RemoveAll<IRwiErreichbarkeit>(); services.AddSingleton<IRwiErreichbarkeit>(…);`).
   **Keine neue Tabelle** → **keine** Änderung an den Aufräum-Blöcken der übrigen Testdateien.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Kopfzustand (M01) | Doppel meldet RWI erreichbar → `200` `{ mys: true, rwi: true }` | Doppel meldet RWI nicht erreichbar → `200` `{ mys: true, rwi: false }` (kein Fehler; Pinnwand bleibt aus mys lesbar) |
| Eigene Datenbank | erreichbar → `200`, kein RWI-Kartenaufruf | eigener Wirt mit nicht erreichbarem Verbindungsziel (z. B. Port 1) → `503` |
| Öffentlichkeit | Gast ohne Sitzung liest `/meta` | kein Sitzungszwang; kein SignalR-Hub in der Web-Assembly |
| Abgrenzung | `IRwiZugriff` unverändert; kein Kartenaufruf aus `/meta` | nur der leichte `GET health` des Erreichbarkeitsdoppels; keine Schema- oder Migrationsänderung |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine neue Tabelle, keine Schema- oder
Migrationsänderung, keine Änderung an `IRwiZugriff` oder an anderen Endpunktdateien als
`MetaEndpunkte.cs` (einzige Ausnahmen: die Zeilen in `DependencyInjection.cs`), keine Änderung an
`README.md`, `uistructure.md`, `abbildung-rwi.md`, `datastructure.md` oder `docs/entscheidungen.md`,
keine Git-Befehle. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein
nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden
(`Host=127.0.0.1;Port=5435;Database=mys_test;Username=mys;Password=…`). Bricht das
Sammelkommando an der Handshake-Stufe ab, die Testassembly direkt ausführen
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll -noColor`) und beide Ausgaben melden.
Ausgelassene Tests getrennt melden. Derzeit sind 289 Prüffälle grün; die neuen kommen hinzu.
Bericht in `BERICHT.md` mit Kennung **MYS-06-04**, danach Stopp.
