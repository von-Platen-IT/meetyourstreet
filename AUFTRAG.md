# Auftrag an Zoo Code

Kennung: MYS-05-08
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 8: Eigenen Beitrag löschen (M09) — Datenhaltung: Löschfolge und Wiederholungsschutz

Rolle: Datenhaltung/Zugriff. WP-05 Teil 1–7 sind abgenommen (sichern, indexieren, veröffentlichen,
widerrufen, Abgleichlauf, Aushang anlegen, Antworten). Dieses Paket schließt den Vorgang „Eigenen
Beitrag löschen“ auf der Datenhaltungsebene: die Löschfolge (Widerruf mit Entfernen von Text und
Verfasserzuordnung, ZM5) und den befristeten Wiederholungsschutz (IDEMPOTENZ-01). **Kein**
HTTP-Endpunkt (**folgt Teil 9**), keine Oberfläche, kein SignalR, keine Änderung am RWI-Vertrag,
keine Migration beim Start.

**Vorab — Schritt 0:** `README.md` M09 und ZM5 (Löschen heißt **widerrufen** und **Text sowie
Verfasserzuordnung entfernen**); `datastructure.md` § 22 (`beitrag`) und § 26 (**Löschfolge**,
Tabelle **`anlege_schutz`**, IDEMPOTENZ-01, BEITRAG-01); `docs/01-mys-schnittstelle.md` § 2, Zeile
„Löschen/Widerrufen“ (bestätigt, E-MYS-38). Die Tabelle `anlege_schutz` ist in `datastructure.md`
§ 26 bereits definiert; `db/mys-schema.sql` fehlt sie noch. Bestehende Bausteine bleiben:
`BeitragAblaeufe.WiderrufenAsync` (Teil 4), `BeitragRepository.SichernAsync`, `LesenAsync`.
Es wird **kein** neuer Endpunkt und kein neues Feld erfunden.

**Erlaubte Änderungen (nur diese Dateien):**
- `db/mys-schema.sql` — **ergänzen** (sonst unverändert): die Tabelle `anlege_schutz` genau nach
  `datastructure.md` § 26 (Spalten `idempotenz_schluessel text PRIMARY KEY`, `gueltig_bis timestamptz
  NOT NULL`) und ein Index für die Bereinigung
  `CREATE INDEX ix_anlege_schutz_gueltig_bis ON anlege_schutz (gueltig_bis);`. Keine andere Tabellen-
  oder Spaltenänderung.
- `tests/Mys.Tests/*.cs` — **ausschließlich** die vorhandene DROP-Zeile in `SchemaAnwendenAsync`
  (der `DROP TABLE IF EXISTS …`-Befehl) um `anlege_schutz` erweitern, sonst **unverändert**.
- `src/Mys.Data/BeitragRepository.cs` — **erweitern** (sonst unverändert):
  - `SichernAsync`: die Idempotenzprüfung zusätzlich gegen `anlege_schutz` richten — steht der
    Schlüssel dort (innerhalb der Frist), ist es ein **neutraler Konflikt**
    (`BeitragKonfliktException`), ohne Beitragskennung und ohne neuen Beitrag.
  - `LoeschenAsync(beitragId, jetzt)`: die Löschfolge in **einer** Transaktion (siehe Vorgabe).
  - `AnlegeSchutzBereinigenAsync(jetzt)`: abgelaufene Nachweise (`gueltig_bis <= jetzt`) löschen.
- `src/Mys.Data/BeitragAblaeufe.cs` — **erweitern** (sonst unverändert): eine Methode
  `LoeschenAsync(beitragId, verfasserKontoId, cancellationToken)` (Name frei), die
  1. den Beitrag lädt (`BeitragRepository.LesenAsync`); unbekannt → Fehlerwert „nicht gefunden“,
  2. den Verfasser prüft: nur wenn `verfasser_konto_id` dem aufrufenden Konto entspricht → löschen;
     ein anderer Verfasser → Fehlerwert „nicht erlaubt“ (keine Änderung),
  3. bereits `widerrufen`/`geloescht` → Erfolg ohne weitere Änderung (idempotent),
  4. sonst `BeitragRepository.LoeschenAsync` und anschließend `WiderrufenAsync` aufruft,
  5. ein Ergebnis mit Kennzeichen „gelöscht/bereits gelöscht“ und Fehlerart
     (`Keiner`, `NichtGefunden`, `NichtErlaubt`) liefert (eine eigene, gleichwertige Form — die
     Fehlerart-Aufzählung `BeitragAnlegenFehler` darf um `NichtErlaubt` erweitert werden).
- `tests/Mys.Tests/BeitragLoeschenTests.cs` — **neu**, echte Prüfdatenbank und
  `WebApplicationFactory<Program>` bzw. direkte Repository-/Ablaufprüfung wie `BeitragTests.cs`;
  die RWI-Naht über das Test-Doppel (`IRwiZugriff`, Vorlage `RwiDoppel` aus
  `BeitragVeroeffentlichungTests.cs`). Beispiel und Gegenbeispiel je Fall.
- `docs/beitrag-teil8-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit
  Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein HTTP-Endpunkt, keine Route, keine Änderung an `src/Mys.Web` (kein
`BeitragEndpunkte.cs`), `src/Mys.Api`, `src/Mys.Core` (nur lesen), `README.md`, `datastructure.md`,
`uistructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md`, `docs/01-mys-schnittstelle.md`,
`docs/beitrag-teil*-protokoll.md` (die alten); keine Änderung am RWI-Vertrag; keine Migration beim
Start; kein Hintergrunddienst/Timer; keine Löschfristen erfinden (INITIATIVE-01 bleibt `[OFF]`).

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-38):**
- **Löschen = Widerruf in mys:** `zustand = widerrufen`, `widerrufen_am = jetzt`, `text` und
  `verfasser_konto_id` werden **geleert** (ZM5), `zuletzt_geaendert_am = jetzt`. `widerruf_status =
  ausstehend`, wenn eine `rwi_kennung` vorhanden ist, sonst `nicht_erforderlich`. Der RWI-Widerruf
  läuft unverändert über `WiderrufenAsync` (Teil 4).
- **Wiederholungsschutz (IDEMPOTENZ-01):** beim Löschen wandert der aktive `idempotenz_schluessel`
  aus `beitrag` in die Tabelle `anlege_schutz` (`gueltig_bis = jetzt + 24 Stunden`); in `beitrag`
  wird `idempotenz_schluessel` geleert. Während der Frist liefert derselbe Schlüssel beim Anlegen
  einen **neutralen Konflikt** (kein Text, kein Kontobezug, keine Kennung). Nach Ablauf ist der
  Schlüssel frei; `AnlegeSchutzBereinigenAsync` räumt abgelaufene Nachweise weg. Keine Verlängerung
  bei Wiederholung.
- **Nur eigener Beitrag:** das aufrufende Konto muss der Verfasser sein; sonst keine Änderung.
- **Antworten bleiben erhalten** (BEITRAG-01): der gelöschte Elternbeitrag wird beim Lesen durch
  einen neutralen Platzhalter ersetzt (kein Text, kein Verfasser); keine Wiederherstellung.
- Keine Löschfrist erfunden; die Schutzfrist von 24 Stunden ist die einzige Frist.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `README.md` M09 + ZM5; `datastructure.md` § 22 und § 26;
   `db/mys-schema.sql` (Tabelle `beitrag`); `src/Mys.Data/BeitragRepository.cs`;
   `src/Mys.Core/BeitragRegeln.cs`; `src/Mys.Data/BeitragAblaeufe.cs`;
   `tests/Mys.Tests/BeitragTests.cs`; `tests/Mys.Tests/BeitragVeroeffentlichungTests.cs`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
   (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** bisherige 206 Tests bleiben grün; neue Tests grün (Gesamtzahl steigt um die neuen):
- Löschen eines eigenen, veröffentlichten Beitrags → `zustand = widerrufen`, `widerrufen_am` gesetzt,
  `text` leer, `verfasser_konto_id` leer, `idempotenz_schluessel` leer; eine Zeile in `anlege_schutz`
  mit `gueltig_bis = jetzt + 24 Stunden`; `widerruf_status` gesetzt; der Beitrag ist danach nicht mehr
  `veroeffentlicht` (Sichtbarkeit).
- Wiederholtes Löschen → keine weitere Änderung, kein Fehler (idempotent).
- Anderer Verfasser → Fehlerwert „nicht erlaubt“, keine Änderung.
- Unbekannter Beitrag → Fehlerwert „nicht gefunden“, keine Änderung, keine Zeile in `anlege_schutz`.
- Neuer `SichernAsync`-Versuch mit demselben Schlüssel während der Frist → neutraler Konflikt, kein
  neuer Beitrag.
- Nach Ablauf (`gueltig_bis` in der Vergangenheit) ist der Schlüssel wieder frei
  (`AnlegeSchutzBereinigenAsync`; danach gelingt ein neuer Beitrag mit demselben Schlüssel).
- Antworten auf den gelöschten Beitrag bleiben erhalten; Lesen des gelöschten Beitrags liefert keinen
  Text und keinen Verfasser (neutraler Platzhalter).
- `db/mys-schema.sql` enthält genau die neue Tabelle und den Index; jede Spalte stimmt mit
  `datastructure.md` § 26 überein.
- Kein Endpunkt, keine Route geändert; `src/Mys.Web`, `src/Mys.Core`, `README.md`,
  `datastructure.md`, `uistructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` und
  `docs/01-mys-schnittstelle.md` unverändert; in `tests/Mys.Tests/*.cs` ausschließlich die DROP-Zeile
  um `anlege_schutz` erweitert.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
