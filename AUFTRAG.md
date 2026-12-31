# Auftrag an Zoo Code

Kennung: MYS-12-06A
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-06A · RWI-Verhältnisse schreiben: Naht, Dienstschlüssel, Kommentar-Thread (ohne Oberfläche)

Rolle: **Doku, Kern, Daten, Web-Verdrahtung, Prüfungen.** Grundlage: **E-MYS-140** (jede Verknüpfung
öffentlicher Inhalte wird RWI-Verhältnis), **E-MYS-141** (RWI bildet nur Beziehungen ab, keine
Inhalte), **E-MYS-145** (RWI-Vertrag 2.4), **E-MYS-150** (Zuschnitt dieses Pakets),
`datastructure.md` § 52, `docs/01-mys-schnittstelle.md` § 10, `README.md` § 1.7.

**Neu gebaut wird in diesem Paket genau eines:** mys schreibt beim Veröffentlichen einer **Antwort**
ein RWI-Verhältnis `baum` / `kommentar` und trägt die Antwort als Mitglied ein; beim Widerruf/Löschen
trägt mys sie wieder aus. Kein Text, keine Kennung und kein Inhalt des Beitrags geht an den RWI —
nur Knoten-Kennungen und Reihenfolge.

**Nicht in diesem Paket:** geschlossene Unterhaltungen (Chats, `12-06B`), Oberfläche (keine Datei
unter `src/Mys.Web/wwwroot/`, `sw.js` bleibt `'v9'`), Verlauf mit inline-Antworten (`12-07`),
Initiative/Termin/Hilfe-Verhältnisse, jede Änderung am RWI-Original (`~/webprojects/rwi`) und jede
Änderung an `IRwiZugriff` (siehe Punkt 1.1).

### 0. Doku zuerst

1. **`datastructure.md` § 52** (Z. 978–996): Zielbild-Absätze durch den gebauten Stand ersetzen —
   Tabelle `rwi_nachhol` mit Spalten und Index, Rechenweg der Verhältnis-Kennung
   (`quelle = 'mys'`, `schluessel = 'verhaeltnis:kommentar:<elternbeitrag_id>'`, UUIDv5 nach Z4),
   Träger = öffentlicher Knoten des Elternbeitrags, Mitglied = `rwi_kennung` der Antwort, Position
   vergibt der RWI (`MAX+10`), Eintragung **erst nach Veröffentlichung**. Fassung **0.10 → 0.11**.
2. **`db/mys-schema.sql`:** Tabelle `rwi_nachhol` anlegen (Vorbild: die Stilregeln der Datei,
   `CREATE TABLE IF NOT EXISTS`, Zeitpunkte `timestamptz`). Spalten:
   `id bigserial PRIMARY KEY`, `richtung text NOT NULL CHECK (richtung IN ('an','ab'))`,
   `verhaeltnis_guid uuid NOT NULL`, `knoten_guid uuid NOT NULL`, `rolle text`,
   `verhaeltnis_art text NOT NULL CHECK (verhaeltnis_art IN ('kette','baum','graph','geometrie'))`,
   `bezug text NOT NULL`, `bezeichnung text`, `traeger_guid uuid`, `eltern_guid uuid`,
   `versuche integer NOT NULL DEFAULT 0`, `angelegt_am timestamptz NOT NULL`,
   `zuletzt_versucht_am timestamptz`, `erledigt_am timestamptz`, dazu
   `CREATE INDEX IF NOT EXISTS ix_rwi_nachhol_offen ON rwi_nachhol (angelegt_am) WHERE erledigt_am IS NULL;`
   und ein eindeutiger Index, der dieselbe offene Handlung nicht doppelt zulässt:
   `CREATE UNIQUE INDEX IF NOT EXISTS ux_rwi_nachhol_offen ON rwi_nachhol (richtung, verhaeltnis_guid, knoten_guid) WHERE erledigt_am IS NULL;`
3. **`docs/01-mys-schnittstelle.md` § 10:** „Heutiger Stand" und „Geplante mys-Erweiterung" auf den
   gebauten Stand ziehen (Naht `IRwiVerhaeltnisse`, Nachhol-Liste, Eintragung nach Veröffentlichung,
   `[ENT] E-MYS-150`). Dabei die zwei Stufe-1-Reste aus `MYS-12-05` mitnehmen: Z. 27
   **„Pinnwand lesen" → „Beiträge lesen"**, Z. 95 (Zuordnungstabelle) **„reine Ansicht A2 (Pinnwand,
   ‚Ältere laden')" → „reine Ansicht A2 (Beiträge, ‚Ältere laden')"**. Pfade, Codes, Feldnamen
   bleiben Zeichen für Zeichen gleich. Fassung **0.23 → 0.24**.
4. **`README.md` § 1.7** (RWI-Absatz) um einen Satz ergänzen: Kommentarverhältnisse werden seit
   `MYS-12-06A` geschrieben (Naht `IRwiVerhaeltnisse`, Nachhol-Liste `rwi_nachhol`); Unterhaltungen
   folgen mit `12-06B`. **`README.md` § 1.8** Nummerierung: `12-06` in **`12-06A`** und **`12-06B`**
   aufteilen. Fassung **0.11 → 0.12**.
5. **`docs/06-betrieb-fuer-fremde.md`:** in der Einstellungstabelle (Z. 109) unter `RwiAdresse` eine
   Zeile **`MeetYourStreet:RwiDienstschluessel`** / `MeetYourStreet__RwiDienstschluessel` ergänzen:
   „Schlüssel für die geschlossene Welt des RWI (`X-Rwi-Schluessel`). Leer = kein Schlüssel wird
   gesendet; öffentliche Verhältnisse funktionieren auch ohne." Fassung erhöhen (Stand prüfen, +0.0.1).
6. **`docs/entscheidungen.md`:** nichts ändern (E-MYS-150 steht schon).

### 1. Naht (Kern + Web)

1.1 **Neue Datei `src/Mys.Core/Rwi/IRwiVerhaeltnisse.cs`** — `IRwiZugriff` bleibt **unverändert**
     (es kommt in 92 Stellen in 15 Prüfdateien vor; neue Methoden dort würden 15 Attrappen
     nachziehen). Inhalt:
     - `enum RwiVerhaeltnisErgebnis { Neu, Vorhanden, Unbrauchbar, NichtGefunden, Ausfall }`
     - `record RwiVerhaeltnis(Guid VerhaeltnisGuid, string Art, string Bezug, string? Bezeichnung, Guid? TraegerGuid)`
     - `record RwiMitglied(Guid VerhaeltnisGuid, Guid KnotenGuid, Guid? ElternGuid, string? Rolle)`
     - Methoden:
       `Task<RwiVerhaeltnisErgebnis> VerhaeltnisAnlegenAsync(RwiVerhaeltnis verhaeltnis, CancellationToken cancellationToken = default)` → `PUT api/v1/relations/{guid}` mit **leerer** Mitgliederliste (`201` → `Neu`, `200` → `Vorhanden`, `400` → `Unbrauchbar`, `404` → `NichtGefunden`, sonst/Netz → `Ausfall`).
       `Task<RwiVerhaeltnisErgebnis> MitgliedAnhaengenAsync(RwiMitglied mitglied, CancellationToken cancellationToken = default)` → `POST api/v1/relations/{guid}/mitglieder` (`201` → `Neu`, `200` → `Vorhanden`, `400` → `Unbrauchbar`, `404` → `NichtGefunden`, sonst → `Ausfall`).
       `Task<RwiVerhaeltnisErgebnis> MitgliedAustragenAsync(RwiMitglied mitglied, CancellationToken cancellationToken = default)` → `DELETE api/v1/relations/{guid}/mitglieder/{knotenGuid}` (`204`/`404` → `Vorhanden` = erledigt, `400` → `Unbrauchbar`, sonst → `Ausfall`).
     Kein Feld, das Inhalt überträgt: nur Kennungen, `rolle`, `elternGuid`.
1.2 **Neue Datei `src/Mys.Web/Rwi/HttpRwiVerhaeltnisse.cs`** (Muster `HttpRwiZugriff.cs`, gleiche
     Fehlerbehandlung: `OperationCanceledException` weiterwerfen, sonst `Ausfall`; `JsonOptionen`
     wie dort, camelCase im Rumpf). Sie setzt **bei jedem Aufruf** die Kopfzeile `X-Rwi-Schluessel`,
     wenn ein Schlüssel konfiguriert ist; ohne Schlüssel wird die Kopfzeile weggelassen.
1.3 **Verdrahtung `src/Mys.Web/DependencyInjection.cs`:** `HttpRwiZugriff` zusätzlich als
     `IRwiVerhaeltnisse` bereitstellen (dieselbe `BaseAddress`, gleicher Zweig „Adresse fehlt →
     keine Naht"). Ohne `RwiAdresse` bleibt `IRwiVerhaeltnisse` **nicht** im Behälter (RWI-Ausfall).
     Der Schlüssel kommt aus `configuration["MeetYourStreet:RwiDienstschluessel"]` (leer = keiner).
1.4 **`src/Mys.Web/Rwi/HttpRwiZugriff.cs`:** nur die Kopfzeile `X-Rwi-Schluessel` ergänzen, wenn ein
     Schlüssel gesetzt ist (gleiche Bedienung wie 1.2). Sonst keine Änderung.

### 2. Kennung der Verhältnisse (Kern)

**Neue Datei `src/Mys.Core/Rwi/VerhaeltnisKennung.cs`** oder zwei Methoden in
`Kennungsrechner.cs` (deine Wahl, im Bericht nennen). Rechnung nach Z4 **wortgleich**:
`UUIDv5(Kennung.Namensraum, "anwendung:" + quelle + "|" + schluessel)` mit `quelle = "mys"` und
`schluessel = "verhaeltnis:kommentar:" + elternbeitragId.ToString("D")`. `Kennung.Namensraum` ist
öffentlich; `Kennung.AusAnwendung` **fehlt im eingebundenen Paket 0.1.0** — deshalb rechnet mys die
UUIDv5 selbst (15 Zeilen, SHA-1, Version 5, Variante RFC 4122, `TryWriteBytes(bigEndian: true)` wie
im RWI-Paket). Prüffall: gleiche Eingabe zweimal → gleiche Kennung; andere `elternbeitrag_id` →
andere Kennung; eine fest eingetragene Beispielkennung im Test hält den Rechenweg fest.

### 3. Daten und Ablauf

3.1 **Neue Datei `src/Mys.Data/RwiNachholRepository.cs`** (Muster `BeitragRepository.cs`,
     `MysDb`-Verbindung): `EintragenAsync` (idempotent gegen den eindeutigen Index: bei Konflikt
     nichts tun), `OffeneLesenAsync(int hoechstens)`, `VersuchenAsync(long id, bool erledigt, bool fehler)`
     (setzt `versuche + 1`, `zuletzt_versucht_am`, bei Erfolg `erledigt_am`).
3.2 **Neue Datei `src/Mys.Data/RwiVerhaeltnisAblaeufe.cs`:**
     - `EinreihenAntwortAsync(BeitragEintrag antwort, BeitragEintrag eltern, CancellationToken)` —
       nur wenn `antwort.ElternbeitragId` gesetzt, `antwort.RwiKennung` und `eltern.RwiKennung`
       vorhanden sind. Richtung `an`, `verhaeltnis_art = 'baum'`, `bezug = 'kommentar'`,
       `bezeichnung = 'Kommentar-Thread'`, `traeger_guid` = Elternkennung, `knoten_guid` =
       Antwortkennung, `eltern_guid` = Elternkennung, `rolle = 'kommentar'`, `verhaeltnis_guid` nach
       Abschnitt 2. Danach sofort `NachholenAsync`.
     - `EinreihenWiderrufAsync(BeitragEintrag antwort, ...)` — Richtung `ab` mit derselben
       Verhältnis- und Knotenkennung; danach `NachholenAsync`.
     - `NachholenAsync(int hoechstens = 25, CancellationToken)` — offene Einträge der Reihe nach:
       bei `ab` `MitgliedAustragenAsync`; bei `an` zuerst `MitgliedAnhaengenAsync`, bei
       `NichtGefunden` **einmal** `VerhaeltnisAnlegenAsync` und dann erneut anhängen.
       `Neu`/`Vorhanden` → erledigt; `Ausfall`/`Unbrauchbar` → `versuche + 1`, offen lassen.
       Keinen Fehler nach außen werfen (die Veröffentlichung darf nicht scheitern).
3.3 **`src/Mys.Data/BeitragAblaeufe.cs`:** Konstruktor um **optionalen letzten** Parameter
     `RwiVerhaeltnisAblaeufe? verhaeltnisse = null` erweitern (die 9 direkten `new BeitragAblaeufe(…)`
     in 7 Prüfdateien bleiben damit unverändert übersetzbar). Aufrufe:
     - in `VeroeffentlichenAsync` **nach** erfolgreicher Veröffentlichung, wenn
       `beitrag.ElternbeitragId` gesetzt ist: `EinreihenAntwortAsync` (Elternteil über
       `_beitraege.LesenAsync`) — Fehler dort abfangen, Ergebnis der Veröffentlichung bleibt `true`.
     - in `WiderrufenAsync` und `LoeschenAsync` nach dem lokalen Löschen/Widerruf:
       `EinreihenWiderrufAsync`, ebenfalls fehlertolerant.
3.4 **`src/Mys.Data/DependencyInjection.cs`:** `RwiNachholRepository` und
     `RwiVerhaeltnisAblaeufe` als `AddSingleton`, `sp.GetService<IRwiVerhaeltnisse>()` in
     `BeitragAblaeufe` hineinreichen.
3.5 **Aufräum-Blöcke:** die neue Tabelle `rwi_nachhol` in **jede** Datei unter `tests/Mys.Tests/`
     aufnehmen, die schon einen `DROP … TABLE IF EXISTS`-Block hat. Beleg danach:
     `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **47** (Dateizahl
     bleibt) und `grep -l "DROP[[:space:]]*TABLE IF EXISTS.*rwi_nachhol" tests/Mys.Tests/*.cs | wc -l`
     = **47**. Reihenfolge beachten: `rwi_nachhol` vor `beitrag` löschen ist nicht nötig (keine
     Fremdschlüssel), aber die Liste je Datei alphabetisch halten, wie sie ist.

### 4. Prüfungen (neue Datei `tests/Mys.Tests/RwiVerhaeltnisTests.cs`)

Muster `BeitragIndexierungTests.cs` (dort steht die Attrappe `TestRwiZugriff`; hier eine **eigene**
Attrappe `TestRwiVerhaeltnisse`, die Aufrufe mitschreibt und je Aufruf ein vorgegebenes Ergebnis
liefert):
1. **Antwort veröffentlicht → Mitglied eingetragen:** Verhältnis-Kennung = erwarteter UUIDv5,
   `rolle = 'kommentar'`, `eltern_guid` = Elternkennung, `bezug = 'kommentar'`, `art = 'baum'`.
2. **Wiederholung:** zweite Veröffentlichung derselben Antwort erzeugt keinen zweiten Aufruf und
   keinen zweiten offenen Eintrag.
3. **Ausfall:** Naht meldet `Ausfall` → Eintrag bleibt offen (`erledigt_am` leer, `versuche = 1`),
   Veröffentlichung war trotzdem erfolgreich; nächster `NachholenAsync` mit Erfolg schließt ab.
4. **Verhältnis fehlt (`NichtGefunden`):** erst `VerhaeltnisAnlegenAsync`, dann erneutes Anhängen,
   Eintrag erledigt.
5. **Widerruf/Löschen einer Antwort** → Richtung `ab`, `MitgliedAustragenAsync` wird gerufen, Eintrag
   erledigt.
6. **Ohne RWI-Naht** (`IRwiVerhaeltnisse` nicht im Behälter): Veröffentlichen und Löschen gelingen,
   keine Ausnahme, kein Eintrag in `rwi_nachhol`.
7. **Keine Inhalte:** die Attrappe prüft, dass im Rumpf weder Beitragstext noch Anzeigename noch
   Konto-Kennung vorkommt (nur Kennungen, `rolle`, `elternGuid`).
8. **Kennungsrechnung:** fester Vektor (siehe Abschnitt 2) und Gegenprobe mit anderer Kennung.
9. **Ohne Dienstschlüssel** bleibt die Kopfzeile `X-Rwi-Schluessel` weg, mit Schlüssel ist sie
   gesetzt (Muster `RwiZugriffTests.cs`, das die Verdrahtung über `configuration` prüft).

Danach: `dotnet build Mys.slnx` **ohne Warnung und Fehler**; voller Lauf mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION=…Port=5435…`) — Zahl **> 427**, 0 fehlgeschlagen. Scheitert
`dotnet test --solution` mit „Handshake failures / gesamt: 0", die Einheit direkt fahren
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll` mit derselben Verbindung).

### 5. Grenzen

- Keine Datei unter `src/Mys.Web/wwwroot/` anfassen, `sw.js` bleibt `'v9'`.
- Keine Änderung an `src/Mys.Core/Rwi/IRwiZugriff.cs`, an `Kennungsrechner.Versuche` (nur ergänzen).
- Keine Änderung an `~/webprojects/rwi` (fremdes Projekt) und keine Veröffentlichung eines Pakets.
- Keine neuen Endpunkte, keine Änderung an `beitrag`-Spalten, keine Migration bestehender Daten.
- Keine Zugangsdaten, keine Schlüsselwerte in Dateien oder im Bericht (nur der Konfigurationsname).

### 6. Bericht

Je Änderung **Datei und Zeile**, die Belege (`rwi_nachhol` in 47 Aufräum-Blöcken, Build 0/0,
Testzahl), die gewählte UUIDv5-Umsetzung, jede eigene Entscheidung als `[ENT]` und die Zahl der
geänderten Dateien. Offene Punkte für `12-06B` am Ende kurz auflisten.
