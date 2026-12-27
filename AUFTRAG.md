# Auftrag an Zoo Code

Kennung: MYS-08-09
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08e · Lasttest NFA-02 (200 gleichzeitige Leser, 20 Beitragseingänge je Sekunde)

Rolle: **Messung + Nachweis + Dokument**. **MYS-08-08 ist geprüft und bestanden** (WP-09d): `docs/06-betrieb-fuer-fremde.md` § 8 beschreibt den **vorhandenen** Stand (Umzugswerkzeug und Weiterleitungstabelle vorhanden, eigener Aufruf, Auslieferung durch den Dienst mit **301**, E-MYS-115), § 2 nennt die nötige Prüfdatenbank-Variable `MYS_TEST_CONNECTION` samt Meldung; die echte Fremdinstallation in der Kopie gelang **ohne Rückfrage** (eine Lücke in § 2 nachgebessert), **NFA-11** ist im Abnahmeprotokoll § 1 auf **belegt**. **WP-09 ist damit abgeschlossen (a–d).** Dieses Paket belegt die **letzte offene Stufe-1-Anforderung NFA-02** (README § 7.1). **Änderungen am RWI, an dessen Quelltext oder an einem fremden Projekt sind verboten.**

### Ziel

1. **Messen statt behaupten (NFA-02):** 200 gleichzeitige Leser und 20 Beitragseingänge je Sekunde gegen eine **eigene Instanz in einer Kopie** unter `~/mys-verbraucherprobe/lasttest/` (Kopie per `rsync -a --exclude bin --exclude obj --exclude .git`), **eigene** Datenbank (`mys_last`, Prüf-DB `mys_last_test`), **eigene** Container mit Präfix `mys-probe-` und eigenem Port — **nicht** `mys-mys-db-1`, **nicht** Port 5435/5436. Lesen: `GET /api/mys/v1/pinnwand` eines Ortes mit **1.000** veröffentlichten Beiträgen (auch `?limit=50`, wie bei NFA-01, E-MYS-110). Schreiben: `POST` eines Beitrags über die vorhandene Schnittstelle. Je Größe **fünf Durchläufe**, **Spanne** berichten (kleinster/größter Wert), nicht einen Einzelwert.
2. **RWI nicht berühren:** `MeetYourStreet__RwiAdresse` **nicht** setzen. Gemessen wird nur der **mys-Anteil** (lokale Ablage); der Dienst führt das RWI dann erwartungsgemäß als nicht erreichbar — das ist kein Fehler dieses Pakets. Kein Aufruf an einen dritten Server (NFA-04 gilt auch für den Lasttest).
3. **Werkzeug:** Lastskript(e) unter `messungen/` (Vorbild `messungen/nfa-01-pinnwand.sh`, `messungen/messlauf.sh`), mit `bash` aufrufbar, mit Anlegen und Rücksetzen der Testdaten. **Kein** Eingriff in `src/`, `tests/`, `db/`; **keine** neue Tabelle, **keine** Migration, **kein** Git-Befehl.
4. **Wird das Soll verfehlt:** nicht schönrechnen. Den gemessenen Wert offen nennen, die **Engstelle** benennen (z. B. Verbindungszahl, `limit`, fehlender Index) und die **kleinste Abhilfe** als **Vorschlag** beschreiben — **kein** Umbau in diesem Paket (erst messen, dann entscheiden). Die Zeile NFA-02 bleibt in diesem Fall `offen` mit gemessenem Wert und benannter Engstelle.
5. **Nachweise:** neuer Abschnitt in **`docs/wp-08e-lasttest-protokoll.md`** (neu) mit Aufbau, Befehl, Messwerten je Durchlauf, Spanne, Ursache und Grenzen; in `docs/08-abnahmeprotokoll.md` § 1 die Zeile **NFA-02** von `offen` auf den **tatsächlichen** Stand setzen mit Fundstelle (bei erreichtem Soll `belegt`, sonst `offen` mit Wert und Engstelle).
6. **Aufräumen (kleine Korrektur im selben Paket):** in `docs/08-abnahmeprotokoll.md` § 4 (Abnahmeempfehlung) ist die Zeile zu **NFA-11** veraltet — sie führt NFA-11 noch als `offen` („`docs/06-betrieb-fuer-fremde.md` fehlt noch; entsteht in WP-09“), obwohl § 1 sie seit MYS-08-08 als **belegt** führt. Diese **eine** Zeile richtigstellen; keine weiteren Umfangsänderungen in § 4.
7. **`docs/entscheidungen.md`**: E-MYS-117 ist von Hermes bereits eingetragen — nur prüfen, nicht doppelt anlegen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen“ ändern. **Kein** Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt; gearbeitet wird ausschließlich in der Kopie unter `~/mys-verbraucherprobe/`.
- **Kein Programmcode, keine neue Tabelle, kein Git-Befehl.** Probecontainer nach der Messung **stoppen und entfernen**.
- Keine Zugangsdaten, keine echten Betreiberangaben in den Dateien.
- Nur Bezeichner nennen, die es wirklich gibt. Vor dem Schreiben gegen `README.md` § 7.1 (NFA-02), `src/Mys.Api/Program.cs`, `messungen/` und die Konfigurationsschlüssel `MeetYourStreet__Heimatadresse`, `MeetYourStreet__RwiAdresse`, `ConnectionStrings__Mys`, `MYS_TEST_CONNECTION` prüfen.
- **Grenze dieses Pakets:** die Personen- und Geräteproben (NFA-05-Personenteil, M20, M25/M26-Ernstfall, M43/M44/M46/M47/M48 im echten Browser/Gerät) und der Einbau in `buergerlobby.org` selbst (M28) sind **äußere Grenzen** und bleiben Bernd. Stufe 2/3 (M22, M24, M29–M31, M39–M42) ist **nicht** Teil dieses Auftrags.

### Erlaubte Änderungen

`messungen/` (neue Skripte und Messdateien), `docs/wp-08e-lasttest-protokoll.md` (neu), `docs/08-abnahmeprotokoll.md` (Zeile NFA-02 in § 1 und die NFA-11-Zeile in § 4), `BERICHT.md`; die Kopie unter `~/mys-verbraucherprobe/lasttest/` (außerhalb des Repos).

### Abnahme

- NFA-02 mit **fünf Läufen** je Größe und **Spanne** berichtet; Aufbau, Befehl und Messwerte nachvollziehbar.
- Bei verfehltem Soll: Engstelle benannt und kleinste Abhilfe als Vorschlag (Zeile NFA-02 `offen` mit Wert); bei erreichtem Soll: Zeile **belegt** mit Fundstelle.
- `docs/08-abnahmeprotokoll.md` § 4: NFA-11-Zeile richtiggestellt, keine weitere Änderung.
- `~/webprojects/mys` (nur kopiert), `~/webprojects/buergerlobby` und `~/webprojects/rwi` unberührt (leerer `git status --short`).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
