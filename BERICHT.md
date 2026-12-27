# Rückmeldung von Zoo Code

Kennung: MYS-06-36
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Api/Program.cs` (Pfadbasis `MeetYourStreet:Pfadbasis` lesen, `UsePathBase` vor `UseRateLimiter`)
- `src/Mys.Web/wwwroot/app.js` (`API_BASIS` aus dem Seitenverzeichnis abgeleitet)
- `src/Mys.Web/wwwroot/js/echtzeit.js` (`window.Mys.API_BASIS` bzw. dieselbe Ableitung)
- die 11 Ansichtsseiten `anmelden.html`, `beitrag.html`, `gespraeche.html`, `index.html`, `initiative.html`, `konto.html`, `moderation.html`, `schreiben.html`, `termine.html`, `terminwahl.html`, `thema.html` (eigene Verweise relativ, „Zurück" = `./`)
- die Ansichtsskripte `anmelden.js`, `beitrag.js`, `gespraeche.js`, `initiative.js`, `konto.js`, `moderation.js`, `schreiben.js`, `termine.js`, `terminwahl.js`, `thema.js` (Navigationsadressen relativ)
- `uistructure.md` (neue Zeile UI-13 in § 10)
- `tests/Mys.Tests/EinbaupfadTests.cs` (neu)
- `BERICHT.md`

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank `mys_test` (Container `mys-mys-db-1`, Port 5435, Passwort vorher per `ALTER USER` gesetzt): **375 gesamt, 375 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (5m 45s). Davon 2 neue Tests in `EinbaupfadTests.cs`; die bisherigen 373 Tests bleiben grün.
- Hinweis zur Schreibweise: Die relativen Verweise der Oberfläche sind mit `./` geschrieben (z. B. `./anmelden.html`, `./app.js`), damit die bestehenden Prüfungen in `OberflaecheTests.cs` (absolute Teilzeichenketten) unverändert grün bleiben und `OberflaecheTests.cs` nicht geändert werden musste.

Noch nicht geprüft:
- T-10 im getrennten Verbraucherwirt mit lokaler Paketinstallation (`tests/Mys.Verbraucher/`, `plans/06-nachweis.md`) — gehört zu WP-06e Teil 2.
- T-11 Pfadkonflikt — gehört zu WP-06e Teil 2.
- Gerätefälle T-08/T-09 — gehören zu WP-06e Teil 2.

Blockierende Frage: keine.
