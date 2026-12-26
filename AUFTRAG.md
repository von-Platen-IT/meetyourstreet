# Auftrag an Zoo Code

Kennung: MYS-05C-07
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 7: HTTP-Endpunkte der internen Terminwahl (M36)

Rolle: Schnittstelle (`docs/01-mys-schnittstelle.md`) und Web (Endpunkte). WP-05c Teil 1–6 sind
abgenommen. Teil 6 hat Datenhaltung, Kernregeln und Abläufe der internen Terminwahl angelegt
(`TerminwahlRegeln`, `TerminwahlEintrag`, `TerminwahlRepository`, `TerminwahlAblaeufe`). Dieses Paket
legt **nur die HTTP-Endpunkte** der Terminwahl an: Vorschläge, Stimme, bestätigen, verwerfen und Lesen
(A10, M36). **Kein** RWI-Aufruf, **kein** SignalR, **keine** Oberfläche (Vorlagen/Skripte), **keine**
Migration beim Start, **keine** Veröffentlichung/Freigabe eines öffentlichen Termins. Die Freigabe
(`POST /api/mys/v1/termine/{termin_id}/veroeffentlichen`) und die Frage, wie aus einer bestätigten
Terminwahl ein interner `termin` entsteht, folgen in **Teil 8** — der `termin` verlangt nach § 29 eine
eindeutige `beitrag_id`, das berührt den Beitragsweg (E-MYS-42) und gehört in ein eigenes Paket.

**Vorab — genau lesen:** `docs/01-mys-schnittstelle.md` die drei Zeilen „Terminwahl: Stimme",
„Terminwahl: bestätigen" (Pfade beibehalten); `src/Mys.Data/TerminwahlAblaeufe.cs` (Ergebnistypen
`TerminwahlAblaufFehler`, `TerminwahlAblaufErgebnis`, `TerminwahlSummenErgebnis`,
`TerminwahlLesenErgebnis` und die Methoden); `src/Mys.Web/InitiativeEndpunkte.cs` und
`src/Mys.Web/TerminEndpunkte.cs` (Muster: `MapGroup(Basis)`, `no-store`-Filter, `SitzungFilter`,
`SitzungKontextAus`, `FuehreAus`, `ProblemHelfer.Fehler`); `src/Mys.Web/DependencyInjection.cs`
(`MapMysApi`); `README.md` M36 und A10 (§ 6.2); `datastructure.md` § 42 (maßgeblich für Feldnamen —
hier **keine** Änderung).

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Web/TerminwahlEndpunkte.cs` — **neu**, Muster `InitiativeEndpunkte.cs`.
  `public static class TerminwahlEndpunkte`, `public const string Basis = "/api/mys/v1"`.
  `Map(IEndpointRouteBuilder)`: `MapGroup(Basis)` mit demselben `no-store`-Filter; **fünf** Endpunkte,
  **alle** mit `.AddEndpointFilter<SitzungFilter>()`:
  - `POST /api/mys/v1/initiativen/{initiativeId:guid}/terminwahl/vorschlaege` → Leitung.
  - `PUT /api/mys/v1/terminwahl/{terminwahlId:guid}/stimmen/{vorschlagId:guid}` → aktives Mitglied.
  - `POST /api/mys/v1/terminwahl/{terminwahlId:guid}/bestaetigen` → Leitung.
  - `POST /api/mys/v1/terminwahl/{terminwahlId:guid}/verwerfen` → Leitung.
  - `GET /api/mys/v1/terminwahl/{terminwahlId:guid}` → aktives Mitglied.
  Anfrage-/Antwort-Records als `sealed record`, jedes Feld mit `[property: JsonPropertyName("...")]`
  in snake_case (wie in `TerminEndpunkte.cs`):
  - `TerminwahlVorschlaegeAnfrage(IReadOnlyList<TerminwahlVorschlagAnfrage>? Vorschlaege)`;
    `TerminwahlVorschlagAnfrage(DateTimeOffset? BeginnAm, DateTimeOffset? EndeAm, string? Zeitzone)`.
  - `TerminwahlStimmeAnfrage(string? Stimme)`.
  - `TerminwahlBestaetigenAnfrage(Guid? GewaehlterVorschlagId)`.
  - `TerminwahlAntwort(Guid TerminwahlId)` (Vorschläge und Stimme).
  - `TerminwahlZustandAntwort(Guid TerminwahlId, string Zustand, DateTimeOffset? BestaetigtAm, Guid? GewaehlterVorschlagId)` (bestätigen und verwerfen).
  - `TerminwahlLesenAntwort(Guid TerminwahlId, Guid InitiativeId, string Zustand, DateTimeOffset ErstelltAm, DateTimeOffset? BestaetigtAm, Guid? GewaehlterVorschlagId, IReadOnlyList<TerminwahlVorschlagAntwort> Vorschlaege, IReadOnlyList<TerminwahlSummeAntwort> Summen)`;
    `TerminwahlVorschlagAntwort(Guid VorschlagId, DateTimeOffset BeginnAm, DateTimeOffset EndeAm, string Zeitzone)`;
    `TerminwahlSummeAntwort(Guid VorschlagId, int Ja, int Nein)`.
  Ablauf: jede Methode liest `SitzungKontextAus(http)` und ruft **nur** den passenden Ablauf auf
  (keine Kernregel im Web nachbauen, V2). Eine private Hilfsmethode bildet die Ablauffehler zentral ab:
  `Eingabe` → `400` (`type` „eingabe"); `NichtGefunden` → `404`; `Verboten` → `403`; `Konflikt` → `409`
  (je `ProblemHelfer.Fehler` mit kurzem Satz in einfacher Sprache). Erfolg:
  - Vorschläge → `200` mit `TerminwahlAntwort` (eine vorhandene offene Wahl wird weiterverwendet — **kein** `201`).
  - Stimme → `200` mit `TerminwahlAntwort`.
  - bestätigen → `200` mit `TerminwahlZustandAntwort` („bestaetigt").
  - verwerfen → `200` mit `TerminwahlZustandAntwort` („verworfen").
  - lesen → `200` mit `TerminwahlLesenAntwort`.
  Private Regel: `TerminwahlAblaeufeAus(MysDb db) => new(new TerminwahlRepository(db), new InitiativeRepository(db));`.
  **Kein** SignalR, **kein** RWI-Aufruf.
- `src/Mys.Web/DependencyInjection.cs` — **eine** Zeile in `MapMysApi` nach `TerminEndpunkte.Map(endpoints);`:
  `TerminwahlEndpunkte.Map(endpoints);`. Sonst unverändert.
- `docs/01-mys-schnittstelle.md` — **drei** neue Zeilen in der Vorgangstabelle nach „Terminwahl: bestätigen",
  im vorhandenen Spaltenformat, als Vorschlag gekennzeichnet:
  - „Terminwahl: Vorschläge" — `POST /api/mys/v1/initiativen/{initiative_id}/terminwahl/vorschlaege` |
    Leitung | nur Leitung | zwei oder mehr Vorschläge (Beginn, Ende, Zeitzone) | `200`; Wahl `offen`,
    Vorschläge angelegt | erneuter Aufruf nutzt die offene Wahl | `400`, `401`, `403`, `404` | intern | `poll`.
  - „Terminwahl: verwerfen" — `POST /api/mys/v1/terminwahl/{terminwahl_id}/verwerfen` | Leitung |
    nur Leitung | — | `200`; `zustand = verworfen` | wiederholtes Verwerfen idempotent |
    `400`, `401`, `403`, `404`, `409` | intern | `poll`.
  - „Terminwahl: lesen" — `GET /api/mys/v1/terminwahl/{terminwahl_id}` | Mitglied | nur Mitglieder der
    Initiative | — | `200`; Wahl, Vorschläge, interne Summen | wiederholbar | `401`, `403`, `404` |
    Summen nur für die Gruppe | `poll`.
  Dazu **ein** Satz unter der Tabelle, dass diese drei Zeilen aus E-MYS-47 stammen.
- `docs/entscheidungen.md` — **eine** neue Entscheidung am Ende:
  `E-MYS-47 · HTTP-Endpunkte der internen Terminwahl (M36; A10)`.
  **Frage:** Welche HTTP-Endpunkte bekommt die interne Terminwahl, wer ruft sie auf, und wie werden die
  Ablauffehler auf Antwortcodes abgebildet?
  **Wahl:** Fünf Endpunkte in `src/Mys.Web/TerminwahlEndpunkte.cs` (Vorschläge
  `POST /initiativen/{id}/terminwahl/vorschlaege` = Leitung; Stimme
  `PUT /terminwahl/{id}/stimmen/{vorschlag_id}` = aktives Mitglied; bestätigen
  `POST /terminwahl/{id}/bestaetigen` = Leitung; verwerfen `POST /terminwahl/{id}/verwerfen` = Leitung;
  lesen `GET /terminwahl/{id}` = aktives Mitglied). Fehler: Eingabe→`400`, NichtGefunden→`404`,
  Verboten→`403`, Konflikt→`409`. Vorschläge liefern `200` (die offene Wahl wird weiterverwendet).
  Rechte und Fachregeln bleiben in den Abläufen; das Web ruft sie nur auf.
  **Begründung:** Die Schnittstellentabelle nennt Stimme und bestätigen; ohne Vorschlags-Endpunkt kann
  per Schnittstelle keine Wahl entstehen, ohne Lese-Endpunkt die Gruppe ihre Vorschläge und Summen nicht
  sehen (M36 „Nur die Gruppe sieht die Summen"); die zwei zusätzlichen Zeilen schließen diese Lücke.
  Die Abbildung folgt den vorhandenen Endpunktmustern (`InitiativeEndpunkte`, `TerminEndpunkte`).
  **Verworfen:** Vorschläge in den Bestätigungs-Endpunkt zu legen (vermischt zwei Rechte und zwei
  Vorgänge); Vorschläge erst beim ersten Stimmen anzulegen (kein Vorschlag ohne Leitung); alle
  Ablauffehler auf `400` zu ziehen (verliert `403`/`404`/`409`).
- `tests/Mys.Tests/TerminwahlEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
  `WebApplicationFactory<Program>` und die Prüfdatenbank (Muster `TerminEndpunktTests.cs`: je Rolle ein
  angemeldetes Konto/Sitzung anlegen, `TestVersandNaht`/`TestRwiZugriff` ersetzen). Fälle (Beispiel und
  Gegenbeispiel aus Teil 6, über HTTP):
  - Vorschläge: Leitung, zwei gültige Vorschläge → `200`, Wahl `offen`; nur ein Vorschlag → `400`;
    Mitglied/ohne Sitzung → `403`/`401`.
  - Stimme: aktives Mitglied `ja` → `200`; Nicht-Mitglied → `403`; Vorschlag einer fremden Wahl → `400`;
    ungültige Stimme → `400`; zweite Stimme überschreibt.
  - bestätigen: Leitung → `200`, `zustand = bestaetigt`; fremder Vorschlag → `400`; anderer Vorschlag
    nach bestätigt → `409`; Nicht-Leitung → `403`.
  - verwerfen: Leitung → `200`, `zustand = verworfen`; Stimme danach → `400`.
  - lesen: Mitglied erhält Vorschläge und Summen; Nicht-Mitglied → `403`; unbekannte Kennung → `404`.
  - Abgrenzung: `TestRwiZugriff` wird nicht aufgerufen (Zähler bleibt leer).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Vorschläge | Leitung, zwei gültige Vorschläge → `200`, Wahl `offen` | ein Vorschlag → `400`; kein Recht → `403` |
| Stimme | aktives Mitglied `ja` → `200` | Nicht-Mitglied → `403`; fremde Wahl → `400` |
| bestätigen | Leitung → `200`, `bestaetigt` | fremd → `400`; anderer nach bestätigt → `409` |
| verwerfen | Leitung → `200`, `verworfen` | Stimme danach → `400` |
| lesen | Mitglied → `200` mit Vorschlägen und Summen | Nicht-Mitglied → `403` |
| Fehlerbild | ungültige Kennung → `404`; ungültige Eingabe → `400` | alle Fehler auf einen Code → unzulässig |
| Abgrenzung | kein RWI-Aufruf, kein SignalR, keine Oberfläche | Freigabe/Veröffentlichung nicht enthalten (Teil 8) |

**Ausgeschlossen:** kein RWI-Aufruf, kein SignalR, kein Hintergrunddienst/Timer, keine Migration beim
Start, keine Oberfläche/Vorlagen, keine Änderung an `datastructure.md`, `db/mys-schema.sql`,
`uistructure.md`, `abbildung-rwi.md`, `README.md`, an bestehenden Dateien in `src/Mys.Core`/`src/Mys.Data`,
an `src/Mys.Web/*Endpunkte.cs` außer der einen Zeile in `DependencyInjection.cs`, keine neuen Tabellen
(daher **keine** Änderung an den Aufräum-Blöcken in `tests/Mys.Tests/*.cs`), keine
Freigabe/Veröffentlichung. Nur bei einer echt offenen fachlichen Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Ausgelassene Tests getrennt melden.
Bericht in `BERICHT.md` mit Kennung **MYS-05C-07**, danach Stopp.
