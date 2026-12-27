# Rückmeldung von Zoo Code

Kennung: MYS-08-08
Status: FERTIG

Geänderte Dateien:
- `docs/06-betrieb-fuer-fremde.md` (§ 8 auf vorhandenen Stand; § 2 um `MYS_TEST_CONNECTION` ergänzt)
- `docs/08-abnahmeprotokoll.md` (§ 1 Zeile NFA-11 auf belegt)
- `docs/wp-09-pruefprotokoll.md` (Abschnitt WP-09d)
- `BERICHT.md`
- Kopie unter `~/mys-verbraucherprobe/fremdinstallation/mys` (außerhalb des Repos)

Prüfung und Ergebnis:
- Fremdinstallation in Kopie, eigene DB `mys_fremd`/`mys_fremd_test`, Container `mys-probe-db` Port 5436 (danach gestoppt und entfernt).
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION`: 387/387 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.
- Ortskatalog DE mit `--schema`: 222.364 Orte, 23.295 `ort_plz`, 4.445.336 Nachbarn.
- Startseite HTTP 200 (`Meine Nachbarschaft`); `GET /api/mys/v1/meta` → `{"mys":true,"rwi":false}`; `GET /api/mys/v1/orte?land=DE&name=Berlin` → 6 Treffer.
- A5-Gegenprobe ohne `MeetYourStreet__Heimatadresse`: Start verweigert mit `MeetYourStreet:Heimatadresse fehlt. Der Dienst verweigert den Start (A5).`
- NFA-11: Anleitung reichte bis auf eine Stelle aus (§ 2 ohne `MYS_TEST_CONNECTION`); nachgebessert.
- `git status --short` in `~/webprojects/mys`, `~/webprojects/buergerlobby`, `~/webprojects/rwi`: leer.
- E-MYS-116 in `docs/entscheidungen.md` vorhanden, nur geprüft.

Noch nicht geprüft:
- Keine.

Blockierende Frage:
- Keine.
