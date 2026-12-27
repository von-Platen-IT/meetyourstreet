# Auftrag an Zoo Code

Kennung: MYS-08-11
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08g · RWI-Anteil messen: NFA-01 (RWI-Aufruf) und der vollständige Schreibweg (NFA-02)

Rolle: **Messung + Nachweis + Dokument**. **MYS-08-10 ist geprüft und bestanden** (WP-08f): die Engstelle ist bemessen (Postgres `-c max_connections=300`, `Maximum Pool Size=250`), 200 gleichzeitige Leser werden ohne Ausfall bedient (0 Fehler, alle HTTP 200, 68,4–107,8 Anfragen/s, p50 1.785–2.576 ms), NFA-02 steht in `docs/08-abnahmeprotokoll.md` § 1 auf `belegt (mys-Anteil)`, `docs/06-betrieb-fuer-fremde.md` § 6 nennt die Ausbaustufe-Einstellungen als Pflichtangabe, die § 4 NFA-02-Zeile ist richtiggestellt.

Offen bleiben zwei Messlücken, die **einen echten RWI** brauchen — bisher stand in § 1 „RWI-Webdienst läuft nicht“ und der Schreibweg endete ohne RWI bei jedem POST mit **503**:

1. **NFA-01, RWI-Anteil:** Der RWI-Aufruf soll **≤ 150 ms** dauern (README § 7.1). mys spricht das RWI über `GET /api/v1/rwi/by-url?url=…`, `PUT /api/v1/rwi` und `DELETE /api/v1/rwi/{kennung}` an (`src/Mys.Web/Rwi/HttpRwiZugriff.cs`).
2. **NFA-02, vollständiger Schreibweg:** 20 Beitragseingänge je Sekunde sollen bis **HTTP 201** (Zustand `veroeffentlicht`) durchlaufen, nicht nur bis zur lokalen Sicherung mit 503.

**Der RWI wird ausschließlich als KOPIE unter `~/mys-verbraucherprobe/rwi/` gestartet. Das Original `~/webprojects/rwi` und `~/webprojects/buergerlobby` dürfen nicht berührt werden (keine Dateiänderung, kein Container aus dem Original, keine Git-Befehle dort). Kein Eingriff in `src/`, `tests/`, `db/` dieses Projekts. Keine neue Tabelle, keine Migration.**

### Ziel

1. **Kopie des RWI anlegen:** per `rsync -a --delete --exclude bin --exclude obj --exclude .git --exclude .env ~/webprojects/rwi/ ~/mys-verbraucherprobe/rwi/` (die fremde `.env` wird **ausgeschlossen**, damit kein fremdes Geheimnis kopiert wird). In der Kopie eine **neue, eigene** `.env` mit selbst gewählten lokalen Probe-Zugangsdaten anlegen.
2. **Eigene Probe-Datenbank für das RWI:** eigener Postgres-Container mit Präfix `mys-probe-` und eigenem Port (nicht 5432, nicht 5434, nicht 5435, nicht 5437), Datenbank `rwi`, Schema aus `db/rwi-schema.sql` der Kopie (`docker exec … psql -U … -d rwi -v ON_ERROR_STOP=1 < db/rwi-schema.sql`). Die Initdb-Parameter aus dem RWI-`compose.yaml` übernehmen (`--encoding=UTF8 --locale-provider=icu --icu-locale=de-DE`), weil das Indexverhalten davon abhängt.
3. **RWI-Dienst starten:** aus der Kopie `dotnet run --project src/Rwi.Api` im Hintergrund, `Rwi__Verbindung` auf die eigene Probe-Datenbank, `Rwi__TestVerbindung` ebenso auf eine eigene Prüf-DB (nicht die Probe-DB). Der RWI ist kein Teil dieses Projekts — nur starten, **nicht** ändern.
4. **RWI-Anteil messen (NFA-01):** mit einem Messwerkzeug unter `messungen/` (angelehnt an `lasttest.py`) je **fünf Läufe** und **Spanne** berichten: `GET /api/v1/rwi/by-url?url=…` (Kennung auflösen), `PUT /api/v1/rwi` (Karte anlegen: `url`, `time` = `von`/`bis` als Unix-Sekunden, `location` = `lat`/`lon`), `DELETE /api/v1/rwi/{kennung}` (widerrufen). Erwartet werden laut RWI-Leistungszielen Größenordnungen **unter 1 ms** je Kernabfrage (nur zur Einordnung; der gemessene Wert zählt).
5. **mys gegen die RWI-Kopie ansteuern:** `Mys.Api` mit gesetztem `MeetYourStreet__RwiAdresse` auf die RWI-Kopie (sonst gleicher Aufbau wie `messungen/messlauf-lasttest.sh`: Kopie `~/mys-verbraucherprobe/lasttest/mys`, Container `mys-probe-last-db` Port 5437, DB `mys_last`, 1.000 veröffentlichte Beiträge). **NFA-01 (mys):** Pinnwand-Lesen erneut, mys-Anteil **plus** jetzt tatsächlich erreichbarem RWI-Aufruf. **NFA-02 (vollständiger Schreibweg):** die Leser- und Schreibermessung aus `messungen/messlauf-lasttest.sh` erneut fahren, nun mit RwiAdresse — **Erwartung:** Schreiber liefert **HTTP 201** und 0 Fehler, die Beiträge stehen auf `veroeffentlicht`; die Gegenprobe (unveröffentlichte Testbeiträge) muss entsprechend **0** sein.
6. **Rohausgabe sichern:** die Rohausgaben der RWI- und der mys-Messung unter `messungen/` ablegen (z. B. `messungen/rwi-messung-rohausgabe.txt`, `messungen/lasttest-rohausgabe.txt` aktualisieren, `messungen/lasttest-api.log`). Beide Messläufe müssen aus der Rohausgabe nachvollziehbar sein.
7. **Nachweis:** neues Protokoll **`docs/wp-08g-rwi-messung.md`** anlegen (Aufbau, Befehle, Messwerte je Durchlauf, Spannen, Ergebnis, Grenzen). Danach in `docs/08-abnahmeprotokoll.md` **§ 1** die Zeile **NFA-01** und die Zeile **NFA-02** auf den tatsächlichen Stand setzen:
   - NFA-01: mys-Anteil bleibt `belegt`; RWI-Anteil auf `belegt` **mit Wert und Fundstelle**, wenn das Soll (≤ 150 ms) erreicht ist — sonst `offen` mit gemessenem Wert und Grund.
   - NFA-02: wenn der vollständige Schreibweg mit RWI belegt ist, den Zusatz „vollständiger Schreibweg mit RWI **offen**“ streichen und `belegt` mit Fundstelle setzen; sonst `offen` mit Wert und der **nächsten** Engstelle (nicht schönrechnen).
   - Nur diese **zwei** Zeilen ändern; keine weitere Umfangsänderung in § 1.
8. **Aufräumen (gebündelt):** nach der Messung **alle** Probecontainer stoppen und entfernen (`mys-probe-*`), Probe-RWI-Dienst beenden. Kein Probecontainer bleibt zurück.
9. **`docs/entscheidungen.md`:** nichts ändern — Hermes führt die Datei. E-MYS-119 ist von Hermes bereits eingetragen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen“ ändern. **Kein** Eingriff ins RWI-Original, kein fremdes Projekt, gearbeitet wird ausschließlich in Kopien unter `~/mys-verbraucherprobe/`.
- **Kein Programmcode in `src/`, `tests/`, `db/`; keine neue Tabelle, kein Git-Befehl im Projekt.** Probecontainer nach der Messung **stoppen und entfernen**.
- **Keine Zugangsdaten, keine echten Betreiberangaben in den Dateien**; im Protokoll und in den Skripten nur Platzhalter (`Password=<lokales Probe-Passwort>`). Die fremde `.env` des RWI wird **nicht** kopiert.
- Nur Bezeichner nennen, die es wirklich gibt. Vor dem Schreiben gegen `src/Mys.Web/Rwi/HttpRwiZugriff.cs`, `src/Mys.Core/Rwi/IRwiZugriff.cs`, `messungen/messlauf-lasttest.sh`, `messungen/lasttest.py`, `docs/08-abnahmeprotokoll.md` § 1 und (in der RWI-Kopie) `db/rwi-schema.sql`, `docs/04-betrieb-und-deployment.md`, `compose.yaml` prüfen.
- **Wenn der RWI in der Kopie nicht startet** (Bau-, Datenbank- oder Paketfehler): die RWI-Anteile `offen` lassen und die **konkrete** Ursache im Protokoll und in § 1 nennen — kein erfundenes Ergebnis. Die mys-Seite allein (Leser/Schreiber ohne RWI) ist bereits belegt und muss nicht wiederholt werden, wenn die RWI-Kopie nicht läuft.
- **Grenze dieses Pakets:** die Personen- und Geräteproben (NFA-05-Personenteil, M20, M25/M26-Ernstfall, M43/M44/M46/M47/M48 im echten Browser/Gerät) und der Einbau in `buergerlobby.org` selbst (M28) bleiben **äußere Grenzen** (Bernd). Stufe 2/3 (M22, M24, M29–M31, M39–M42) ist **nicht** Teil dieses Auftrags. Ein Umbau der Anwendung (z. B. Verbindungswiederverwendung) ist **nicht** Teil dieses Auftrags.

### Erlaubte Änderungen

`messungen/` (neue und angepasste Messwerkzeuge und Rohausgaben für die RWI-Messung), `docs/wp-08g-rwi-messung.md` (neu), `docs/08-abnahmeprotokoll.md` (§ 1 Zeilen NFA-01 und NFA-02), `BERICHT.md`; die Kopien unter `~/mys-verbraucherprobe/rwi/` und `~/mys-verbraucherprobe/lasttest/` (außerhalb des Repos).

### Abnahme

- RWI-Anteil (NFA-01) mit **fünf Läufen** und **Spanne** berichtet (by-url, PUT, DELETE), Fundstelle im Protokoll.
- Vollständiger Schreibweg (NFA-02) mit RWI: **HTTP 201**, 0 Fehler, Gegenprobe 0 unveröffentlichte Testbeiträge — oder `offen` mit konkretem Grund.
- `docs/08-abnahmeprotokoll.md` § 1: **nur** die Zeilen NFA-01 und NFA-02 geändert, tatsächlicher Stand, keine Schönrechnung.
- Alle Probecontainer (`mys-probe-*`) entfernt; RWI-Original `~/webprojects/rwi` und `~/webprojects/buergerlobby` unberührt (leerer `git status --short`).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
