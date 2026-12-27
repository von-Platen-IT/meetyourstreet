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
