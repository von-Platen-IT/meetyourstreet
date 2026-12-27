# Rückmeldung von Zoo Code

Kennung: MYS-08-09
Status: FERTIG

Geänderte Dateien:
- `messungen/lasttest.py`, `messungen/setup-lastdb.sh`, `messungen/lasttest-leser.sh`, `messungen/lasttest-schreiber.sh`, `messungen/messlauf-lasttest.sh` (neu)
- `messungen/lasttest-rohausgabe.txt`, `messungen/lasttest-schreiber-rohausgabe.txt`, `messungen/lasttest-api.log`, `messungen/lasttest-build.log`, `messungen/lasttest-ort-id.txt`, `messungen/lasttest-token.txt` (Messdateien)
- `docs/wp-08e-lasttest-protokoll.md` (neu)
- `docs/08-abnahmeprotokoll.md` (§ 1 Zeile NFA-02; § 4 Zeile NFA-11)
- `BERICHT.md`

Prüfung und Ergebnis:
- Lasttest in Kopie `~/mys-verbraucherprobe/lasttest/mys`, Container `mys-probe-last-db` (Port 5437, DB `mys_last`, Prüf-DB `mys_last_test`), API `127.0.0.1:5098`, `MeetYourStreet__RwiAdresse` nicht gesetzt; Container nach der Messung entfernt.
- Leser 200 gleichzeitig, `limit=50`, 5 Läufe: 0,0–5,9 Anfragen/s; in 4 von 5 Läufen 0 erfolgreiche Anfragen (Timeout), 5. Lauf p50 33.748 ms. **Soll verfehlt.**
- Schreiber 20/s, 5 Läufe: 20,0–20,1 POST/s, 0 Fehler, p50 8,1–8,8 ms; ohne RWI alle 503, lokale Sicherung belegt (200 unveröffentlichte Testbeiträge). Vollständiger Schreibweg mit RWI nicht gemessen.
- Engstelle: Npgsql Connection Pool Max Pool Size 100, pro Anfrage neue Verbindung (`MysDb.Oeffne`), Pool-Timeout 15 s. Kleinste Abhilfe als Vorschlag im Protokoll; kein Umbau.
- `docs/08-abnahmeprotokoll.md` § 1 NFA-02 auf `offen` mit Wert und Engstelle; § 4 NFA-11-Zeile richtiggestellt. E-MYS-117 in `docs/entscheidungen.md` vorhanden, nicht doppelt angelegt.
- `git status --short` in `~/webprojects/buergerlobby` und `~/webprojects/rwi`: leer. Kein Eingriff ins RWI, kein fremdes Projekt, keine Git-Befehle.

Noch nicht geprüft:
- RWI-Anteil des Schreibens (RWI nicht berührt, NFA-04).
- Dauerlast über Minuten, verteilter Lastgenerator, echter Browser.

Blockierende Frage:
- Keine.
