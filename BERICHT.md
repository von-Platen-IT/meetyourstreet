# Rückmeldung von Zoo Code

Kennung: MYS-06-33
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Web/wwwroot/initiative.html`, `src/Mys.Web/wwwroot/initiative.js` (A10: SignalR/echtzeit.js geladen, `board` + `mys:abgleich`, gebündeltes Nachladen, 401/403 leert Anzeige)
- `src/Mys.Web/wwwroot/termine.html`, `src/Mys.Web/wwwroot/termine.js` (A11: `calendar` + `mys:abgleich`, `datenLaden(true)`, 401/403 leert Anzeige)
- `src/Mys.Web/wwwroot/terminwahl.html`, `src/Mys.Web/wwwroot/terminwahl.js` (A10-Terminwahl: `calendar`/`poll` + `mys:abgleich` mit `initiativeLaden`/`wahlLaden`, gebündelt, 401/403 leert Anzeige)
- `uistructure.md` (neue Zeile UI-10 in § 10)
- `tests/Mys.Tests/OberflaecheTests.cs` (Pfadlisten um `/terminwahl.html`, `/terminwahl.js` ergänzt; Echtzeit-Ansichtstest um A10/A11/A10-Terminwahl erweitert; neuer Test `EchtzeitAnsichtenReagierenAufBereicheUndAbgleich`)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435, `MYS_TEST_CONNECTION` gesetzt): 360 bestanden, 0 fehlgeschlagen, 0 übersprungen.

Noch nicht geprüft:
- Echte Wiederverbindung, Statusanzeige und Mehrfenster-Abgleich im Browser sind automatisiert nicht prüfbar und hier nicht als bestanden behauptet.
- Browsernachweise T-02, T-04, T-05 gehören zu WP-06e (echtes Gerät) und wurden hier nicht ausgeführt.

Blockierende Frage:
- keine
