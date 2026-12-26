# Auftrag an Zoo Code

Kennung: MYS-05C-06
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 6: Interne Terminwahl — Datenhaltung, Kernregeln und Abläufe (M36)

Rolle: Datenhaltung (V0) und Kern. WP-05c Teil 1–5 sind abgenommen (Initiative/Mitgliedschaft und
öffentlicher Ortskalender). Dieses Paket legt die **interne Terminwahl** an der Datenhaltung an: die
Tabellen `terminwahl`, `terminwahl_vorschlag`, `terminwahl_stimme`, `termin_freigabe` nach
`datastructure.md` Teil 4 § 42, dazu Kernregeln, Zugriff und die Abläufe Vorschläge / Stimme /
bestätigen / verwerfen / Summen. **Kein** HTTP-Endpunkt, **kein** RWI-Aufruf, **kein** SignalR,
**keine** Oberfläche, **keine** Migration beim Start. Die Freigabe eines öffentlichen Termins
(`POST /api/mys/v1/termine/{termin_id}/veroeffentlichen`) und die HTTP-Endpunkte der Terminwahl
folgen in Teil 7.

**Vorab — genau lesen:** `datastructure.md` Teil 4 § 42 (Tabellen `terminwahl`, `terminwahl_vorschlag`,
`terminwahl_stimme`, `termin_freigabe`, Feld für Feld; die Absätze „Getrennte Freigabe“ und
„Löschfolge“), § 45 (Suchwege „Terminwahl einer Initiative“ = `terminwahl(initiative_id, zustand)`,
„Stimmen eines Vorschlags“), § 46 („Terminwahl: Stimmen bleiben intern“), § 47 Beispiel und
Gegenbeispiel 4 (doppelte Stimme) und 11 (fremder Vorschlag, keine automatische Veröffentlichung,
keine Vorentscheidung zur Mehrheit), § 48 (TERMINWAHL-01), § 49; `README.md` M36;
`docs/01-mys-schnittstelle.md` die Zeilen „Terminwahl: Stimme“, „Terminwahl: bestätigen“ und
„Veröffentlichen (Termin)“; `docs/entscheidungen.md` E-MYS-34/E-MYS-35 sowie die neue E-MYS-46.
§ 42 ist maßgeblich — **kein** neues Feld, **keine** parallele Tabelle erfinden. Die Freigabe in
`termin_freigabe` erzeugt erst in Teil 7 einen `termin`; in diesem Paket bleibt die Tabelle ungenutzt.

**Erlaubte Änderungen (nur diese Dateien):**

- `db/mys-schema.sql` — **vier neue Tabellen** genau nach § 42, im Stil der bestehenden Tabellen vor
  `COMMIT;` angehängt:
  - `terminwahl`: `terminwahl_id uuid PRIMARY KEY DEFAULT uuidv7()`;
    `initiative_id uuid NOT NULL REFERENCES initiative (initiative_id)`;
    `zustand text NOT NULL CHECK (zustand IN ('offen', 'bestaetigt', 'verworfen'))`;
    `erstellt_am timestamptz NOT NULL`; `bestaetigt_am timestamptz`; `gewaehlter_vorschlag_id uuid`;
    Tabellenregel `CHECK (zustand <> 'bestaetigt' OR gewaehlter_vorschlag_id IS NOT NULL)`.
  - `terminwahl_vorschlag`: `vorschlag_id uuid PRIMARY KEY DEFAULT uuidv7()`;
    `terminwahl_id uuid NOT NULL REFERENCES terminwahl (terminwahl_id)`;
    `beginn_am timestamptz NOT NULL`; `ende_am timestamptz NOT NULL`; `zeitzone text NOT NULL`;
    `erstellt_am timestamptz NOT NULL`; Tabellenregel `CHECK (ende_am > beginn_am)`.
  - `terminwahl_stimme`: `vorschlag_id uuid NOT NULL REFERENCES terminwahl_vorschlag (vorschlag_id)`;
    `konto_id uuid NOT NULL REFERENCES konto (konto_id)`;
    `stimme text NOT NULL CHECK (stimme IN ('ja', 'nein'))`; `gestimmt_am timestamptz NOT NULL`;
    `geaendert_am timestamptz`; `PRIMARY KEY (vorschlag_id, konto_id)`.
  - `termin_freigabe`: `freigabe_id uuid PRIMARY KEY DEFAULT uuidv7()`;
    `terminwahl_id uuid NOT NULL REFERENCES terminwahl (terminwahl_id)`;
    `termin_id uuid NOT NULL UNIQUE REFERENCES termin (termin_id)`; `freigegeben_am timestamptz NOT NULL`;
    `freigegeben_von_konto_id uuid NOT NULL REFERENCES konto (konto_id)`;
    `vorschau_bestaetigt_am timestamptz NOT NULL`.
  - Zirkulärer Verweis: `terminwahl.gewaehlter_vorschlag_id` zeigt auf `terminwahl_vorschlag`, das
    seinerseits auf `terminwahl` zeigt — den Fremdschlüssel **nach** dem Anlegen beider Tabellen
    nachziehen: `ALTER TABLE terminwahl ADD CONSTRAINT fk_terminwahl_gewaehlt FOREIGN KEY
    (gewaehlter_vorschlag_id) REFERENCES terminwahl_vorschlag (vorschlag_id);`
  - Suchweg-Index: `CREATE INDEX ix_terminwahl_initiative ON terminwahl (initiative_id, zustand);`
    Der Suchweg „Stimmen eines Vorschlags“ (`terminwahl_stimme(vorschlag_id, konto_id)`) ist bereits
    der Primärschlüssel — **kein** zusätzlicher Index. **Keine** andere Tabelle ändern.
- `tests/Mys.Tests/*.cs` — **in jedem der 26 vorhandenen Aufräum-Blöcke** (`DROP … CASCADE`) die vier
  neuen Tabellen ergänzen (Vorbild: der Name `termin` steht bereits in jeder dieser Listen; die Blöcke
  sind dupliziert, deshalb überall). Bewährter Anfang der Liste:
  `terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, …`
  Die abhängigen Tabellen dürfen zuerst stehen; `CASCADE` räumt Verweise mit ab. Die Datei
  `db/mys-schema.sql` ist zugleich die eingebettete Testressource — die neuen Tests ziehen sie
  automatisch mit. Sonst keine Änderung an diesen Testdateien.
- `datastructure.md` — drei kleine, belegte Nachträge der Rolle Datenhaltung, sonst unverändert:
  (a) § 30 um die fehlende Übergangszeile
  „**Terminwahl:** `offen` → `bestaetigt` oder `verworfen`; `bestaetigt` setzt genau einen gewählten
  Vorschlag derselben Wahl; Stimmen bleiben intern. `[ENT]` (E-MYS-46)“;
  (b) § 42 um **einen** Einzeiler: Tabellen am 26.12.2026 in `db/mys-schema.sql` umgesetzt, `[ENT]`
  (E-MYS-46);
  (c) § 48 `TERMINWAHL-01` von `[OFF]` auf `[ENT]` umstellen (nur Mitglieder stimmen; die Leitung
  bestätigt; keine automatische Mehrheit/kein Quorum — Begründung: E-MYS-46).
- `docs/entscheidungen.md` — **eine** neue Entscheidung am Ende:
  `E-MYS-46 · Stimmberechtigung und Mehrheit der Terminwahl (M36; TERMINWAHL-01)`.
  **Frage:** Wer stimmt in der internen Terminwahl (M36), und entscheidet eine Mehrheit den Termin?
  **Wahl:** Stimmberechtigt sind die **aktiven Mitglieder** der Initiative (`initiative_mitglied`,
  `gueltig_bis IS NULL`, Rolle Mitglied oder Leitung). Die **Leitung** schlägt vor, bestätigt einen
  Vorschlag selbst und verwirft die Wahl; es gibt **keine** automatische Mehrheits- oder Quorumregel
  und **keine** Vorentscheidung zur Mehrheit. Stimmen bleiben intern.
  **Begründung:** M36 („Mitglieder markieren passende Zeiten … die Leitung bestätigt einen Termin“),
  § 42 („keine Vorentscheidung zur Mehrheit“), § 46 („Stimmen bleiben intern“).
  **Verworfen:** automatische Mehrheits-/Quorumermittlung; ein festes Quorum (nicht gefordert).
  Sonst unverändert.
- `src/Mys.Core/TerminwahlRegeln.cs` — **neu** (Vorbild `InitiativeRegeln.cs`/`ZusageRegeln.cs`):
  Konstanten `ZustandOffen`/`ZustandBestaetigt`/`ZustandVerworfen`, `StimmeJa`/`StimmeNein`,
  `MinVorschlaege = 2`; `IstStimmeGueltig(string?)`; `IstVorschlagGueltig(string? zeitzone,
  DateTimeOffset beginn, DateTimeOffset ende)` (`ende > beginn` **und** `TerminRegeln.IstZeitzoneGueltig`);
  `NimmtStimmenAn(string zustand)` (nur `offen`); `KannBestaetigen(string zustand)` (nur `offen`).
  Reine Regeln, **keine** Datenbank (V2).
- `src/Mys.Data/TerminwahlEintrag.cs` — **neu** (Vorbild `TerminEintrag.cs`): Records
  `TerminwahlEintrag` (`terminwahl_id`, `initiative_id`, `zustand`, `erstellt_am`, `bestaetigt_am`,
  `gewaehlter_vorschlag_id`), `TerminwahlVorschlagEintrag` (`vorschlag_id`, `terminwahl_id`,
  `beginn_am`, `ende_am`, `zeitzone`, `erstellt_am`), `TerminwahlStimmeEintrag` (`vorschlag_id`,
  `konto_id`, `stimme`, `gestimmt_am`, `geaendert_am`), `TerminwahlFreigabeEintrag` (`freigabe_id`,
  `terminwahl_id`, `termin_id`, `freigegeben_am`, `freigegeben_von_konto_id`, `vorschau_bestaetigt_am`),
  `TerminwahlSummeEintrag` (`vorschlag_id`, `ja`, `nein`).
- `src/Mys.Data/TerminwahlRepository.cs` — **neu** (Vorbild `TerminRepository.cs`/`InitiativeRepository.cs`,
  benannte Parameter): `Task<Guid> WahlAnlegenAsync(TerminwahlEintrag eintrag)`;
  `Task<TerminwahlEintrag?> WahlLesenAsync(Guid terminwahlId)`;
  `Task<TerminwahlEintrag?> WahlZurInitiativeAsync(Guid initiativeId)` (jüngste Wahl: `erstellt_am`
  absteigend, dann `terminwahl_id` absteigend, oder leer);
  `Task<Guid> VorschlagAnlegenAsync(TerminwahlVorschlagEintrag eintrag)`;
  `Task<IReadOnlyList<TerminwahlVorschlagEintrag>> VorschlaegeAsync(Guid terminwahlId)` (`beginn_am`
  aufsteigend, dann `vorschlag_id` aufsteigend);
  `Task<TerminwahlVorschlagEintrag?> VorschlagLesenAsync(Guid vorschlagId)`;
  `Task<bool> StimmeSetzenAsync(Guid vorschlagId, Guid kontoId, string stimme, DateTimeOffset jetzt)`
  (Einfügen oder `ON CONFLICT (vorschlag_id, konto_id)` aktualisiert `stimme` und setzt `geaendert_am =
  jetzt`; `gestimmt_am` bleibt bei der ersten Stimme);
  `Task<IReadOnlyList<TerminwahlSummeEintrag>> SummenAsync(Guid terminwahlId)` (je Vorschlag `ja`/`nein`
  gezählt — Summen nur intern);
  `Task<bool> BestaetigenAsync(Guid terminwahlId, Guid vorschlagId, DateTimeOffset jetzt)`
  (`zustand = bestaetigt`, `bestaetigt_am = jetzt`, `gewaehlter_vorschlag_id = vorschlagId`);
  `Task<bool> VerwerfenAsync(Guid terminwahlId, DateTimeOffset jetzt)`.
  Bestehende Repositories unverändert.
- `src/Mys.Data/TerminwahlAblaeufe.cs` — **neu** (Vorbild `TerminAblaeufe.cs`/`InitiativeAblaeufe.cs`):
  Enum `TerminwahlAblaufFehler { Eingabe, NichtGefunden, Verboten, Konflikt }` und Record
  `TerminwahlAblaufErgebnis(TerminwahlAblaufFehler? Fehler, Guid? TerminwahlId, Guid? VorschlagId)`.
  Methoden:
  - `VorschlaegeAnlegenAsync(Guid initiativeId, Guid kontoId, IReadOnlyList<(DateTimeOffset Beginn,
    DateTimeOffset Ende, string Zeitzone)> vorschlaege)` — nur die **Leitung** der Initiative
    (aktive Mitgliedschaft `initiative_mitglied` mit Rolle `leitung`, `gueltig_bis IS NULL`; fehlend →
    `Verboten`); **mindestens zwei** Vorschläge sonst `Eingabe`; je Vorschlag `IstVorschlagGueltig`
    sonst `Eingabe`; legt bei Bedarf eine Wahl (`offen`) an und fügt die Vorschläge hinzu.
  - `StimmeSetzenAsync(Guid terminwahlId, Guid kontoId, Guid vorschlagId, string stimme)` — nur ein
    **aktives Mitglied** (Rolle Mitglied oder Leitung) sonst `Verboten`; unbekannte Wahl oder Vorschlag
    → `NichtGefunden`; Vorschlag gehört nicht zu dieser Wahl → `Eingabe`; Wahl nicht `offen`
    (`NimmtStimmenAn`) → `Eingabe`; ungültige Stimme → `Eingabe`. Eine Stimme je Person und Vorschlag;
    eine erneute Stimme überschreibt die eigene.
  - `BestaetigenAsync(Guid terminwahlId, Guid kontoId, Guid vorschlagId)` — nur Leitung; Wahl muss
    `offen` sein (`KannBestaetigen`); der Vorschlag muss zu dieser Wahl gehören; setzt über das
    Repository `bestaetigt`. Wiederholte Bestätigung mit demselben Vorschlag ist idempotent
    (kein Fehler); ein anderer Vorschlag nach `bestaetigt` → `Konflikt`. **Keine** Veröffentlichung,
    **keine** Vorentscheidung zur Mehrheit.
  - `VerwerfenAsync(Guid terminwahlId, Guid kontoId)` — nur Leitung; `offen` → `verworfen`.
  - `SummenAsync(Guid terminwahlId, Guid kontoId)` — nur aktives Mitglied; liefert die internen Summen.
  - `LesenAsync(Guid terminwahlId, Guid kontoId)` — nur aktives Mitglied; Wahl, Vorschläge, Summen.
- `tests/Mys.Tests/TerminwahlDatenhaltungTests.cs` — **neu**, echter Prüfdatenbank-Lauf wie
  `TerminDatenhaltungTests.cs` (eigene Prüfdatenbank, kein `WebApplicationFactory`).
- `tests/Mys.Tests/TerminwahlAblaeufeTests.cs` — **neu**, echter Prüfdatenbank-Lauf: Vorschläge, Stimme,
  Änderung, bestätigen, verwerfen, Summen; Leitung und Mitglied.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Vorschläge | Leitung legt zwei Vorschläge an → Wahl `offen`, beide lesbar, `beginn_am` aufsteigend | nur ein Vorschlag → `Eingabe`; Nicht-Leitung → `Verboten` |
| Stimme | aktives Mitglied stimmt `ja` → eine Stimme | Nicht-Mitglied → `Verboten`; Vorschlag einer fremden Wahl → `Eingabe`; ungültige Stimme → `Eingabe` |
| Änderung | zweite Stimme derselben Person zum selben Vorschlag überschreibt (Gegenbeispiel 4); `gestimmt_am` bleibt, `geaendert_am` gesetzt | keine zweite Zeile (Primärschlüssel `(vorschlag_id, konto_id)`) |
| Summen | `ja`/`nein` je Vorschlag gezählt, nur intern | Ausgetretenes Konto ist nicht stimmberechtigt; Summen nur für Mitglieder |
| Bestätigen | Leitung bestätigt einen Vorschlag → `zustand = bestaetigt`, `bestaetigt_am`, `gewaehlter_vorschlag_id` dauerhaft bestimmt | Vorschlag fremder Wahl → `Eingabe`; **keine** automatische Veröffentlichung, **keine** Mehrheitsentscheidung (Gegenbeispiel 11) |
| Idempotenz | wiederholte Bestätigung mit demselben Vorschlag → dasselbe Ergebnis | anderer Vorschlag nach `bestaetigt` → `Konflikt` |
| Verwerfen | Leitung verwirft eine offene Wahl → `zustand = verworfen` | Stimme nach `bestaetigt`/`verworfen` → `Eingabe` |
| Zeitregel | `ende > beginn` und gültige IANA-Zeitzone → gültig | `ende = beginn` oder `Mars/Base` → ungültig |
| Tabellenregel | `zustand = bestaetigt` nur mit `gewaehlter_vorschlag_id` | `bestaetigt` ohne Vorschlag → Fehler (CHECK) |

**Ausgeschlossen:** kein HTTP-Endpunkt in `src/Mys.Web`, kein RWI-Aufruf, kein SignalR, kein
Hintergrunddienst/Timer, keine Migration beim Start, keine Änderung an `README.md`, `uistructure.md`,
`abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `src/Mys.Api`, an bestehenden Dateien in
`src/Mys.Core`/`src/Mys.Data` außer den genannten neuen Dateien, `db/mys-schema.sql` außer den vier
neuen Tabellen und den alten Protokollen. **Keine** Freigabe/Veröffentlichung und **kein** `termin`
anlegen (Teil 7). Nur bei einer echt offenen fachlichen Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Ausgelassene Tests getrennt
melden. Bericht in `BERICHT.md` mit Kennung **MYS-05C-06**, danach Stopp.
