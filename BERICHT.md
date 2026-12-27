# Rückmeldung von Zoo Code

Kennung: MYS-06-26
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Web/InitiativeEndpunkte.cs` (Feld `terminwahl_id` in `InitiativeLesenAntwort`, nur für Mitglied/Leitung belegt, `null` ohne Wahl oder nach `verworfen`)
- `src/Mys.Web/wwwroot/terminwahl.html` (neu)
- `src/Mys.Web/wwwroot/terminwahl.js` (neu)
- `src/Mys.Web/wwwroot/initiative.html` (Verweis „Zur Terminwahl“ nur für Mitglied/Leitung)
- `src/Mys.Web/wwwroot/initiative.js` (`terminwahlAdresse()`)
- `uistructure.md` (Fassung 0.21, § 18, § 3, § 11, § 17.1)
- `docs/01-mys-schnittstelle.md` (Fassung 0.13, `terminwahl_id`, `freigeben`-Weg, Anfragefelder)
- `tests/Mys.Tests/TerminwahlOberflaecheTests.cs` (neu, 4 Prüffälle)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (eigene Prüfdatenbank, Container `mys-mys-db-1`, Port 5435): 345 gesamt, 345 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.

Noch nicht geprüft:
- Keine offenen Nachweise.

Blockierende Frage:
- Keine.
