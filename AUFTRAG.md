# Auftrag an Zoo Code

Kennung: MYS-05C-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 3: Termine — Datenhaltung und Kernregeln (M35)

Rolle: Datenhaltung (V0) und Kern. WP-05c Teil 1–2 (Initiative: gründen, beitreten, austreten,
abschließen, weiterführen) sind abgenommen. Dieses Paket legt den **öffentlichen Ortskalender** an
der Datenhaltung an: die Tabelle `termin` nach `datastructure.md` §29, dazu Kernregeln und Zugriff.
**Kein** HTTP-Endpunkt, **kein** RWI-Aufruf, **kein** SignalR, **keine** Oberfläche, **keine**
Migration beim Start. Der öffentliche Termin-Endpunkt folgt in Teil 4.

**Vorab — genau lesen:** `datastructure.md` §29 (Tabelle `termin`, Feld für Feld), §30 (Übergang
Termin: `geplant` → `bestaetigt` → `abgesagt` oder `vergangen`), §31 (Suchweg „Termine eines Ortes“,
Sortierung `beginn_am` aufsteigend, dann `termin_id`), §33 Beispiel 5 (Zeitzone) und Gegenbeispiel 6
(Absage); `docs/01-mys-schnittstelle.md` Zeilen „Termin anlegen“/„Termin bearbeiten“/„Termin absagen“;
`uistructure.md` A11. §29 ist maßgeblich — **kein** neues Feld, **keine** parallele Tabelle erfinden.
Die Tabelle `terminwahl` (M36, §42) und `thema` (§27) gehören **nicht** zu diesem Paket.

**Erlaubte Änderungen (nur diese Dateien):**

- `db/mys-schema.sql` — **neue Tabelle `termin`** genau nach §29, im Stil der bestehenden Tabellen vor
  `COMMIT;` angehängt:
  `termin_id uuid PRIMARY KEY DEFAULT uuidv7()`;
  `beitrag_id uuid NOT NULL UNIQUE REFERENCES beitrag (beitrag_id)`;
  `ort_id uuid NOT NULL REFERENCES ort (ort_id)`; `titel text NOT NULL CHECK (char_length(titel) > 0)`;
  `beschreibung text`; `beginn_am timestamptz NOT NULL`; `ende_am timestamptz NOT NULL`;
  `zeitzone text NOT NULL`; `ganztaegig boolean NOT NULL`; `kostenlos boolean`; `veranstalter text`;
  `sichtbarkeit text NOT NULL CHECK (sichtbarkeit IN ('intern', 'oeffentlich'))`;
  `zustand text NOT NULL CHECK (zustand IN ('geplant', 'bestaetigt', 'abgesagt', 'vergangen'))`;
  `abgesagt_am timestamptz`; `absage_grund text`; `erstellt_am timestamptz NOT NULL`;
  `zuletzt_geaendert_am timestamptz NOT NULL`;
  Tabellenregeln: `CHECK (ende_am > beginn_am)` und
  `CHECK (zustand <> 'abgesagt' OR abgesagt_am IS NOT NULL)`.
  Suchweg-Index: `CREATE INDEX ix_termin_ort ON termin (ort_id, sichtbarkeit, beginn_am, termin_id);`
  **Keine** andere Tabelle ändern. Die Datei ist zugleich die eingebettete Testressource — der neue
  Test zieht sie automatisch mit; seinen Aufräum-Block (`DROP … CASCADE`) entsprechend ergänzen.
- `datastructure.md` — §29 um **einen** Einzeiler ergänzen: Tabelle am 26.12.2026 in
  `db/mys-schema.sql` umgesetzt, `[ENT]` (E-MYS-41). Sonst unverändert (nur Datenhaltung schreibt hier).
- `docs/entscheidungen.md` — **eine** neue Entscheidung am Ende: `E-MYS-41 · Öffentlicher Ortskalender
  (M35)`, Wahl = §29 wie beschrieben umgesetzt, kurze Begründung, verworfene Alternative (eigene
  Kalendertabelle ohne `beitrag_id`-Bezug). Sonst unverändert.
- `src/Mys.Core/TerminRegeln.cs` — **neu** (Vorbild `HilfeRegeln.cs`/`InitiativeRegeln.cs`): Konstanten
  `SichtbarkeitIntern`/`SichtbarkeitOeffentlich`, `ZustandGeplant`/`ZustandBestaetigt`/`ZustandAbgesagt`
  /`ZustandVergangen`; `IstTitelGueltig(string?)` (nach Trim 1–200 Zeichen);
  `IstZeitraumGueltig(beginn, ende)` (`ende > beginn`); `IstZeitzoneGueltig(string?)` (nicht leer und
  über `TimeZoneInfo.FindSystemTimeZoneById` als IANA-Zeitzone gültig, sonst `false` ohne Ausnahme);
  `IstSichtbarkeitGueltig(string?)`. Reine Regeln, **keine** Datenbank (V2).
- `src/Mys.Data/TerminRepository.cs` — **neu** (Vorbild `InitiativeRepository.cs`, benannte Parameter):
  Record `TerminEintrag`;
  `Task<Guid> AnlegenAsync(TerminEintrag eintrag)`;
  `Task<TerminEintrag?> LesenAsync(Guid terminId)`;
  `Task<IReadOnlyList<TerminEintrag>> ListeOeffentlicherAsync(Guid ortId, DateTimeOffset vonUtc, DateTimeOffset bisUtc)`
  (überlappend: `beginn_am < bisUtc AND ende_am > vonUtc`, `sichtbarkeit = 'oeffentlich'`, Sortierung
  `beginn_am` aufsteigend, dann `termin_id` aufsteigend);
  `Task<bool> ZustandSetzenAsync(Guid terminId, string zustand, DateTimeOffset? abgesagtAm, string? absageGrund)`;
  `Task<bool> BearbeitenAsync(Guid terminId, … fachliche Felder …)` mit `zuletzt_geaendert_am` =
  `DateTimeOffset.UtcNow`. Bestehende Repositories unverändert.
- `tests/Mys.Tests/TerminDatenhaltungTests.cs` — **neu**, echter Prüfdatenbank-Lauf wie
  `ZusageTests.cs`/`InitiativeTests.cs` (eigene Prüfdatenbank, kein `WebApplicationFactory` nötig).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Anlegen/Lesen | Termin mit Titel, `beginn_am`/`ende_am` UTC, `zeitzone` `Europe/Berlin`, `sichtbarkeit = oeffentlich` angelegt → gelesen gleich | unbekannte `termin_id` → `null` |
| Zeitraum | Termin überlappt das Fenster (`beginn < bis` und `ende > von`) → in `ListeOeffentlicherAsync` | Termin ganz außerhalb → nicht enthalten |
| Sichtbarkeit | `oeffentlich` erscheint in der Liste | `intern` erscheint nicht |
| Sortierung | zwei Termine → nach `beginn_am` aufsteigend | gleicher Beginn → nach `termin_id` |
| Absage | `ZustandSetzenAsync(abgesagt)` → `zustand = abgesagt`, `abgesagt_am` gesetzt, Eintrag bleibt lesbar (M35) | `absage_grund` bleibt sichtbar am alten Verweis |
| Zeitzone (Gegenbeispiel 5) | 23:30 Ortszeit `Europe/Berlin` als UTC gespeichert und unverändert gelesen | ungültige Zeitzone `Mars/Base` → `IstZeitzoneGueltig` = `false` |
| Zeitraum-Regel | `ende > beginn` → gültig | `ende = beginn` → `IstZeitraumGueltig` = `false` |
| Eindeutigkeit | — | zweiter Termin mit derselben `beitrag_id` → Fehler (UNIQUE) |

**Ausgeschlossen:** kein Endpunkt in `src/Mys.Web`, kein RWI-Aufruf, kein SignalR, kein
Hintergrunddienst/Timer, keine Migration beim Start, keine Änderung an `README.md`, `uistructure.md`,
`abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `src/Mys.Api`, `src/Mys.Core` außer der neuen
`TerminRegeln.cs` und den alten Protokollen. Tabelle `terminwahl`/`thema` nicht anlegen. Nur bei einer
echt offenen fachlichen Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Ausgelassene Tests getrennt
melden. Bericht in `BERICHT.md` mit Kennung **MYS-05C-03**, danach Stopp.
