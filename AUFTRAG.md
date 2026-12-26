# Auftrag an Zoo Code

Kennung: MYS-05C-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 4: Öffentlicher Ortskalender — Vorgänge anlegen, bearbeiten, absagen (M35)

Voraussetzung: WP-05c Teil 1–3 sind abgenommen. Tabelle `termin` (`datastructure.md` §29),
`TerminRegeln` (Kern) und `TerminRepository` (Daten) bestehen bereits. Dieses Paket legt die drei
HTTP-Vorgänge der M35-Zeile an: „Termin anlegen“ (`POST /api/mys/v1/termine`), „Termin bearbeiten“
(`PATCH /api/mys/v1/termine/{termin_id}`), „Termin absagen“ (`POST /api/mys/v1/termine/{termin_id}/absagen`).
**Kein** SignalR, **keine** Oberfläche, **kein** neues Tabellenfeld, **keine** Terminwahl/Gruppe,
**keine** Änderung an `datastructure.md` und `uistructure.md`.

**Vorab — genau lesen:** `README.md` M35 (`Vorgänge anlegen/bearbeiten/absagen`, Ortszeit, überlappende
Termine, nächster Beginn zuerst, Änderungen ersetzen den Eintrag, Absagen am alten Verweis sichtbar) und
M17; `datastructure.md` §29 (Felder, Tabellenregeln) und §30 (Übergang `geplant` → `bestaetigt` →
`abgesagt`/`vergangen`); `docs/01-mys-schnittstelle.md` §2, Zeilen „Termin anlegen“/„Termin
bearbeiten“/„Termin absagen“ (Aufrufer, Recht, Eingabe, Erfolg, Wiederholung, Fehler, Sichtbarkeit);
`uistructure.md` A11; `docs/entscheidungen.md` E-MYS-39, E-MYS-40 (Recht und Idempotenz beim
Beitrag), E-MYS-41 (Tabelle `termin`); die vorhandenen Muster `src/Mys.Web/HilfeEndpunkte.cs`,
`src/Mys.Web/BeitragEndpunkte.cs`, `src/Mys.Data/HilfeAblaeufe.cs`, `src/Mys.Data/BeitragAblaeufe.cs`.
§29 bleibt maßgeblich — **kein** neues Feld, **keine** parallele Tabelle.

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Data/TerminAblaeufe.cs` — **neu** (Vorbild `HilfeAblaeufe.cs`/`InitiativeAblaeufe.cs`).
  Nimmt `MysDb`, `BeitragAblaeufe` und `TerminRepository` entgegen. Drei Vorgänge, jeder ein
  Ergebnis-Record (`TerminAnlegenErgebnis`, `TerminBearbeitenErgebnis`, `TerminAbsagenErgebnis`) mit
  den nötigen Kennungen und einem Fehler-Aufzählungswert (Muster `BeitragAnlegenFehler`: `Eingabe`,
  `NichtGefunden`, `Verboten`, `Konflikt`):
  - `AnlegenAsync(kontoId, ortId, sichtbarkeit, titel, beschreibung, beginn, ende, zeitzone,
    ganztaegig, kostenlos, veranstalter, idempotenzSchluessel)` — legt **zuerst den Terminbeitrag**
    über den bestehenden `BeitragAblaeufe.AnlegenAsync`-Weg an (`art = "Termin"`, `text` =
    `beschreibung`, sonst `titel`; `idempotenz_schluessel` gehört dem Beitrag — E29 bleibt dort, kein
    neuer RWI-Aufruf), **danach** die `termin`-Zeile mit derselben `beitrag_id` über
    `TerminRepository.AnlegenAsync`. Beide Schritte in **einer** Datenbanktransaktion
    (`connection.BeginTransaction`), damit bei Abbruch kein Terminbeitrag ohne Termin bleibt.
    Regeln aus `TerminRegeln` anwenden. `ort_id` ist der Ort des Kontos (nicht frei wählbar). Das
    Ergebnis trägt `TerminId` und `BeitragId`.
  - `BearbeitenAsync(terminId, kontoId, titel, beschreibung, beginn, ende, zeitzone, ganztaegig,
    kostenlos, veranstalter, sichtbarkeit)` — nur der **Verfasser** des Terminbeitrags
    (`beitrag.verfasser_konto_id`); unbekannte/bereits widerrufene oder gelöschte Beiträge →
    `NichtGefunden` (wie E-MYS-40); fremdes Konto → `Verboten`. Setzt die Felder über
    `TerminRepository.BearbeitenAsync`. **Kein** RWI-Aufruf (die Karte trägt keinen Text, E-MYS-40).
  - `AbsagenAsync(terminId, kontoId, absageGrund)` — nur der **Verfasser**; setzt `zustand =
    abgesagt`, `abgesagt_am = jetzt`, `absage_grund` über `TerminRepository.ZustandSetzenAsync`;
    wiederholte Absage idempotent (bereits `abgesagt` → Erfolg ohne Änderung); **kein** RWI-Aufruf;
    der Eintrag bleibt lesbar (M35).
  - `BeitragAblaeufe` unverändert lassen (nur aufrufen). `TerminRepository` unverändert lassen (nur
    aufrufen); fehlt eine nötige Methode, ist sie dort zu ergänzen, nicht in einem neuen Repository.
- `src/Mys.Web/TerminEndpunkte.cs` — **neu** (Vorbild `HilfeEndpunkte.cs`): statische Klasse mit
  `Basis = "/api/mys/v1"`, `Map(IEndpointRouteBuilder)`, `CacheControl: no-store` am Gruppenfilter
  und `SitzungFilter` an allen drei Endpunkten. Endpunkte und Antwortcodes genau nach der
  Schnittstelle:
  - `POST /termine` — Recht wie beim Beitragsanlegen: `KontoRegeln.DarfSchreiben(...)` und vorhandene
    `OrtId`, sonst `403`; Erfolg `201` mit `{ termin_id, beitrag_id }`; gleicher
    `idempotenz_schluessel` + gleicher Inhalt → `200` mit demselben Termin; abweichender Inhalt →
    `409`; ungültige Eingabe (Titel, Zeitraum, Zeitzone, Sichtbarkeit, fehlender Schlüssel) → `400`;
    RWI-Ausfall wie beim Beitrag → `503` (Terminbeitrag unveröffentlicht gesichert, kein zweiter
    Termin).
  - `PATCH /termine/{termin_id}` — Verfasser; Erfolg `200` mit dem ersetzten Eintrag; fremdes Konto
    → `403`; unbekannt → `404`; ungültige Eingabe → `400`.
  - `POST /termine/{termin_id}/absagen` — Verfasser; Erfolg `200`; fremdes Konto → `403`; unbekannt
    → `404`; wiederholte Absage idempotent `200`.
  Antwort-Records als `sealed record` mit den Feldnamen der Schnittstelle. Keine Kernregeln im Web
  nachbauen (V2) — alles über `TerminAblaeufe`/`TerminRegeln`. Kein SignalR.
- `src/Mys.Web/DependencyInjection.cs` — **eine** Zeile `TerminEndpunkte.Map(endpoints);` neben den
  bestehenden Aufrufen. Sonst unverändert.
- `docs/01-mys-schnittstelle.md` — nur die drei Termin-Zeilen um den Vermerk `(bestätigt, E-MYS-43)`
  ergänzen, falls das der vorhandenen Schreibweise entspricht; **keine** neue Zeile, kein neuer
  Vorgang. Sonst unverändert.
- `docs/entscheidungen.md` — **neue** Entscheidungen am Ende, je mit Datum, Frage, Wahl, Begründung,
  verworfener Alternative:
  - `E-MYS-42 · Termin eines Ortes anlegen` — der Endpunkt legt zuerst den Terminbeitrag (Art
    „Termin“) über den bestehenden Beitragsweg an, dann die `termin`-Zeile mit dieser `beitrag_id`;
    `idempotenz_schluessel` gehört dem Beitrag; ein Feld `beitrag_id` in der Eingabe gibt es nicht.
    Verworfen: einen vorhandenen Beitrag als Eingabe verlangen (der Vorgang „Termin anlegen“ der
    Schnittstelle nennt kein `beitrag_id`); zwei getrennte Aufrufe (halb angelegter Termin bei
    Abbruch).
  - `E-MYS-43 · Recht bei Termin bearbeiten/absagen` — im öffentlichen Ortskalender (M35) ist der
    **Verfasser** berechtigt; „Leitung“ gehört zur Gruppenterminwahl (M36), deren Tabellen noch
    fehlen. Verworfen: eine Leitung über eine Gruppe herleiten (der Ortskalender hat keine Gruppe);
    die Ortszugehörigkeit verlangen (blockierte die Berichtigung, vgl. E-MYS-40).
  - `E-MYS-44 · Kein Lesen in diesem Paket` — die öffentliche Tagesliste (A11) bekommt **keine**
    eigene GET-Zeile in diesem Paket; sie folgt mit dem Lese- und Suchpaket. Verworfen: jetzt eine
    GET-Zeile erfinden (kein Vorgang der M35-Zeile).
- `tests/Mys.Tests/TerminEndpunktTests.cs` — **neu** (Vorbild `InitiativeEndpunktTests.cs`:
  `WebApplicationFactory<Program>` gegen die Prüfdatenbank, Konto anlegen/bestätigen/anmelden, Ort
  anlegen). Jeder Fall der Abnahmetabelle als Beispiel **und** Gegenbeispiel.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Anlegen | gültige Sitzung + bestätigte Ortszugehörigkeit, gültige Felder → `201` mit `termin_id`/`beitrag_id`; beide Zeilen lesbar, `sichtbarkeit = oeffentlich` | Konto ohne bestätigte Ortszugehörigkeit → `403` |
| Idempotenz | gleicher `idempotenz_schluessel` + gleicher Inhalt → `200`, derselbe Termin, kein zweiter | gleicher Schlüssel, abweichender Inhalt → `409` |
| Eingabe | `ende > beginn`, gültige Zeitzone → `201` | `ende = beginn` oder Zeitzone `Mars/Base` → `400` |
| Bearbeiten | Verfasser ändert Titel und Zeiten → `200`, Felder ersetzt, `zuletzt_geaendert_am` neuer | fremdes Konto → `403`; unbekannte `termin_id` → `404` |
| Absagen | Verfasser → `200`; `zustand = abgesagt`, `abgesagt_am` gesetzt, Grund lesbar | fremdes Konto → `403`; unbekannte `termin_id` → `404` |
| Absage sichtbar (M35) | nach der Absage liefert `LesenAsync` den Eintrag samt `absage_grund` | — |
| Wiederholung | zweite Absage → `200`, keine zweite Wirkung | — |

**Ausgeschlossen:** keine GET-Zeile, kein SignalR/Hintergrunddienst, keine Terminwahl (`terminwahl`,
`thema`), keine Änderung an `README.md`, `uistructure.md`, `abbildung-rwi.md`, `datastructure.md`,
`src/Mys.Core`, `db/mys-schema.sql` und den bestehenden Testdateien. Nur bei einer echt offenen
fachlichen Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Ausgelassene Tests getrennt
melden. Bericht in `BERICHT.md` mit Kennung **MYS-05C-04**, danach Stopp.
