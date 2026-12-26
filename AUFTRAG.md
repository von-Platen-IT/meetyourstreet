# Auftrag an Zoo Code

Kennung: MYS-05C-08
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 8: Datenhaltung und Fachlogik der getrennten Terminfreigabe (M36)

Rolle: Datenhaltung und Kern. WP-05c Teil 1–7 sind abgenommen. Teil 6/7 haben die interne Terminwahl
vollständig angelegt (Datenhaltung, Kernregeln, Abläufe, HTTP-Endpunkte). Dieses Paket legt **nur** die
getrennte Freigabe (M36) als Daten- und Fachlogik an: aus einer **bestätigten** Terminwahl entsteht
**ein** öffentlicher `termin`, festgehalten in `termin_freigabe` samt Vorschau-Bestätigung.
**Kein** HTTP-Endpunkt, **kein** SignalR, **keine** Oberfläche, **keine** Migration beim Start,
**keine** Veröffentlichung im Netz. Der Endpunkt folgt in Teil 9.

**Vorab — genau lesen:** `datastructure.md` § 42 (maßgeblich, **keine** Änderung) und § 29;
`src/Mys.Data/TerminwahlEintrag.cs` (`TerminwahlFreigabeEintrag`); `src/Mys.Data/TerminwahlRepository.cs`
(Muster `WahlAnlegenAsync`, `VorschlagAnlegenAsync`, `BestaetigenAsync`); `src/Mys.Core/TerminwahlRegeln.cs`;
`src/Mys.Data/TerminwahlAblaeufe.cs` (Muster `BestaetigenAsync`, `IstLeitungAsync`, Ergebnistypen);
`src/Mys.Data/TerminAblaeufe.cs` (`AnlegenAsync`, `TerminAnlegenErgebnis`, `TerminAblaufFehler`);
`src/Mys.Data/InitiativeRepository.cs` (`LesenAsync`, `AktivesMitgliedAsync`); `src/Mys.Data/BeitragRepository.cs`
(`LesenAsync`); `tests/Mys.Tests/TerminwahlAblaeufeTests.cs` (Prüfmuster: Schema-Anwendung, DROP-Liste,
Ort/Konto/Beitrag/Initiative über die vorhandenen Abläufe).

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Core/TerminwahlRegeln.cs` — **eine** neue Methode:
  `public static bool KannFreigeben(string? zustand) => zustand == ZustandBestaetigt;`
  (Nur eine bestätigte Wahl darf freigegeben werden; `offen` und `verworfen` nie.) Sonst unverändert.
- `src/Mys.Data/TerminwahlAblaeufe.cs` — **nur** das Enum `TerminwahlAblaufFehler` um **einen** Wert
  `Ausfall` erweitern (additiv), damit die Freigabe einen RWI-Ausfall aus dem Terminweg melden kann.
  Sonst unverändert; die vorhandenen `switch`-Ausdrücke in `TerminwahlEndpunkte.cs` fangen den neuen
  Wert über ihren Standardzweig ab (keine Änderung dort nötig).
- `src/Mys.Data/TerminwahlRepository.cs` — **drei** neue Methoden (SQL auf `termin_freigabe`,
  Namenszuordnung wie vorhanden):
  - `public async Task<Guid> FreigabeAnlegenAsync(TerminwahlFreigabeEintrag eintrag)` — INSERT in
    `termin_freigabe` (`freigabe_id, terminwahl_id, termin_id, freigegeben_am,
    freigegeben_von_konto_id, vorschau_bestaetigt_am`); bei bereits vorhandenem `termin_id` (Unique)
    wird nicht eingefügt, sondern die vorhandene Zeile zurückgegeben (`ON CONFLICT (termin_id)
    DO NOTHING` plus Nachlesen) — der Vorgang bleibt idempotent.
  - `public async Task<TerminwahlFreigabeEintrag?> FreigabeZurWahlAsync(Guid terminwahlId)` — erste
    Freigabe zur Wahl (nach `freigegeben_am`).
  - `public async Task<TerminwahlFreigabeEintrag?> FreigabeZurTerminAsync(Guid terminId)`.
  Sonst unverändert.
- `src/Mys.Data/TerminwahlFreigabeAblaeufe.cs` — **neu**. `public sealed class TerminwahlFreigabeAblaeufe`.
  - Ergebnistyp: `public sealed record TerminwahlFreigabeErgebnis(TerminwahlAblaufFehler? Fehler,
    Guid? TerminwahlId, Guid? TerminId, bool Neu);`
  - Konstruktor: `TerminwahlFreigabeAblaeufe(TerminwahlRepository terminwahlen,
    InitiativeRepository initiativen, TerminAblaeufe termine)`.
  - `public async Task<TerminwahlFreigabeErgebnis> FreigebenAsync(Guid terminwahlId, Guid kontoId,
    Guid ortId, string? titel, string? beschreibung, DateTimeOffset? vorschauBestaetigtAm)`:
    1. `Eingabe`, wenn `terminwahlId`, `kontoId` oder `ortId` leer ist oder `vorschauBestaetigtAm`
       leer/`null` ist.
    2. Wahl lesen → fehlt: `NichtGefunden`.
    3. Nur die Leitung der Initiative (`AktivesMitgliedAsync` + `InitiativeRegeln.LeitungGueltig`);
       sonst `Verboten`.
    4. `TerminwahlRegeln.KannFreigeben(wahl.Zustand)` sonst `Konflikt`.
    5. Gewählten Vorschlag lesen (`wahl.GewaehlterVorschlagId`); fehlt oder gehört zu einer anderen
       Wahl → `Konflikt`.
    6. Bereits vorhandene Freigabe (`FreigabeZurWahlAsync`): **idempotent** denselben `termin_id`
       liefern (`Neu=false`), **kein** zweiter Termin.
    7. Öffentlichen Termin über `TerminAblaeufe.AnlegenAsync` anlegen: `kontoId`, `ortId`,
       `sichtbarkeit = TerminRegeln.SichtbarkeitOeffentlich`, `titel`/`beschreibung` (nur öffentliche
       Angaben — **keine** Namen, Stimmen oder internen Texte), `beginn = vorschlag.BeginnAm`,
       `ende = vorschlag.EndeAm`, `zeitzone = vorschlag.Zeitzone`, `ganztaegig = false`,
       `kostenlos = null`, `veranstalter = null`,
       `idempotenzSchluessel = "terminwahl-freigabe:" + terminwahlId`.
       `TerminAblaufFehler` abbilden: `Eingabe/Verboten/NichtGefunden/Konflikt` → gleichnamiger
       `TerminwahlAblaufFehler`, `Ausfall` → `TerminwahlAblaufFehler.Ausfall`; bei `Keiner` weiter.
    8. `termin_freigabe` anlegen: `FreigegebenAm = DateTimeOffset.UtcNow`,
       `FreigegebenVonKontoId = kontoId`, `VorschauBestaetigtAm = vorschauBestaetigtAm.Value`.
    9. Ergebnis `(null, terminwahlId, terminId, Neu)`.
  - **Kein** RWI-Aufruf in dieser Klasse, **kein** SignalR. Der öffentliche Termin läuft ausschließlich
    über den vorhandenen Termin-/Beitragsweg (§ 29); die Karte folgt dort (E29), nicht hier.
- `docs/entscheidungen.md` — **eine** neue Entscheidung am Ende:
  `E-MYS-48 · Getrennte Terminfreigabe: aus einer bestätigten Terminwahl wird ein öffentlicher Termin (M36)`.
  **Frage:** Wie entsteht aus einer bestätigten Terminwahl ein öffentlicher Termin, wer darf freigeben,
  und wie bleibt die Freigabe von internen Angaben getrennt?
  **Wahl:** Nur die Leitung gibt frei, und nur bei `zustand = bestaetigt`. Die Freigabe legt **einen**
  öffentlichen `termin` über den vorhandenen `TerminAblaeufe.AnlegenAsync` an (Sichtbarkeit `oeffentlich`,
  Beginn/Ende/Zeitzone aus dem gewählten Vorschlag, Ort = bestätigte Ortszugehörigkeit des Kontos) und
  hält ihn in `termin_freigabe` fest (`vorschau_bestaetigt_am`, `freigegeben_von_konto_id`). Eine
  gesonderte Vorschau-Bestätigung ist Pflicht (`vorschau_bestaetigt_am` leer → `Eingabe`). Eine
  Terminwahl wird höchstens einmal freigegeben (erste Freigabe gewinnt; Wiederholung liefert denselben
  Termin). Namen, Stimmen und interne Texte gelangen nicht in den Termin.
  **Begründung:** M36 („Die Leitung bestätigt einen Termin, zunächst intern. Eine Veröffentlichung
  erfordert eine gesonderte Vorschau und Bestätigung ohne Namen oder Stimmen“), § 42 (`termin_freigabe`
  mit `vorschau_bestaetigt_am`), § 29 (`termin.beitrag_id` verlangt den Beitragsweg). Ein zweiter Weg
  würde Sichtbarkeit und Karte auseinanderlaufen lassen (E-MYS-42).
  **Verworfen:** Freigabe ohne Vorschau-Bestätigung; Freigabe bei offener oder verworfener Wahl; mehrere
  Termine je Wahl; einen zweiten Anlegeweg neben `TerminAblaeufe` (verletzt E29/E-MYS-42); den Ort aus
  der Initiative statt aus der bestätigten Ortszugehörigkeit ableiten (weicht von E-MYS-42 ab).
- `tests/Mys.Tests/TerminwahlFreigabeTests.cs` — **neu**, echter Datenlauf (Muster
  `TerminwahlAblaeufeTests.cs`: `MYS_TEST_CONNECTION`, Schema-Anwendung, DROP-Liste, Ort/Konto/Beitrag/
  Initiative über die vorhandenen Abläufe). `TerminwahlFreigabeAblaeufe` mit `TerminAblaeufe` bauen;
  `BeitragAblaeufe` mit **`null`-RWI**
  (`new BeitragAblaeufe(new BeitragRepository(db), new OrtRepository(db), null, null)`) und
  `new TerminAblaeufe(db, beitragAblaeufe, new TerminRepository(db))`. Fälle:
  - Beispiel: Leitung, zwei Vorschläge, bestätigen, dann freigeben → kein Fehler, `Neu=true`, Termin
    über `TerminRepository.LesenAsync` lesbar, `termin_freigabe` vorhanden, Zeitraum = gewählter
    Vorschlag, `vorschau_bestaetigt_am` gesetzt.
  - Gegenbeispiel: offene Wahl → `Konflikt`; Nicht-Leitung → `Verboten`; unbekannte Wahl →
    `NichtGefunden`; `vorschauBestaetigtAm` fehlt → `Eingabe`; zweite Freigabe → `Neu=false`, **derselbe**
    `termin_id`, keine zweite Freigabezeile; der Termin trägt keinen internen Text (nur Titel/Beschreibung).
  - Abgrenzung: kein RWI-Aufruf (der Aufbau verwendet `null` statt `IRwiZugriff`).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Freigabe | Leitung, `bestaetigt`, Vorschau bestätigt → Termin, `termin_freigabe` | offene Wahl → `409`; Nicht-Leitung → `403` |
| Vorschau | `vorschau_bestaetigt_am` gesetzt → Erfolg | leer → `400` |
| Wiederholung | zweite Freigabe → derselbe Termin, `Neu=false` | zweiter Termin oder zweite Freigabezeile → unzulässig |
| Trennung | Termin ohne Namen/Stimmen, nur Titel/Zeitraum | interner Text oder Stimme im Termin → unzulässig |
| Ort/Zeitraum | Ort = bestätigte Ortszugehörigkeit, Zeit = gewählter Vorschlag | fremder Zeitraum/Ort → unzulässig |
| Fehlerbild | unbekannte Wahl → `404`; Vorschau fehlt → `400` | alle Fehler auf einen Code → unzulässig |
| Abgrenzung | kein RWI-Aufruf | Endpunkt/SignalR nicht enthalten (Teil 9) |

**Ausgeschlossen:** kein HTTP-Endpunkt, kein SignalR, kein Hintergrunddienst/Timer, keine Migration beim
Start, keine Oberfläche/Vorlage, keine Änderung an `datastructure.md`, `db/mys-schema.sql`,
`uistructure.md`, `abbildung-rwi.md`, `README.md`, `docs/01-mys-schnittstelle.md`, an bestehenden Dateien
in `src/Mys.Core`/`src/Mys.Data` (außer den oben genannten Ergänzungen), an `src/Mys.Web/*`, keine neuen
Tabellen (daher **keine** Änderung an den Aufräum-Blöcken der Tests), keine Veröffentlichung/Freigabe im
Netz. Nur bei einer echt offenen fachlichen Frage selbst entscheiden und in `docs/entscheidungen.md`
protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Ausgelassene Tests getrennt melden.
Bericht in `BERICHT.md` mit Kennung **MYS-05C-08**, danach Stopp.
