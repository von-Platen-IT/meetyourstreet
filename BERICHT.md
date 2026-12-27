# Rückmeldung von Zoo Code

Kennung: MYS-08-10
Status: FERTIG

Geänderte Dateien: messungen/messlauf-lasttest.sh (Probeaufbau bemessen: Postgres `-c max_connections=300`, `Maximum Pool Size=250`), messungen/lasttest-rohausgabe.txt, messungen/lasttest-api.log, docs/wp-08e-lasttest-protokoll.md (§ 8), docs/06-betrieb-fuer-fremde.md (§ 6), docs/08-abnahmeprotokoll.md (§ 1 und § 4 Zeile NFA-02), BERICHT.md
Prüfung und Ergebnis: `bash messungen/messlauf-lasttest.sh` in der Kopie `~/mys-verbraucherprobe/lasttest/mys`; 200 gleichzeitige Leser: 5 Läufe, 0 Fehler, alle HTTP 200, 68,4–107,8 Anfragen/s, p50 1.785–2.576 ms, p95 2.194–4.213 ms; Schreiber 20,1 POST/s, 0 Fehler, ohne RWI alle 503, lokale Sicherung belegt (200 unveröffentlichte Testbeiträge). NFA-02 in § 1 auf `belegt (mys-Anteil); vollständiger Schreibweg mit RWI offen`; § 4 NFA-02-Zeile richtiggestellt. E-MYS-118 in `docs/entscheidungen.md` vorhanden, nicht doppelt angelegt. Probecontainer `mys-probe-last-db` entfernt; `buergerlobby` und `rwi` unberührt.
Noch nicht geprüft: vollständiger Schreibweg mit RWI (RWI nicht gesetzt, kein Fehler dieses Pakets); hohe Latenz p50 1,8–2,6 s als nächste Engstelle benannt (kein Umbau).
Blockierende Frage: keine
