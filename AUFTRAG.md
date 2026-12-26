# Auftrag an Zoo Code

Kennung: MYS-05C-09
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 9: HTTP-Endpunkt der getrennten Terminfreigabe (M36)

Rolle: Web (Endpunkt). WP-05c Teil 1–8 sind abgenommen. Teil 8 hat die getrennte Freigabe (M36) als Daten- und
Fachlogik angelegt (`TerminwahlFreigabeAblaeufe.FreigebenAsync`). Dieses Paket legt **nur** den HTTP-Endpunkt
dafür an, der die vorhandene Fachlogik aufruft. **Kein** SignalR, **keine** Oberfläche/Vorlage, **keine**
Migration beim Start, **keine** Veröffentlichung im Netz.

**Vorab — genau lesen:** `src/Mys.Web/TerminwahlEndpunkte.cs` (Muster: `Map`, `SitzungFilter`, `FehlerAus`,
`FuehreAus`, `TerminwahlAblaeufeAus`); `src/Mys.Web/TerminEndpunkte.cs` (Muster: Handler mit
`BeitragAblaeufe beitragAblaeufe` als Parameter, `TerminAblaeufeAus(db, beitragAblaeufe)`, `Results.Created`);
`src/Mys.Data/TerminwahlFreigabeAblaeufe.cs` (`FreigebenAsync`, `TerminwahlFreigabeErgebnis`);
`src/Mys.Data/DependencyInjection.cs` (`BeitragAblaeufe` ist als Singleton registriert);
`tests/Mys.Tests/TerminwahlEndpunktTests.cs` (Prüfmuster: `WebApplicationFactory<Program>`, Umgebung `Testing`,
`IVersandNaht`-/`IRwiZugriff`-Ersatz, Schema-Anwendung, Anmeldung über `/konto`).

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Web/TerminwahlEndpunkte.cs` — additive Ergänzungen:
  - **Ein** neuer Anfrage-Record `TerminwahlFreigebenAnfrage` mit
    `[property: JsonPropertyName("vorschau_bestaetigt_am")] DateTimeOffset? VorschauBestaetigtAm`,
    `[property: JsonPropertyName("titel")] string? Titel`,
    `[property: JsonPropertyName("beschreibung")] string? Beschreibung`.
  - **Ein** neuer Antwort-Record `TerminwahlFreigabeAntwort` mit `terminwahl_id` (Guid), `termin_id` (Guid),
    `neu` (bool).
  - **Eine** neue Registrierung in `Map`:
    `gruppe.MapPost("/terminwahl/{terminwahlId:guid}/freigeben", FreigebenAsync).AddEndpointFilter<SitzungFilter>();`
  - **Ein** neuer Handler `FreigebenAsync(Guid terminwahlId, TerminwahlFreigebenAnfrage? anfrage, HttpContext http,
    MysDb db, BeitragAblaeufe beitragAblaeufe, CancellationToken cancellationToken)`: Sitzungskontext lesen;
    `FreigabeAblaeufeAus(db, beitragAblaeufe).FreigebenAsync(terminwahlId, kontext.Konto.KontoId,
    kontext.Konto.OrtId, anfrage?.Titel, anfrage?.Beschreibung, anfrage?.VorschauBestaetigtAm)`. Bei Fehler
    `FehlerAus(http, ergebnis.Fehler)`. Sonst bei `Neu == true` `Results.Created($"{Basis}/termine/{terminId}",
    new TerminwahlFreigabeAntwort(terminwahlId, terminId, true))`, bei `Neu == false` `Results.Ok(...)` mit
    demselben Inhalt.
  - In `FehlerAus` **einen** expliziten Zweig vor dem Standardzweig ergänzen:
    `TerminwahlAblaufFehler.Ausfall => ProblemHelfer.Fehler(http, 503, "dienst_nicht_verfuegbar",
    "Dienst nicht verfuegbar", "Der oeffentliche Termin konnte nicht angelegt werden.")`.
  - **Ein** neuer Helfer `FreigabeAblaeufeAus(MysDb db, BeitragAblaeufe beitragAblaeufe) => new(
    new TerminwahlRepository(db), new InitiativeRepository(db, new GespraechRepository(db)),
    new TerminAblaeufe(db, beitragAblaeufe, new TerminRepository(db)));`
  - Sonst unverändert.
- `docs/entscheidungen.md` — **eine** neue Entscheidung am Ende: `E-MYS-49 · HTTP-Endpunkt der getrennten
  Terminfreigabe (M36)`. **Frage:** Über welchen Endpunkt wird die getrennte Freigabe ausgelöst, welche Angaben
  gehen mit, und welche Antwortcodes entstehen? **Wahl:** `POST /api/mys/v1/terminwahl/{terminwahlId}/freigeben`
  hinter dem Sitzungsfilter; Pflichtfeld `vorschau_bestaetigt_am`, dazu optional `titel` und `beschreibung`;
  Ort aus der bestätigten Ortszugehörigkeit des angemeldeten Kontos (`kontext.Konto.OrtId`); Antwort
  `201 Created` bei `Neu=true`, `200 OK` bei idempotenter Wiederholung, jeweils mit `{terminwahl_id, termin_id,
  neu}`; Fehler wie in `FehlerAus` (offene Wahl → `409`, Nicht-Leitung → `403`, unbekannte Wahl → `404`,
  fehlende Vorschau → `400`), RWI-Ausfall → `503`. **Begründung:** E-MYS-48 legt die Trennung fest; der
  Endpunkt ruft keine neue Logik auf (V2), sondern reicht die vorhandene `FreigebenAsync` durch; 201/200
  unterscheidet neu von wiederholt. **Verworfen:** ein GET-Endpunkt; eigene Fehlercodes ohne Bezug auf
  `FehlerAus`; den Ort im Rumpf mitzugeben.
- `tests/Mys.Tests/TerminwahlFreigabeEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
  `WebApplicationFactory<Program>` (Muster `TerminwahlEndpunktTests.cs`): Schema-Anwendung, Ort/Konto/Beitrag/
  Initiative/Terminwahl über die vorhandenen Abläufe bzw. Endpunkte, RWI-Ersatz. Fälle:
  - Beispiel: Leitung, bestätigte Wahl, Vorschau gesetzt → `201`, `neu=true`, `termin_id`; der Termin ist
    öffentlich und trägt keine Namen/Stimmen; zweite Freigabe → `200`, `neu=false`, derselbe `termin_id`.
  - Gegenbeispiele: offene Wahl → `409`; Nicht-Leitung → `403`; unbekannte Wahl → `404`;
    `vorschau_bestaetigt_am` fehlt → `400`; RWI-Ausfall (RWI-Ersatz meldet Ausfall) → `503`.
  - Abgrenzung: kein SignalR; bei Wiederholung kein zweiter Termin.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Endpunkt | `POST …/freigeben` als Leitung → `201` | gleicher Aufruf ohne Sitzung → `401` |
| Vorschau | `vorschau_bestaetigt_am` gesetzt → Erfolg | leer → `400` |
| Wiederholung | zweite Freigabe → `200`, derselbe Termin | zweiter Termin → unzulässig |
| Recht | Leitung → Erfolg | Nicht-Leitung → `403` |
| Zustand | `bestaetigt` → Erfolg | `offen` → `409` |
| Ausfall | RWI ansprechbar → Erfolg | RWI-Ausfall → `503`, keine Freigabezeile |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine Änderung an `datastructure.md`,
`db/mys-schema.sql`, `uistructure.md`, `abbildung-rwi.md`, `README.md`, `docs/01-mys-schnittstelle.md`, keine
neuen Tabellen (daher **keine** Änderung an den Aufräum-Blöcken der Tests), keine Migration beim Start, keine
Veröffentlichung im Netz. Kein Eingriff in andere Endpunktdateien außer `TerminwahlEndpunkte.cs`. Nur bei echt
offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Scheitert das Sammelkommando an der Handshake-Stufe,
die Testassembly direkt ausführen (`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll -noColor`) und beide
Ausgaben melden. Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-05C-09**,
danach Stopp.
