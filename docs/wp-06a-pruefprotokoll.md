# Prüfprotokoll WP-06a (Echtzeit)

Stand 27.12.2026 · Dieses Protokoll führt Hermes (Federführung); Zoo Code ändert es nicht. Je Paket:
Kennung, geprüfte Dateien, Gegenproben, Messwerte. Der Auftrag selbst steht in `AUFTRAG.md`, die
Rückmeldung des Agenten in `BERICHT.md`; hier steht, was Hermes **selbst** nachgeprüft hat.

## MYS-06-28 · WP-06a Teil 1: Echtzeitkanal, Empfänger und privater Hinweis (M43, M45) — BLOCKIERT am 27.12.2026, nicht abgenommen

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-28; `Freigabe: BEREIT`,
  Status **BLOCKIERT**, blockierende Frage vorhanden. Kein Widerspruch zwischen den Köpfen.
- **Änderungsumfang (belegt):** neu entstanden sind `src/Mys.Web/Realtime/EchtzeitHub.cs` (2404 B),
  `EchtzeitHinweise.cs` (3444 B), `EchtzeitVerbindungen.cs` (1260 B) — Zeitstempel 27.12.2026 06:31–06:32,
  Verzeichnis neu angelegt. Damit liegt der Kanal wie beauftragt in `Mys.Web` (V2), nicht in `Mys.Api`.
- **Ursache des Blocks (von Hermes in den Quellen geprüft, nicht aus dem Bericht übernommen):** die sechs
  genannten Fälle tragen die Assembly-weite Zusicherung
  `Assert.DoesNotContain(typeof(<Endpunkt>).Assembly.GetTypes(), t => t.Name.EndsWith("Hub", StringComparison.Ordinal))`
  mit `typeof(<Endpunkt>).Assembly` = `Mys.Web`. Fundstellen (aus dem laufenden Baum gelesen):
  `tests/Mys.Tests/MetaEndpunktTests.cs:210`, `OrteEndpunktTests.cs:288`,
  `TerminwahlFreigabeEndpunktTests.cs:466`, `InitiativeErgebnisEndpunktTests.cs:466`,
  `PinnwandEndpunktTests.cs:380`, `PinnwandFilterEndpunktTests.cs:369`. Da `Mys.Web/Realtime/EchtzeitHub.cs`
  existiert, **müssen** diese sechs Zusicherungen fehlschlagen. Die Fallnamen und die Zahl sechs stimmen mit
  dem Bericht überein; die Ursache ist damit bestätigt.
- **Vertragsprüfung:** `AGENTS.md` **V2** nennt SignalR ausdrücklich als Bestandteil von `Mys.Web`; **V4**
  verbietet nur einen zweiten Schreibweg. Kein Dokument verlangt eine hub-freie Assembly (`grep` über
  `AGENTS.md`, `README.md`, `plans/`, `docs/`). Das Vorbild für die richtige Abgrenzung steht bereits grün im
  Baum: `BeitragEndpunktTests.KeinSignalRInBeitragEndpunkten`, `BeitragAntwortTests.KeinSignalRInBeitragAntwortEndpunkten`
  (endpunktbezogen), ebenso protokolliert in `docs/beitrag-teil6-protokoll.md` und `docs/beitrag-teil7-protokoll.md`.
- **Nicht von Hermes reproduziert:** die Bau- und Prüfzahlen des Berichts (0 Warnungen/0 Fehler; 351 gesamt,
  345 erfolgreich, 6 fehlgeschlagen, 0 übersprungen) sowie die beiden neuen Fälle
  `PrivaterHinweisErreichtNurDenEmpfaenger` und `RechtewechselBeendetDieZustellung`. Der eigene Prüflauf
  (Bau und Prüfung mit eigener Prüfdatenbank) folgt bei der Abnahme von MYS-06-29, das die sechs Fälle
  berichtigt und damit erst einen vollständig grünen Stand herstellt.
- **Entscheidung:** **E-MYS-92** in `docs/entscheidungen.md` (Assembly-weite Hub-Abgrenzung entfällt, die
  sechs Fälle werden endpunktbezogen).
- **Folge:** **MYS-06-29** (Antwort- und Nachbesserungsauftrag): nur die sechs Testdateien ändern, Kanal
  unverändert lassen, Erwartung 351 grün.

## MYS-06-29 · WP-06a Teil 1b: die sechs Abgrenzungsprüfungen endpunktbezogen (M43, M45) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-29; `Freigabe: BEREIT`,
  `Auto-Weiter: JA`, Status **FERTIG**, blockierende Frage: keine. Kein Widerspruch zwischen den Köpfen.
- **Änderungsumfang (belegt):** `find . -newermt '-8 hours' … -printf '%TH:%TM %p\n' | sort` zeigt als
  jüngste Gruppe **06:55** genau die sechs beauftragten Dateien
  (`tests/Mys.Tests/MetaEndpunktTests.cs`, `OrteEndpunktTests.cs`, `TerminwahlFreigabeEndpunktTests.cs`,
  `InitiativeErgebnisEndpunktTests.cs`, `PinnwandEndpunktTests.cs`, `PinnwandFilterEndpunktTests.cs`).
  Unter `src/` wurde zur Auftragszeit nichts angefasst (jüngste `src/`-Änderung 06:38, aus MYS-06-28).
  Kein Eintrag unter `scripts/`.
- **Inhaltliche Prüfung (aus dem laufenden Baum gelesen, nicht aus dem Bericht übernommen):** alle sechs
  Fälle prüfen jetzt `typeof(<Endpunktklasse>)` auf Felder **und** Methoden — kein Feldtyp, kein
  Parametertyp und kein Rückgabetyp mit `Hub` oder `SignalR` im Typnamen; geprüfte Klassen:
  `MetaEndpunkte`, `OrteEndpunkte`, `TerminwahlEndpunkte`, `InitiativeEndpunkte`, `BeitragEndpunkte`
  (zweimal). Die Assembly-Abfrage ist entfallen: `grep -n Assembly` findet in den sechs Dateien nur noch
  `Assembly.GetExecutingAssembly()` für die Schemarressource, kein `typeof(...).Assembly`.
  Das Muster stimmt mit den bereits grünen Vorbildern
  `BeitragEndpunktTests.KeinSignalRInBeitragEndpunkten` und
  `BeitragAntwortTests.KeinSignalRInBeitragAntwortEndpunkten` überein.
- **Fallnamen und Fallzahl unverändert:** `OeffentlichkeitUndAbgrenzung`, `AbgrenzungKeinSignalRKeinRwiAufruf`
  (Orte), `AbgrenzungKeinSignalR` (Terminwahl), `AbgrenzungKeinSignalR` (Initiative),
  `AbgrenzungKeinSignalRKeinRwiAufruf` (Pinnwand), `ArtUndZeitraumFilterMitKeysetUndAbgrenzung`.
  Die übrigen Zusicherungen (Öffentlichkeit ohne Sitzung, `app.Rwi.Aufrufe == 0`, `IRwiZugriff`,
  Keyset- und Zeitraumfilter, Sperre) sind unverändert vorhanden.
- **Eigener Bau- und Prüflauf (Hermes, reproduziert):** `dotnet build Mys.slnx` → 0 Warnungen, 0 Fehler.
  `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435,
  Passwort vorher selbst per `ALTER USER` gesetzt) → **351 gesamt, 351 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen**. Die Zahlen des Berichts sind damit bestätigt.
- **Nachgeholt aus MYS-06-28:** die dort aufgeschobene Prüfung der beiden Kanalprüfälle
  `PrivaterHinweisErreichtNurDenEmpfaenger` und `RechtewechselBeendetDieZustellung` ist mit diesem Lauf
  erbracht; beide sind grün. `tests/Mys.Tests/EchtzeitTests.cs` bleibt die einzige Stelle der Kanalprüfung.
- **Abnahme:** bestanden. Kein Mangel. Der Kanal aus Teil 1 ist unverändert.
- **Bemerkung (nur gemeldet, nicht angeglichen):** die Tagesgrenze steht in `HERMES-ZOOCODE.md` mit **12**
  automatischen Starts, in `scripts/zoo_auto_weiter.py` als `TAGESGRENZE = 40`; `~/mys-ipc/state.json`
  weist für den 27.12.2026 **24** Starts aus. Die beiden Zahlen sind also uneinheitlich; `scripts/` gehört
  nicht in einen Zoo-Code-Paketumfang, deshalb keine Angleichung durch Hermes.
- **Folge:** **MYS-06-30** (Folgeauftrag): WP-06a Teil 2 — die Bereiche `board`, `calendar`, `poll` und
  API-05; Empfängerkreis in **E-MYS-93** entschieden.

## MYS-06-30 · WP-06a Teil 2: die Bereiche `board`, `calendar` und `poll`; API-05 füllen (M43, M45; E-MYS-91, E-MYS-93) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-30; `Freigabe: BEREIT`,
  `Auto-Weiter: JA`, Status **FERTIG**, blockierende Frage: keine. Kein Widerspruch.
- **Vorgeschichte:** der Auftrag musste zweimal neu gestartet werden (Loop am Vormittag; Protokoll
  `~/mys-ipc/auto.log`: „Schleife (8x keine Antwort …) abgebrochen“, „2. Haenger durch widerspruechliche
  Vorgabe (EchtzeitVerbindungen nicht aenderbar)“). Ursache war die im ersten Auftrag gesperrte, für
  `MeldeAnOrtAsync` aber benötigte Verbindungsliste. Nach Präzisierung (Entscheidung **E-MYS-94**: lesende
  Methode in `EchtzeitVerbindungen` erlaubt) lief der dritte Anlauf durch. Der erlaubte Umfang wurde damit
  bewusst um `EchtzeitVerbindungen.cs` (nur lesende Methode) erweitert.
- **Änderungsumfang (belegt):** `find . -newermt '-6 hours' … -printf '%TH:%TM %p\n'` zeigt als jüngste
  Gruppe **10:35–10:38** genau die beauftragten Dateien: `src/Mys.Web/Realtime/EchtzeitVerbindungen.cs`
  (nur `VerbundeneKontoIds`), `Realtime/EchtzeitHinweise.cs`, `src/Mys.Web/BeitragEndpunkte.cs`,
  `TerminEndpunkte.cs`, `TerminwahlEndpunkte.cs`, `tests/Mys.Tests/EchtzeitTests.cs`,
  `docs/01-mys-schnittstelle.md`. `EchtzeitHub.cs`, `DependencyInjection.cs` und `KontaktEndpunkte.cs`
  blieben unangetastet (jüngster Stand 06:31 aus MYS-06-28). Keine neue Tabelle, kein Schema, kein Paket,
  keine Oberfläche. (Die `scripts/`-Änderungen 09:04–10:34 sind Hermes-eigene Werkzeuge – `zoo_ipc.py`,
  `zoo_auto_weiter.py`, `zoo_haenger_wache.py` –, nicht Teil des Zoo-Code-Pakets.)
- **Inhaltliche Prüfung (aus dem laufenden Baum gelesen, nicht aus dem Bericht übernommen):**
  - `MeldeAnOrtAsync` prüft je Verbindung erneut Sitzung und Rechte über die **geteilte** private
    `GueltigesKontoAsync` (kein kopierter Code) und sendet nur an Konten mit `konto.OrtId == ortId`,
    je Konto einmal; Nutzlast genau `{ bereich }`. `PruefeBereich` gilt für beide Methoden
    (`inbox`/`board`/`calendar`/`poll`); `MeldeAsync` ist im Verhalten unverändert.
  - `BeitragEndpunkte`: `board` nur bei `Veroeffentlicht && Neu` (Anlegen/Antworten) bzw. `Geloescht`
    (Löschen); der Ausfallzweig (`503`, `unveroeffentlicht`) kehrt **vor** dem Hinweis zurück – kein Hinweis.
  - `TerminEndpunkte`: `calendar` bei `Neu` (Anlegen) bzw. `Geaendert` (Absagen), Ort aus `TerminEintrag.OrtId`;
    der Ausfall liefert `503`, bevor der Hinweis erreicht wird.
  - `TerminwahlEndpunkte`: `calendar` bei der Freigabe nur bei `Neu`; `poll` nach erfolgreicher Stimme an
    `InitiativeRepository.MitgliederAsync(wahl.InitiativeId)` über `MeldeAsync("poll", …)`.
  - `VerbundeneKontoIds()` ist rein lesend (`Distinct`, kein Schreiben).
  - `docs/01-mys-schnittstelle.md`: Fassung **0.16**, Stand 27.12.2026; Zeile **API-05** jetzt `[ENT]` mit der
    Zuordnung `inbox`/`board`/`calendar`/`poll`, Blockiert-Spalte `—`.
- **Eigener Bau- und Prüflauf (Hermes, reproduziert):** `dotnet build Mys.slnx` → **0 Warnungen, 0 Fehler**.
  `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435, Passwort
  vorher selbst per `ALTER USER` gesetzt) → **355 gesamt, 355 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**
  (351 + 4 = erwartet). Die vier neuen Fälle `OrtsbeitragMeldetBoardNurImEigenenOrt`,
  `NichtVeroeffentlichterBeitragMeldetKeinBoard`, `TerminfreigabeMeldetCalendar` und
  `StimmeMeldetPollNurAnMitglieder` prüfen Beispiel **und** Gegenbeispiel (anderer Ort, idempotente
  Wiederholung, RWI-Ausfall, Konto ohne Mitgliedschaft); Nutzlast genau ein Feld `bereich`.
- **Abnahme:** bestanden. Kein Mangel. Der Kanal aus Teil 1 ist im Verhalten unverändert.
- **Bemerkung (nur gemeldet, nicht angeglichen):** die Tagesgrenze steht in `HERMES-ZOOCODE.md` mit **12**,
  in `scripts/zoo_auto_weiter.py` als `TAGESGRENZE = 120`. Uneinheitlich; `scripts/` gehört nicht in einen
  Zoo-Code-Paketumfang, daher keine Angleichung durch Hermes.
- **Folge:** **MYS-06-31** (Folgeauftrag): WP-06b Teil 1 (Oberfläche, Anschluss und Abgleich) — örtliche
  SignalR-Browserdatei und der Echtzeitanschluss im Browser; Zielpfade aus `plans/06-echtzeit-pwa.md`.
  Empfängerkreis und Aufbau in **E-MYS-95** und **E-MYS-96** entschieden.
