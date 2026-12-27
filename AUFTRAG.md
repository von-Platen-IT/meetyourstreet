# Auftrag an Zoo Code

Kennung: MYS-08-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08b · Auslieferung verkleinern, NFA-03 erreichen und neu messen (NFA-03; Nebenprobe NFA-01)

Rolle: Änderung + Messung. **MYS-08-01 ist geprüft und bestanden** (Umfang eingehalten, Bau selbst nachgefahren 0/0, Bericht ehrlich). Der Messlauf hat **NFA-03 verfehlt**: 452.119 Bytes ohne Bilder, 7,02–7,04 s bei 50.000 Bytes/s (Soll ≤ 200 KB und ≤ 1 s). Dieses Paket bringt NFA-03 in Ordnung und misst neu. **Kein Umbau der Oberfläche** — kleinste Mittel zuerst, das Verhalten im Browser bleibt vollständig (der Echtzeit-Hinweis kommt weiterhin).

Entscheidungen E-MYS-109 und E-MYS-110 in `docs/entscheidungen.md` sind Grundlage.

### Ziel

1. **Antwortkompression** (Brotli/Gzip) für die statisch ausgelieferten Startseitendateien einschalten — mit Rahmenwerk-Mitteln (kein neues Fremdpaket, keine fremde Adresse; NFA-04 muss eingehalten bleiben).
2. **Nicht zur ersten Anzeige nötige Skripte erst nach der ersten Anzeige laden**: SignalR/Echtzeit (die Hinweis-Funktion bleibt!) und Bootstrap-Bundle, sofern die Startseite es nicht wirklich braucht.
3. Erst **wenn 1 und 2 nicht reichen**, die Startseite selbst verkleinern (z. B. Bootstrap-CSS für die Startseite durch eine kleine eigene Anzeige-CSS ersetzen). Dann `uistructure.md` UI-02 mitziehen.

### Regeln (verbindlich)

- **Ehrlich und komprimiert messen:** `curl --compressed` (bzw. `Accept-Encoding: gzip, br`), weiterhin `curl --limit-rate 50000`, **5 Läufe**, Spanne berichten, Grund nennen. Skriptkopf mit Aufbau und Reproduktionsbefehl; das Skript muss beim zweiten Aufruf erneut durchlaufen (Prüfstand vorher neu aufsetzen).
- **Kompression belegen:** den `Content-Encoding`-Kopf der Antwort zeigen; Bytes **komprimiert und unkomprimiert** nennen.
- **Kein Schönrechnen:** Wird ein Ziel gerissen, den Ist-Wert offen nennen und den Grund nennen.
- **Nebenzahl NFA-01 (billig):** zusätzlich mit `?limit=50` (größte zulässige Seite; die Schnittstelle begrenzt `limit` auf 1..50) messen und die Spanne berichten; `limit=51` muss 400 liefern.
- Die örtlichen Bibliotheksdateien bleiben inhaltlich unverändert; falls vorkomprimierte Beidateien (`*.br`/`*.gz`) abgelegt werden, sind sie in `uistructure.md` UI-02 zu listen.

### Erlaubte Änderungen

`src/` (nur Auslieferung der Startseite: Kompressionseinschaltung, Ladezeitpunkt der Skripte), `src/Mys.Web/wwwroot/` (Skripte erst nach der ersten Anzeige laden; falls nötig eine kleine eigene CSS), `uistructure.md` (UI-02 mitziehen), `tests/Mys.Tests/` (je Änderung ein Prüffall), `messungen/` (neue Dateien), `BERICHT.md`.

**Keine** Änderung an `README.md`, `datastructure.md`, `db/`, `docs/01-mys-schnittstelle.md`, `artifacts/`, an Paketversionen, an der Verbraucherkopie (`~/mys-verbraucherprobe/buergerlobby`) oder am RWI. Keine neuen Tabellen, keine Schemaänderung.

### Abnahme

- `messungen/nfa-03-erste-anzeige-komprimiert.md` mit: Aufbau, Reproduktionsbefehl, Rohausgabe (5 Läufe, Spanne), `Content-Encoding`-Beleg (komprimiert **und** unkomprimiert), Ist-Soll-Vergleich, ehrliche Lesart. Das zugehörige Skript liegt daneben.
- `dotnet build Mys.slnx` grün (0 Warnungen, 0 Fehler) **und** `dotnet test --solution Mys.slnx` mit eigener Prüf-DB grün (Stand 375 erfolgreich, 0 Fehler — die Zahl steigt mit neuen Prüffällen; die Aufräum-Blöcke bleiben gleich). Werden neue Tabellen angelegt, bekommt **jeder** `DROP … CASCADE`-Block in `tests/Mys.Tests/*.cs` einen Eintrag.
- NFA-04 bleibt eingehalten (keine fremde Adresse in den ausgelieferten Startseitendateien).
- Die Startseite im Browser funktioniert unverändert (auch der Echtzeit-Hinweis); dafür ein Prüffall.
- Keine Geheimnisse, keine echten Daten, keine fremde Betreiberadresse in den Messdateien.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
