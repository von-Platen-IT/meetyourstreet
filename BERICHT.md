# Rückmeldung von Zoo Code

Kennung: MYS-08-11
Status: FERTIG

Geänderte Dateien: `messungen/rwi-messung.py` (neu), `messungen/rwi-messung.sh` (neu), `messungen/rwi-messung-rohausgabe.txt` (neu), `messungen/messlauf-lasttest.sh` (angepasst: `LASTTEST_RWI_ADRESSE`), `messungen/lasttest-rohausgabe.txt` (aktualisiert), `messungen/lasttest-api.log` (aktualisiert), `messungen/nfa-01-pinnwand-limit50-rohausgabe.txt` (neu), `docs/wp-08g-rwi-messung.md` (neu), `docs/08-abnahmeprotokoll.md` (§ 1 nur NFA-01 und NFA-02), `BERICHT.md`; Kopien unter `~/mys-verbraucherprobe/rwi/` und `~/mys-verbraucherprobe/lasttest/`.
Prüfung und Ergebnis: RWI-Kopie gebaut (0 Warnungen, 0 Fehler) und gegen eigene Probe-DB (`mys-probe-rwi-db`, Port 5438, `rwi`/`rwi_test`, ICU de-DE) gestartet. NFA-01 RWI-Anteil (5 Läufe): by-url 2,778–8,043 ms, PUT 5,386–29,866 ms, DELETE 4,702–7,173 ms, 0 Fehler (Soll ≤ 150 ms eingehalten). NFA-01 mys-Anteil erneut: 49,3–119,8 ms, `limit=51` HTTP 400. NFA-02 mit `MeetYourStreet__RwiAdresse`: Leser 0 Fehler, alle HTTP 200, 69,4–107,9 Anfragen/s, p50 1.763,6–2.520,7 ms; Schreiber 20,0–20,1 POST/s, 0 Fehler, alle HTTP 201, Gegenprobe 0 unveröffentlichte Testbeiträge. Aufräumen: alle `mys-probe-*` entfernt, Probe-RWI-Dienst beendet; `git status --short` in `~/webprojects/rwi` und `~/webprojects/buergerlobby` leer.
Noch nicht geprüft: Personen-/Geräteproben (äußere Grenzen), Einbau in `buergerlobby.org` (M28), Stufe 2/3; RWI-Anteil als Einzelaufruf, nicht unter paralleler Last.
Blockierende Frage: keine.
