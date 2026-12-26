# Auftrag an Zoo Code

Kennung: MYS-05C-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 2: Initiative und Mitgliedschaft — HTTP-Endpunkte (M33, M37)

Rolle: Schnittstelle auf Basis von Kern und Abläufen. WP-05c Teil 1 ist mit MYS-05C-01 abgenommen
(Datenhaltung, Kern `InitiativeRegeln`, `InitiativeRepository`, `InitiativeAblaeufe`; 182 Tests grün).
Dieser Teil legt die HTTP-Endpunkte für **Gründen, Beitreten, Austreten, Abschließen und Weiterführen**
an. **Keine** Oberfläche (kein HTML, kein JavaScript), **kein** SignalR, **kein** RWI-Aufruf,
**keine** Terminwahl und kein Kalender (M35/M36 folgen später), **kein** „Ergebnis veröffentlichen“
(ein eigener öffentlicher Ergebnisbeitrag über die Veröffentlichungslogik folgt in einem späteren Teil),
**kein** Leitungswechsel (INITIATIVE-02 bleibt offen). Nachrichten im Gruppenraum bleiben unberührt.

**Vorab — Schritt 0:** `docs/01-mys-schnittstelle.md` § 2 ist maßgeblich (Zeilen „Initiative gründen“,
„Beitreten“, „Austreten“, „Initiative abschließen“, „Initiative weiterführen“). Basis ist
`/api/mys/v1`. Es wird **kein** neuer Endpunkt und kein neues Feld erfunden; die Abläufe aus Teil 1
werden unverändert aufgerufen. Die Endpunkte sind dünn: Rechte aus der Sitzung prüfen, Ablauf aufrufen,
Ergebnis auf HTTP abbilden — keine Fachregel im Web nachbauen (V2), die Prüfung sitzt im Dienst (V4).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Web/InitiativeEndpunkte.cs` — **neu**, im Stil von `HilfeEndpunkte.cs` (MapGroup(`/api/mys/v1`),
  Antwort-Header `Cache-Control: no-store`, `SitzungFilter`, `SitzungKontextAus(http)`,
  `ProblemHelfer.Fehler`). Fünf Endpunkte, Aufrufer aus README M33/M37 und § 2:
  - `POST /api/mys/v1/initiativen` — **Gründen**. Aufrufer: Verfasser; Recht: nur der Verfasser eines
    **eigenen, veröffentlichten** Beitrags. Eingabe: `ursprung_beitrag_id` (Pflicht), optional `titel`,
    `ziel`. Erfolg: `201` neu mit `initiative_id`, `200` schon vorhanden (idempotent je Ursprungsbeitrag);
    fremder oder unveröffentlichter Beitrag → `403`/`404`. Fehler: `400`, `401`, `403`, `404`, `409`.
  - `POST /api/mys/v1/initiativen/{initiativeId:guid}/mitglieder` — **Beitreten**. Aufrufer: Konto mit
    bestätigter Ortszugehörigkeit. Erfolg: `201` neu / `200` schon Mitglied; abgeschlossene oder
    geschlossene Initiative → `403`/`409`; unbekannt → `404`. Fehler: `401`, `403`, `404`, `409`.
  - `DELETE /api/mys/v1/initiativen/{initiativeId:guid}/mitglieder/{kontoId:guid}` — **Austreten**.
    Nur die **eigene** Mitgliedschaft (`kontoId` = eigenes Konto; sonst `403`). Erfolg: `204`;
    wiederholter Austritt idempotent `204`. Fehler: `401`, `403`, `404`.
  - `POST /api/mys/v1/initiativen/{initiativeId:guid}/abschliessen` — **Abschließen**. Nur **Leitung**.
    Eingabe: optional `ergebnis_beitrag_id` (eigener, bereits veröffentlichter Beitrag; fremder oder
    unveröffentlichter → `403`). Erfolg: `200`; `zustand = abgeschlossen`. Fehler: `401`, `403`, `404`, `409`.
  - `POST /api/mys/v1/initiativen/{initiativeId:guid}/weiterfuehren` — **Weiterführen** (M37, E-MYS-35).
    Nur **Leitung**; nur aus `abgeschlossen`. Erfolg: `200`; `zustand = aktiv`, `abgeschlossen_am` geleert.
    Fehler: `401`, `403`, `404`, `409`.
  Jede Antwort ist JSON; keine internen Angaben außerhalb der Berechtigung (die Mitgliederliste bleibt intern).
- `src/Mys.Web/DependencyInjection.cs` — **eine Zeile**: in `MapMysApi` nach `HilfeEndpunkte.Map(endpoints);`
  die Zeile `InitiativeEndpunkte.Map(endpoints);` ergänzen (sonst unverändert).
- `tests/Mys.Tests/InitiativeEndpunktTests.cs` — **neu**, echte Prüfdatenbank und
  `WebApplicationFactory<Program>` wie `HilfeEndpunktTests.cs`. Beispiel und Gegenbeispiel je Endpunkt.
- `docs/initiative-teil2-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen,
  keine Zugangsdaten.

**Ausgeschlossen:** keine Oberfläche (kein HTML, kein JavaScript) außer den Endpunkten; kein SignalR;
kein `IRwiZugriff`-Aufruf; keine Änderung an `src/Mys.Api/Program.cs` (Registrierung nur über
`DependencyInjection`), `src/Mys.Core`, `src/Mys.Data`, `db/mys-schema.sql`, `README.md`,
`datastructure.md`, `uistructure.md`, `abbildung-rwi.md`; keine Änderung an `docs/entscheidungen.md`
und `docs/01-mys-schnittstelle.md` (von Hermes gepflegt); keine Terminwahl, kein Kalender, keine
Terminfreigabe (M35/M36); **kein** „Ergebnis veröffentlichen“; kein Leitungswechsel (INITIATIVE-02
bleibt offen); keine Löschfristen erfinden (INITIATIVE-01 bleibt `[OFF]`); keine Nachrichtenfunktion
im Gruppenraum. `tests/Mys.Tests/*.cs` bleiben bis auf die neue Datei unverändert.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-35):**
- Der Weiterführen-Endpunkt ist ein eigener Vorgang (`POST …/weiterfuehren`), weil M37 „abschließen oder
  weiterführen“ verlangt und der Ablauf `WeiterfuehrenAsync` sonst unerreichbar bliebe. Er ändert nur
  die Leitung aus `abgeschlossen`.
- Der Austritt eines fremden Kontos ist `403`; die eigene Mitgliedschaft ist die einzige, die geändert
  werden darf. Beitreten setzt eine bestätigte Ortszugehörigkeit voraus, Abschließen/Weiterführen die
  Leitung — die Regeln stammen aus Teil 1 (`InitiativeRegeln`), nicht aus dem Web.
- Kein `idempotenz_schluessel` für diese Vorgänge: die Idempotenz liegt im Ablauf selbst (gleicher
  Ursprungsbeitrag → dieselbe Initiative; keine zweite aktive Mitgliedschaft; wiederholtes Austreten
  oder Abschließen ohne weitere Wirkung). Ein künstlicher Schlüssel wäre ohne Nutzen.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `docs/01-mys-schnittstelle.md` § 2 (nur die betroffenen Zeilen);
   `src/Mys.Web/HilfeEndpunkte.cs`; `src/Mys.Web/DependencyInjection.cs`; `src/Mys.Web/Sitzung.cs`;
   `src/Mys.Data/InitiativeAblaeufe.cs`; `tests/Mys.Tests/HilfeEndpunktTests.cs`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
   (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 182 Tests bleiben grün; neue Tests grün:
- Gründen: eigener veröffentlichter Beitrag → `201` mit `initiative_id`, genau eine Initiative und ein
  Gruppenraum; fremder Beitrag → `403`; unveröffentlichter Beitrag → `403`/`404`; zweiter Aufruf → `200`
  mit derselben `initiative_id`.
- Beitreten: erste Mitgliedschaft `201`; zweite → `200`, keine zweite aktive Zeile; abgeschlossene oder
  geschlossene Initiative → `403`/`409`; ohne bestätigte Ortszugehörigkeit → `403`.
- Austreten: eigene Mitgliedschaft → `204`, die Gruppenteilnahme endet; fremdes Konto → `403`;
  wiederholt → `204`.
- Abschließen: Leitung → `200`, `zustand = abgeschlossen`, bleibt in der Liste; Nicht-Leitung → `403`;
  fremder oder unveröffentlichter Ergebnisbeitrag → `403`; unbekannte Initiative → `404`.
- Weiterführen: Leitung aus `abgeschlossen` → `200`, wieder `aktiv`; Nicht-Leitung → `403`; aus `aktiv` → `409`.
- Kein `IRwiZugriff`-Aufruf in den Endpunkten; `src/Mys.Core`, `src/Mys.Data`, `db/mys-schema.sql`,
  `README.md`, `datastructure.md`, `uistructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` und
  `docs/01-mys-schnittstelle.md` unverändert.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
