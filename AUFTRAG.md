# Auftrag an Zoo Code

Kennung: MYS-05C-10
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 10: Ergebnis veröffentlichen (M37) — Ablauf und HTTP-Endpunkt

Rolle: Daten + Web. WP-05c Teil 1–9 sind abgenommen. Teil 1/2 haben Gründen, Beitreten, Austreten,
Abschließen und Weiterführen samt Endpunkten angelegt; `initiative.ergebnis_beitrag_id` trägt den
öffentlichen Ergebnisbeitrag. `docs/01-mys-schnittstelle.md` § 2 führt dazu bereits die Zeile
„Ergebnis veröffentlichen“: `POST /api/mys/v1/initiativen/{initiative_id}/ergebnis`, Leitung,
Ergebnistext und Vorschau-Bestätigung, `201`/`200`, öffentlicher Ergebnisbeitrag, öffentliche Karte
nach E29, idempotent (E-MYS-34, M37). Genau diesen Vorgang legt dieses Paket an: eine eigene
Ablaufklasse (Fachlogik, keine Logik im Web, V2) und **ein** HTTP-Endpunkt, der sie aufruft.

**Kein** SignalR, **keine** Oberfläche/Vorlage, **keine** neue Tabelle (daher **keine** Änderung an
den Aufräum-Blöcken der Tests), **keine** Migration beim Start, **keine** Veröffentlichung im Netz,
**keine** Änderung am RWI.

**Vorab — genau lesen:**

- `src/Mys.Data/TerminwahlFreigabeAblaeufe.cs` — das Muster: eigene Ablaufklasse mit eigenem
  Ergebnis-Record und eigenem Fehler-Enum, `IstLeitungAsync` (aktive Mitgliedschaft +
  `InitiativeRegeln.LeitungGueltig`), Pflicht-Vorschau, idempotenter Wiederholfall, kein zweiter
  Datensatz, Fehlerumdeutung des aufgerufenen Wegs.
- `src/Mys.Data/BeitragAblaeufe.cs` — `AnlegenAsync(verfasserKontoId, ortId, art, text,
  idempotenzSchluessel, cancellationToken)` ist die E29-Kette (sichern → indexieren →
  veröffentlichen) und liefert `BeitragAnlegenErgebnis(BeitragId, Neu, Veroeffentlicht, Fehler mit
  `BeitragAnlegenFehler.{Keiner,Eingabe,Konflikt,Ausfall,NichtGefunden,NichtErlaubt})`. Derselbe
  `idempotenz_schluessel` mit demselben Inhalt liefert denselben Beitrag (`Neu = false`). Siehe
  `AntwortenAsync` für „Art und Ort vom Elternteil erben“.
- `src/Mys.Core/BeitragRegeln.cs` — `IstTextGueltig` (10–2.000 Zeichen), `ZustandVeroeffentlicht`.
- `src/Mys.Data/InitiativeRepository.cs` — `LesenAsync`, `AktivesMitgliedAsync`,
  `ErgebnisBeitragSetzenAsync(initiativeId, beitragId)`.
- `src/Mys.Data/BeitragRepository.cs` — `LesenAsync(beitragId)` (liefert `BeitragEintrag` mit
  `Art`, `OrtId`, `Text`, `VerfasserKontoId`, `Zustand`, `IdempotenzSchluessel`).
- `src/Mys.Data/InitiativeEintrag.cs` — `InitiativeEintrag` (`UrsprungBeitragId`, `Zustand`,
  `ErgebnisBeitragId`, `LeitungKontoId`).
- `src/Mys.Core/InitiativeRegeln.cs` — `ZustandAktiv`, `ZustandAbgeschlossen`, `ZustandGeschlossen`,
  `LeitungGueltig`, `NimmtNeueMitgliederAn`.
- `src/Mys.Web/InitiativeEndpunkte.cs` — das Muster: `Map` mit `MapGroup(Basis)` und `no-store`,
  `AddEndpointFilter<SitzungFilter>()`, `SitzungKontextAus`, `FuehreAus`, Fehlerausgabe je Status,
  `ZustandAntwortAsync`. **Diese Datei ist die einzige zu ändernde Webdatei.**
- `src/Mys.Web/TerminEndpunkte.cs` — Muster für einen Handler mit `BeitragAblaeufe beitragAblaeufe`
  als Parameter (in `src/Mys.Data/DependencyInjection.cs` als Singleton registriert) und
  `Results.Created($"{Basis}/…", antwort)`.
- `tests/Mys.Tests/TerminwahlFreigabeEndpunktTests.cs` — das Prüfmuster: `WebApplicationFactory<Program>`,
  Umgebung `Testing`, `IVersandNaht`-/`IRwiZugriff`-Ersatz (mit `Ausfall`-Schalter), Schema-Anwendung,
  Ort/Konto/Beitrag/Initiative über die vorhandenen Abläufe oder Endpunkte, Anmeldung über `/konto`,
  Gegenproben als zusätzliche Aufrufe derselben Testmethode.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Data/InitiativeErgebnisAblaeufe.cs` — **neu**. Muster `TerminwahlFreigabeAblaeufe`:
   - `public enum InitiativeErgebnisFehler { Eingabe, NichtGefunden, Verboten, Konflikt, Ausfall }`
   - `public sealed record InitiativeErgebnisErgebnis(InitiativeErgebnisFehler? Fehler, Guid? InitiativeId, Guid? BeitragId, bool Neu)`
   - `public sealed class InitiativeErgebnisAblaeufe` mit den Abhängigkeiten `InitiativeRepository`,
     `BeitragRepository`, `BeitragAblaeufe` und **einer** öffentlichen Methode
     `ErgebnisVeroeffentlichenAsync(Guid initiativeId, Guid kontoId, string? text,
     DateTimeOffset? vorschauBestaetigtAm, string? idempotenzSchluessel,
     CancellationToken cancellationToken = default)` in dieser Reihenfolge:
     1. **Eingabe:** leere Kennungen, `vorschauBestaetigtAm is null`, leerer `idempotenzSchluessel`
        oder `!BeitragRegeln.IstTextGueltig(text)` → `Eingabe`.
     2. **Initiative lesen** → unbekannt → `NichtGefunden`.
     3. **Leitung:** `AktivesMitgliedAsync(initiativeId, kontoId)` und
        `InitiativeRegeln.LeitungGueltig(mitglied.Rolle, mitglied.GueltigBis)` → sonst `Verboten`.
     4. **Zustand:** `ZustandGeschlossen` → `Konflikt`; `ZustandAktiv` und `ZustandAbgeschlossen`
        sind erlaubt.
     5. **Ursprungsbeitrag lesen** (`UrsprungBeitragId`); fehlt er → `Konflikt`. `art` und `ortId`
        stammen **vom Ursprungsbeitrag** (die Initiative führt keinen eigenen Ort).
     6. **Höchstens ein Ergebnisbeitrag:** ist `ErgebnisBeitragId` gesetzt, den Beitrag lesen und
        mit dem angefragten `text` und `idempotenzSchluessel` vergleichen: passt beides →
        `(null, initiativeId, vorhandene BeitragId, Neu: false)`; sonst → `Konflikt`.
     7. **Anlegen über den vorhandenen Beitragsweg:**
        `await _beitraege.AnlegenAsync(kontoId, ortId, art, text, idempotenzSchluessel, cancellationToken)`.
        Fehlerumdeutung: `Eingabe`→`Eingabe`, `Konflikt`→`Konflikt`, `NichtErlaubt`→`Verboten`,
        `NichtGefunden`→`NichtGefunden`, `Ausfall`→`Ausfall`. Bei `Ausfall` **kein**
        `ErgebnisBeitragSetzenAsync` (Muster Terminfreigabe: keine Freigabezeile) — der bereits
        gesicherte Beitrag bleibt liegen, eine Wiederholung mit demselben Schlüssel holt die
        Veröffentlichung nach.
     8. **Erfolg:** `ErgebnisBeitragSetzenAsync(initiativeId, beitragId)`, dann
        `(null, initiativeId, beitragId, beitragErgebnis.Neu)`.
   - Kopfkommentar mit Verweis auf `datastructure.md` Teil 4 § 40/§ 42, M37, E-MYS-34 und E-MYS-50.
   - Kein RWI-Aufruf im eigenen Code, kein SignalR, keine Regel zweimal schreiben (V2).
2. `src/Mys.Web/InitiativeEndpunkte.cs` — additive Ergänzungen (bestehende Endpunkte, Handler und
   Hilfsmethoden unverändert lassen):
   - `using System.Text.Json.Serialization;`
   - **Ein** neuer Anfrage-Record `InitiativeErgebnisAnfrage` mit
     `[property: JsonPropertyName("text")] string? Text`,
     `[property: JsonPropertyName("vorschau_bestaetigt_am")] DateTimeOffset? VorschauBestaetigtAm`,
     `[property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel`.
   - **Ein** neuer Antwort-Record `InitiativeErgebnisAntwort` mit
     `[property: JsonPropertyName("initiative_id")] Guid InitiativeId`,
     `[property: JsonPropertyName("beitrag_id")] Guid BeitragId`,
     `[property: JsonPropertyName("neu")] bool Neu`.
   - **Eine** neue Registrierung in `Map`:
     `gruppe.MapPost("/initiativen/{initiativeId:guid}/ergebnis", ErgebnisAsync).AddEndpointFilter<SitzungFilter>();`
   - **Ein** neuer Handler `ErgebnisAsync(Guid initiativeId, InitiativeErgebnisAnfrage? anfrage,
     HttpContext http, MysDb db, BeitragAblaeufe beitragAblaeufe, CancellationToken cancellationToken)`
     in `FuehreAus`: Sitzungskontext lesen;
     `ErgebnisAblaeufeAus(db, beitragAblaeufe).ErgebnisVeroeffentlichenAsync(initiativeId,
     kontext.Konto.KontoId, anfrage?.Text, anfrage?.VorschauBestaetigtAm,
     anfrage?.IdempotenzSchluessel, cancellationToken)`. Bei Fehler den neuen Fehlerzweig nutzen;
     sonst `Results.Created($"{Basis}/beitraege/{beitragId}", antwort)` bei `Neu == true`, sonst
     `Results.Ok(antwort)` mit demselben Inhalt `{initiative_id, beitrag_id, neu}`.
   - **Ein** neuer Fehlerzweig (eigene Methode `ErgebnisFehlerAus`, damit die vorhandene
     Fehlerausgabe der anderen Vorgänge unberührt bleibt):
     `Eingabe` → 400 `"eingabe"`, `NichtGefunden` → 404 `"initiative_nicht_gefunden"`,
     `Verboten` → 403 `"kein_recht"`, `Konflikt` → 409 `"ergebnis_konflikt"`,
     `Ausfall` → 503 `"dienst_nicht_verfuegbar"` mit dem Hinweis, dass der öffentliche
     Ergebnisbeitrag nicht angelegt werden konnte (Muster `TerminwahlEndpunkte.FehlerAus`).
   - **Ein** neuer Helfer `ErgebnisAblaeufeAus(MysDb db, BeitragAblaeufe beitragAblaeufe) =>
     new(new InitiativeRepository(db, new GespraechRepository(db)),
     new BeitragRepository(db), beitragAblaeufe);`
   - Sonst unverändert; insbesondere `AbschliessenAsync`, `WeiterfuehrenAsync` und die anderen
     Endpunkte bleiben wie sie sind.
3. `docs/entscheidungen.md` — **eine** neue Entscheidung am Ende: `E-MYS-50 · Ergebnis veröffentlichen
   (M37; A10)`. **Frage:** Wie verfasst die Leitung einen öffentlichen Ergebnistext, wie hängt er an
   der Initiative, und welche Antwortcodes entstehen? **Wahl:** `POST
   /api/mys/v1/initiativen/{initiativeId}/ergebnis` hinter dem Sitzungsfilter; Pflicht sind `text`,
   `vorschau_bestaetigt_am` und `idempotenz_schluessel`; nur die Leitung; erlaubt bei `aktiv` und
   `abgeschlossen`, `geschlossen` → `409`; der Ergebnisbeitrag entsteht über den vorhandenen
   Beitragsweg (`BeitragAblaeufe.AnlegenAsync`, E29-Reihenfolge sichern → indexieren →
   veröffentlichen) und erbt **Art und Ort des Ursprungsbeitrags**; seine Kennung steht in
   `initiative.ergebnis_beitrag_id`; höchstens **ein** Ergebnisbeitrag je Initiative — Wiederholung
   mit demselben Schlüssel und Text → `200` mit derselben Kennung, anderer Schlüssel oder Text →
   `409` (spätere Textänderung läuft über `PATCH /api/mys/v1/beitraege/{beitrag_id}`); RWI-Ausfall →
   `503` und **kein** `ergebnis_beitrag_id`, eine Wiederholung holt die Veröffentlichung nach;
   Antwort `201` mit `{initiative_id, beitrag_id, neu}` bei neuer Kennung, sonst `200` mit demselben
   Inhalt. **Begründung:** M37 verlangt einen eigenen öffentlichen Ergebnistext; § 2 der
   Schnittstellendatei führt die Zeile bereits; E-MYS-34 legt fest, dass nur die Leitung und keine
   automatische Veröffentlichung interner Texte erfolgt; der vorhandene Beitragsweg statt eines
   zweiten Wegs (V2, E-MYS-42). **Verworfen:** einen eigenen Speicherort für den Ergebnistext neben
   `beitrag`; Ergebnisbeitrag ohne Vorschau-Bestätigung; mehrere Ergebnisbeiträge je Initiative;
   Erlauben bei `geschlossen`; Ableiten von Art oder Ort aus der Initiative statt aus dem
   Ursprungsbeitrag.
4. `datastructure.md` — **eine** Zeile: in § 48 (Offene Punkte Teil 4) steht `INITIATIVE-03` noch
   auf `[OFF]`, obwohl E-MYS-34 sie entschieden hat. Stand auf **`[ENT]`** setzen und den Verweis
   auf `E-MYS-34` in der Empfehlungsspalte ergänzen; der Satz am Ende von § 49, der `INITIATIVE-01
   bis INITIATIVE-03` als offen führt, wird entsprechend auf `INITIATIVE-01 und INITIATIVE-02`
   berichtigt. Sonst keine Zeile dieser Datei ändern (keine Datenänderung, keine neue Spalte).
5. `tests/Mys.Tests/InitiativeErgebnisEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
   `WebApplicationFactory<Program>` (Muster `TerminwahlFreigabeEndpunktTests.cs`): Schema-Anwendung,
   Ort/Konto/Beitrag/Initiative über die vorhandenen Abläufe bzw. Endpunkte, RWI-Ersatz. Fälle:
   - **Beispiel:** Leitung, aktive Initiative, gültiger Text + `vorschau_bestaetigt_am` +
     `idempotenz_schluessel` → `201`, `neu=true`, `beitrag_id`; der Ergebnisbeitrag ist
     `zustand = veroeffentlicht`, trägt **genau** den übergebenen Text sowie `art` und `ort_id` des
     Ursprungsbeitrags; `initiative.ergebnis_beitrag_id` ist genau diese Kennung.
   - **Wiederholung:** zweiter Aufruf mit demselben Schlüssel und Text → `200`, `neu=false`,
     dieselbe `beitrag_id`; in der Datenbank weiterhin genau zwei Beiträge (Ursprung + Ergebnis).
   - **Weiterverwenden:** danach `POST /api/mys/v1/initiativen/{initiative_id}/abschliessen` mit
     `ergebnisBeitragId` → `200`, `zustand = abgeschlossen` (der Ergebnisbeitrag ist ein eigener,
     veröffentlichter Beitrag der Leitung, E-MYS-34).
   - **Gegenbeispiele:** ohne Sitzung → `401`; einfaches Mitglied (nicht Leitung) → `403`;
     unbekannte Initiative → `404`; `vorschau_bestaetigt_am` fehlt → `400`; Text zu kurz → `400`;
     `idempotenz_schluessel` fehlt → `400`; geschlossene Initiative → `409`; zweiter Aufruf mit
     **anderem** Schlüssel oder Text → `409` und weiterhin genau ein Ergebnisbeitrag; RWI-Ausfall
     (RWI-Ersatz meldet Ausfall) → `503` und `ergebnis_beitrag_id` bleibt leer.
   - **Abgrenzung:** kein SignalR (wie in `TerminwahlFreigabeEndpunktTests`: kein Typ der
     Web-Assembly mit Namensende `Hub`).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Endpunkt | `POST …/ergebnis` als Leitung → `201` | gleicher Aufruf ohne Sitzung → `401` |
| Recht | Leitung → Erfolg | Mitglied ohne Leitung → `403` |
| Vorschau | `vorschau_bestaetigt_am` gesetzt → Erfolg | leer → `400` |
| Text und Schlüssel | gültiger Text + Schlüssel → Erfolg | Text zu kurz oder Schlüssel leer → `400` |
| Wiederholung | gleicher Schlüssel und Text → `200`, derselbe Beitrag | anderer Schlüssel oder Text → `409`, kein zweiter Ergebnisbeitrag |
| Zustand | `aktiv` → Erfolg; `abgeschlossen` → Erfolg | `geschlossen` → `409` |
| Ausfall | RWI ansprechbar → Erfolg | RWI-Ausfall → `503`, `ergebnis_beitrag_id` leer |
| Öffentlichkeit | Ergebnisbeitrag veröffentlicht, Art/Ort vom Ursprungsbeitrag | keine internen Angaben, kein zweiter Weg |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine neue Tabelle (keine Änderung an
`db/mys-schema.sql` und keine Änderung an den Aufräum-Blöcken der Tests), keine Migration beim
Start, keine Veröffentlichung im Netz, keine Änderung an `uistructure.md`, `abbildung-rwi.md`,
`README.md`, `docs/01-mys-schnittstelle.md` oder am RWI, kein Eingriff in andere Endpunktdateien
außer `InitiativeEndpunkte.cs`, keine Änderung an bestehenden Abläufen (`AbschliessenAsync`,
`WeiterfuehrenAsync`, `SchliessenAsync` bleiben unverändert), keine Git-Befehle. Nur bei echt
offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Scheitert das Sammelkommando an
der Handshake-Stufe, die Testassembly direkt ausführen
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll -noColor`) und beide Ausgaben melden.
Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-05C-10**, danach Stopp.
