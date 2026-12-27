# Auftrag an Zoo Code

Kennung: MYS-08-10
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08f · Engstelle (Verbindungspool) bemessen und NFA-02 erneut messen

Rolle: **Messung + Nachweis + Dokument**. **MYS-08-09 ist geprüft und bestanden** (WP-08e): der Lasttest lief in einer Kopie, fünf Läufe je Größe mit Spanne, NFA-02 in `docs/08-abnahmeprotokoll.md` § 1 auf `offen` mit Wert und Engstelle, § 4 NFA-11-Zeile richtiggestellt. Ergebnis der Messung: **200 gleichzeitige Leser verfehlt** (Verbindungspool erschöpft: `Max Pool Size` 100 plus Postgres-Grenze `max_connections`), Schreibweg-mys-Anteil 20/s belegt. Jetzt wird die Engstelle **bemessen** (nicht umgebaut) und erneut gemessen. **Änderungen am RWI, an dessen Quelltext oder an einem fremden Projekt sind verboten.**

### Ziel

1. **Bemessen statt umbauen:** denselben Lasttest in der Kopie erneut fahren, aber den **Probeaufbau** für 200 gleichzeitige Verbindungen auslegen: Postgres im Probecontainer mit größerem `max_connections` starten (z. B. `-c max_connections=300`) und `Mys.Api` mit einer Verbindungszeichenfolge starten, die **`Maximum Pool Size`** passend hebt (z. B. `Maximum Pool Size=250`). **Kein** Eingriff in `src/`, `tests/`, `db/` in diesem Paket.
2. **Messen statt behaupten:** Lesen (`GET` der Pinnwand eines Ortes mit 1.000 veröffentlichten Beiträgen, `?limit=50`) mit **200 gleichzeitigen Lesern** und Schreiben (`POST`) mit **20 Beitragseingängen je Sekunde**, je Größe **fünf Läufe**, **Spanne** (kleinster/größter Wert) berichten. Rohausgabe in `messungen/`.
3. **RWI nicht berühren:** `MeetYourStreet__RwiAdresse` **nicht** setzen; gemessen wird nur der mys-Anteil. Die RWI-Anbindung bleibt erwartungsgemäß unerreichbar — kein Fehler dieses Pakets.
4. **Werkzeug:** die **vorhandenen** Skripte unter `messungen/` (`lasttest.py`, `setup-lastdb.sh`, `lasttest-leser.sh`, `lasttest-schreiber.sh`, `messlauf-lasttest.sh`) samt Messdateien; **keine** neue Tabelle, **keine** Migration, **kein** Git-Befehl.
5. **Nachweis:** `docs/wp-08e-lasttest-protokoll.md` um einen Abschnitt **„8. Erneute Messung nach Bemessung“** ergänzen (Aufbau mit den gewählten Einstellungen, Befehl, Messwerte je Durchlauf, Spanne, Ergebnis). In `docs/08-abnahmeprotokoll.md` § 1 die Zeile **NFA-02** auf den **tatsächlichen** Stand setzen: Soll erreicht → `belegt` mit Fundstelle; sonst `offen` mit Wert und der **nächsten** Engstelle (nicht schönrechnen).
6. **Ausbaustufe dokumentieren:** in `docs/06-betrieb-fuer-fremde.md` § 6 („Weitere Einstellungen“) die für die Ausbaustufe (NFA-02: 200 gleichzeitige Leser) nötigen Einstellungen als Pflichtangabe aufnehmen — Postgres `max_connections` und `Maximum Pool Size` in der Verbindungszeichenfolge, bemessen nach der erwarteten Gleichzeitigkeit. Kurz halten.
7. **Aufräumen (gebündelt):** in `docs/08-abnahmeprotokoll.md` § 4 die Zeile zu **NFA-02** richtigstellen — sie führt noch „kein Lasttest in Stufe 1 … schließt ein späterer Lasttest/WP-09“, obwohl der Lasttest (WP-08e) gelaufen ist. Nur diese **eine** Zeile; keine weitere Umfangsänderung in § 4.
8. **`docs/entscheidungen.md`:** E-MYS-118 ist von Hermes bereits eingetragen — nur prüfen, nicht doppelt anlegen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen“ ändern. **Kein** Eingriff ins RWI, kein fremdes Projekt; gearbeitet wird ausschließlich in der Kopie unter `~/mys-verbraucherprobe/lasttest/`.
- **Kein Programmcode in `src/`, `tests/`, `db/`; keine neue Tabelle, kein Git-Befehl.** Probecontainer nach der Messung **stoppen und entfernen**.
- Keine Zugangsdaten, keine echten Betreiberangaben in den Dateien.
- Nur Bezeichner nennen, die es wirklich gibt. Vor dem Schreiben gegen `src/Mys.Data/MysDb.cs`, `src/Mys.Data/DependencyInjection.cs`, `messungen/lasttest*.sh`, `docs/06-betrieb-fuer-fremde.md` § 6 und `docs/08-abnahmeprotokoll.md` prüfen.
- **Grenze dieses Pakets:** die Personen- und Geräteproben (NFA-05-Personenteil, M20, M25/M26-Ernstfall, M43/M44/M46/M47/M48 im echten Browser/Gerät) und der Einbau in `buergerlobby.org` selbst (M28) bleiben **äußere Grenzen** (Bernd). Stufe 2/3 (M22, M24, M29–M31, M39–M42) ist **nicht** Teil dieses Auftrags. Ein Eingriff in `src/` (z. B. Verbindungswiederverwendung) ist **nicht** Teil dieses Auftrags.

### Erlaubte Änderungen

`messungen/` (die vorhandenen Lasttest-Werkzeuge und Messdateien), `docs/wp-08e-lasttest-protokoll.md` (neuer Abschnitt 8), `docs/06-betrieb-fuer-fremde.md` (§ 6), `docs/08-abnahmeprotokoll.md` (§ 1 Zeile NFA-02 und § 4 Zeile NFA-02), `BERICHT.md`; die Kopie unter `~/mys-verbraucherprobe/lasttest/` (außerhalb des Repos).

### Abnahme

- NFA-02 mit **fünf Läufen** je Größe und **Spanne** berichtet; der bemessene Aufbau (Postgres `max_connections`, `Maximum Pool Size`) und der Befehl sind nachvollziehbar.
- Bei erreichtem Soll: Zeile **belegt** mit Fundstelle; sonst **offen** mit Wert und benannter **nächster** Engstelle.
- `docs/06-betrieb-fuer-fremde.md` § 6 nennt die Ausbaustufe-Einstellungen als Pflichtangabe.
- `docs/08-abnahmeprotokoll.md` § 4: NFA-02-Zeile richtiggestellt, keine weitere Änderung.
- `~/webprojects/mys` (nur kopiert), `~/webprojects/buergerlobby` und `~/webprojects/rwi` unberührt (leerer `git status --short`).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
