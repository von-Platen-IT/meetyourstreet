# Auftrag an Zoo Code

Kennung: MYS-06-30
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06a · Teil 2: die Bereiche `board`, `calendar` und `poll`; API-05 füllen (M43, M45; README § 3.8; E-MYS-91, E-MYS-93)

**Voraussetzung:** MYS-06-29 ist abgenommen (Bau 0 Warnungen/0 Fehler, Prüflauf 351 grün — von Hermes
selbst nachgerechnet, siehe `docs/wp-06a-pruefprotokoll.md`). Der Kanal aus Teil 1 bleibt im **Verhalten**
unverändert: `EchtzeitHub.cs`, `DependencyInjection.cs` und `KontaktEndpunkte.cs` werden nicht angefasst.
**Erlaubt und ausdrücklich vorgesehen:** `src/Mys.Web/Realtime/EchtzeitVerbindungen.cs` um eine lesende
Methode zu erweitern, die die Kontokennungen aller offenen Verbindungen der Instanz liefert (z. B.
`IReadOnlyCollection<Guid> VerbundeneKontoIds()` oder gleichwertig), damit `MeldeAnOrtAsync` die Orte der
verbundenen Konten auflösen kann. Sie ändert bestehendes Verhalten nicht. Ist eine weitere Änderung nötig,
die kleinste praktische Lösung wählen und im Bericht knapp nennen — nicht anhalten.

**Entscheidung E-MYS-93 (gilt, nicht neu verhandeln; steht in `docs/entscheidungen.md`):**
`inbox` bleibt privat. `board` und `calendar` sind **öffentliche** Bereiche:
der Hinweis geht an alle offenen Verbindungen, deren Konto **denselben Ort** trägt wie der auslösende
Inhalt (Vergleich `konto.OrtId`), jede Zustellung mit erneuter Sitzungs- und Rechteprüfung wie bisher.
`poll` ist **gruppenintern**: der Hinweis geht nur an die aktiven Mitglieder der Initiative der Wahl.
Der Hinweis trägt in allen drei Bereichen **keine** Inhalte und **keine** Kennungen — genau ein Feld
`bereich`.

**Erlaubte Änderungen (diese Dateien):** zusätzlich `EchtzeitVerbindungen.cs` (nur die lesende Methode)

1. `src/Mys.Web/Realtime/EchtzeitHinweise.cs` — neben dem vorhandenen
   `MeldeAsync(string bereich, IEnumerable<Guid> kontoIds)` eine zweite öffentliche Methode
   `MeldeAnOrtAsync(string bereich, Guid ortId)`: sie geht über alle offenen Verbindungen
   (`EchtzeitVerbindungen`) und sendet nur an die, deren Sitzung gültig ist **und** deren Konto
   `OrtId == ortId` hat; je Konto genau einmal. Die Sitzungs- und Rechteprüfung wird mit `MeldeAsync`
   **geteilt** (gemeinsame private Hilfsmethode, die das geladene Konto zurückgibt), nicht kopiert.
   Die Bereichsprüfung (`inbox`, `board`, `calendar`, `poll`) gilt für beide Methoden. `MeldeAsync`
   bleibt im Verhalten unverändert.

2. `src/Mys.Web/BeitragEndpunkte.cs` — nach **erfolgreicher Veröffentlichung**
   `MeldeAnOrtAsync("board", <Ort des Beitrags>)`:
   - `AnlegenAsync`: nur bei `ergebnis.Veroeffentlicht && ergebnis.Neu`;
   - `AntwortenAsync`: ebenso nach der Veröffentlichung der Antwort;
   - `LoeschenAsync`: nach erfolgreichem Löschen.
   Beim Ausfall (`503`, Zustand `unveroeffentlicht`) **kein** Hinweis. Der Ort kommt aus
   `BeitragEintrag.OrtId`; ein zusätzliches Laden nur dafür ist erlaubt, wenn der Wert nicht schon
   vorliegt.

3. `src/Mys.Web/TerminEndpunkte.cs` — `AnlegenAsync` nach erfolgreichem Anlegen (nicht beim Ausfall,
   nicht bei idempotenter Wiederholung) und `AbsagenAsync` nach erfolgreicher Absage je
   `MeldeAnOrtAsync("calendar", <Ort des Termins>)` aus `TerminEintrag.OrtId`.

4. `src/Mys.Web/TerminwahlEndpunkte.cs` — `FreigebenAsync` nach erfolgreicher Freigabe
   `MeldeAnOrtAsync("calendar", kontext.Konto.OrtId)` (nur bei `ergebnis.Neu`); `StimmeAsync` nach
   erfolgreicher Stimmabgabe `MeldeAsync("poll", <KontoIds der aktiven Mitglieder der Initiative der
   Wahl>)` — Initiative über `TerminwahlRepository.WahlLesenAsync(terminwahlId).InitiativeId`, Mitglieder
   über `InitiativeRepository.MitgliederAsync(initiativeId)` (`KontoId` je Eintrag). `BestaetigenAsync`,
   `VerwerfenAsync`, `VorschlaegeAsync` und `LesenAsync` bleiben ohne Hinweis.

5. `tests/Mys.Tests/EchtzeitTests.cs` — vier neue Fälle im Muster der vorhandenen Datei
   (`HinweisSammler`, `WarteAufHinweisAsync`, `BaueVerbindung`, `MitCookie`, `RegistriereUndMeldeAnAsync`):
   - **`OrtsbeitragMeldetBoardNurImEigenenOrt`**: Konto A in Ort 1 veröffentlicht einen Beitrag. Eine
     offene Verbindung in Ort 1 erhält genau **einen** Hinweis, dessen Nutzlast **genau ein Feld**
     `bereich` mit dem Wert `board` trägt. Eine offene Verbindung in Ort 2 erhält **nichts**. Eine
     idempotente Wiederholung desselben Anlegeauftrags (`201` beim ersten, `200` beim zweiten Aufruf)
     erzeugt **keinen** zweiten Hinweis.
   - **`NichtVeroeffentlichterBeitragMeldetKeinBoard`** (Gegenfall zu E29): scheiternde Indexierung
     (RWI nicht erreichbar → Antwort `503`, Zustand `unveroeffentlicht`) → **kein** Hinweis. Die Naht
     dafür wie in `tests/Mys.Tests/BeitragEndpunktTests.cs` in die innere `TestAnwendung` von
     `EchtzeitTests` aufnehmen (nicht in `BeitragEndpunktTests` eingreifen).
   - **`TerminfreigabeMeldetCalendar`**: eine bestätigte Terminwahl wird freigegeben; die offene
     Verbindung im Ort erhält genau einen Hinweis `calendar`; eine Verbindung in einem anderen Ort
     erhält nichts.
   - **`StimmeMeldetPollNurAnMitglieder`**: ein Mitglied gibt eine Stimme ab; die übrigen aktiven
     Mitglieder erhalten je einen Hinweis `poll`; ein angemeldetes Konto **desselben Ortes ohne
     Mitgliedschaft** erhält nichts.
   Die beiden vorhandenen Fälle (`PrivaterHinweisErreichtNurDenEmpfaenger`,
   `RechtewechselBeendetDieZustellung`) bleiben unverändert. Die sechs Abgrenzungsfälle aus MYS-06-29
   bleiben unverändert und grün: der neue Parameter hat den Typ `EchtzeitHinweise` und trägt damit weder
   `Hub` noch `SignalR` im Typnamen.

6. `docs/01-mys-schnittstelle.md` — nur die Zeile **API-05** (und die Fassungszeile) ändern: Stand auf
   `[ENT]` (E-MYS-91, E-MYS-93); Vorschlagsspalte durch die Zuordnung ersetzen — `inbox` ← Nachricht
   senden; `board` ← Beitrag anlegen/antworten/löschen; `calendar` ← Termin anlegen/absagen, Terminwahl
   freigeben; `poll` ← Stimme setzen (nur Mitglieder); Blockiert-Spalte auf `—` setzen; Fassung auf
   **0.16**, Stand 27.12.2026. Kein weiterer Abschnitt dieser Datei wird geändert.

**Abnahme:**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — **kein** Fehlschlag; Gesamtzahl nennen (erwartet 355 = 351 + 4) | kein Fall übersprungen; die Zahlen selbst nennen |
| `board` | öffentlicher Beitrag → genau ein Hinweis `board`, nur im eigenen Ort, Nutzlast mit genau einem Feld `bereich` | unveröffentlichter Beitrag (`503`) → kein Hinweis; idempotente Wiederholung → kein zweiter Hinweis; anderer Ort → kein Hinweis |
| `calendar` | Termin anlegen/absagen und Terminwahl freigeben → je ein Hinweis `calendar` im Ort | anderer Ort → kein Hinweis; Ausfall → kein Hinweis |
| `poll` | Stimme setzen → Hinweis `poll` an die aktiven Mitglieder | angemeldetes Konto desselben Ortes ohne Mitgliedschaft → kein Hinweis |
| Umfang | nur die sechs genannten Dateien geändert | keine Änderung an `EchtzeitHub.cs`, `EchtzeitVerbindungen.cs`, `DependencyInjection.cs`, `KontaktEndpunkte.cs`; keine neue Tabelle, keine Schema- oder Migrationsänderung, kein neues Paket, keine Oberfläche, kein RWI-Schreibaufruf |

**Ausgeschlossen:** keine Änderung an `datastructure.md`, `README.md`, `db/mys-schema.sql`,
`abbildung-rwi.md`, `AGENTS.md`, `VORAB-PLAN.md`, `HERMES-ZOOCODE.md`, `docs/entscheidungen.md`,
`docs/wp-06-pruefprotokoll.md`, `docs/wp-06a-pruefprotokoll.md`, `AUFTRAG.md`, `BERICHT.md`; keine
Änderung unter `scripts/`; keine Änderung außerhalb des Projektordners; keine Git-Befehle; keine fremden
Server; keine Ausgabe von Zugangsdaten. Keine neue Tabelle — damit sind auch die Aufräum-Blöcke in
`tests/Mys.Tests/*.cs` nicht anzufassen.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf
selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht in
`BERICHT.md` mit Kennung **MYS-06-30**, danach Stopp.
