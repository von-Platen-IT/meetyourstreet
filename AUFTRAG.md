# Auftrag an Zoo Code

Kennung: MYS-05B-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05b · Teil 2: Nachbarschaftshilfe und Zusagen — HTTP-Endpunkte und Routen (M32, M34)

Rolle: Schnittstellen (HTTP). WP-05b Teil 1 (MYS-05B-01) ist abgenommen: die Tabellen `hilfegesuch` und `zusage`, die Kernregeln (`HilfeRegeln`, `ZusageRegeln`) und die Abläufe (`HilfeAblaeufe`, `ZusageAblaeufe`, Repositories) stehen. Teil 2 legt nur die HTTP-Endpunkte offen und trägt die bestätigten Vorgänge in die Schnittstellendatei ein. **Keine** Oberfläche, **kein** SignalR, **kein** RWI-Aufruf, **keine** neue Tabelle, **keine** Schemaänderung, keine Initiative und keine Terminwahl.

**Vorab — Schritt 0:** `src/Mys.Core` und `src/Mys.Data` aus Teil 1 bleiben unverändert; die Endpunkte rufen ausschließlich die vorhandenen Abläufe `HilfeAblaeufe` und `ZusageAblaeufe` auf (kein Nachbau von Regeln im Web, V2).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Web/HilfeEndpunkte.cs` — **neu**, im Stil von `MeldeEndpunkte.cs`/`KontaktEndpunkte.cs`, Basis `/api/mys/v1`:
  - `POST /beitraege/{beitragId:guid}/hilfegesuch` — eröffnen.
  - `GET /hilfegesuche` — offene Liste.
  - `PATCH /hilfegesuche/{hilfegesuchId:guid}` — Stand setzen (`stand` im Rumpf).
  - `POST /beitraege/{beitragId:guid}/zusagen` — zusagen.
  - `DELETE /beitraege/{beitragId:guid}/zusagen` — Zusage zurücknehmen.
  - `GET /beitraege/{beitragId:guid}/zusagen` — Zusageliste (nur Organisation).
  Jeder Endpunkt mit `SitzungFilter`; Schreibvorgänge zusätzlich `KontoRegeln.DarfSchreiben` (bestätigte Ortszugehörigkeit); Antworten `Cache-Control: no-store`; Fehler als Problem Details über `ProblemHelfer`.
- `src/Mys.Web/DependencyInjection.cs` — nur `HilfeEndpunkte.Map(endpoints);` in `MapMysApi` ergänzen.
- `tests/Mys.Tests/HilfeEndpunktTests.cs` — **neu**, echte Prüfdatenbank wie `KontaktEndpunktTests.cs`; die Endpunkte über den HTTP-Client prüfen, nicht die Abläufe direkt.
- `docs/01-mys-schnittstelle.md` — **nur** Abschnitt 2: die Zeilen „Zusagen“ und „Zusage zurücknehmen“ als bestätigt führen und „Hilfegesuch eröffnen“, „Offene Hilfegesuche“, „Hilfegesuch: Stand setzen“ sowie „Zusageliste“ ergänzen; Abschnitt 7: API-01 und API-04 auf `[ENT]` für Nachbarschaftshilfe und Zusagen (E-MYS-31, E-MYS-32) nachziehen. Sonst unverändert.
- `docs/hilfe-teil2-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** keine Oberfläche und keine Vorlage; keine Änderung an `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/entscheidungen.md`, `datastructure.md`, `db/mys-schema.sql`; keine Änderung am RWI-Projekt; kein `IRwiZugriff`-Aufruf; kein SignalR; keine neue Tabelle; kein Nachbau von Kernregeln im Web (V2).

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-31, E-MYS-32):**
- **Hilfegesuch (M34).** `POST /beitraege/{beitrag_id}/hilfegesuch` eröffnet aus einem **eigenen, veröffentlichten** Beitrag; ein fremder Beitrag → `403`, ein unveröffentlichter eigener → `403`/`404` nach den vorhandenen Abläufen; ein zweiter Aufruf zum selben Beitrag → `200` mit demselben Hilfegesuch (idempotent, kein zweites). `GET /hilfegesuche` liefert nur `stand = gesucht`, neueste zuerst. `PATCH /hilfegesuche/{id}` setzt `stand` (`hilfe_gefunden`, `erledigt`, `gesucht`); nur die suchende Person, sonst `403`; unzulässiger Übergang → `409`. „Ich helfe“ bleibt der vorhandene Kontaktendpunkt (M23, E-MYS-27) und wird **nicht** neu gebaut.
- **Zusagen (M32).** `POST /beitraege/{beitrag_id}/zusagen` → `201` neu / `200` schon zugesagt; `DELETE` → `204` (wiederholt idempotent); `GET /beitraege/{beitrag_id}/zusagen` liefert die Liste **nur** dem Verfasser (Organisation), sonst `403`. Eine Zusage öffnet weder Gruppe noch Privatgespräch.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `docs/01-mys-schnittstelle.md` § 2, § 7; `src/Mys.Web/MeldeEndpunkte.cs` und `KontaktEndpunkte.cs` als Stilvorbild; `tests/Mys.Tests/KontaktEndpunktTests.cs`; `src/Mys.Data/HilfeAblaeufe.cs`, `ZusageAblaeufe.cs`; `docs/hilfe-teil1-protokoll.md`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 159 Tests bleiben grün; neue Tests grün:
- Eröffnen: eigener veröffentlichter Beitrag → `201`/`200`; fremder Beitrag → `403`; unveröffentlichter eigener Beitrag → `403`; zweiter Aufruf → `200` mit demselben Hilfegesuch (kein zweites).
- Offene Liste: nur `stand = gesucht` erscheint; `hilfe_gefunden` und `erledigt` erscheinen nicht (Gegenprobe).
- Stand setzen: nur die suchende Person; ein Dritter → `403`; unzulässiger Übergang → `409`; `erledigt` setzt `geschlossen_am`.
- Zusage: `201` neu, `200` bei doppelter Betätigung (keine zweite Zusage); `DELETE` → `204`; erneutes Zusagen reaktiviert dieselbe Zeile.
- Zusageliste: Verfasser → `200` mit Liste; ein Dritter → `403` (Gegenprobe).
- Ohne gültige Sitzung → `401`; ohne bestätigte Ortszugehörigkeit → `403`.
- Kein `IRwiZugriff`-Aufruf; keine Tabelle außer `hilfegesuch` und `zusage`; `src/Mys.Core` und `src/Mys.Data` unverändert.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
