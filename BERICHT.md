# Rückmeldung von Zoo Code

Kennung: MYS-06-20
Status: FERTIG

Geänderte Dateien:
- `uistructure.md` (Fassung 0.16, Stand 27.12.2026; § 3, § 5.2/§ 5.4/§ 5.5/§ 5.7, § 11, § 12, neuer § 16; `sperreId` angeglichen)
- `db/mys-schema.sql` (Tabelle `thema` nach datastructure.md § 27 ergänzt)
- `tests/Mys.Tests/*.cs` (39 Aufräum-Blöcke um `thema` erweitert)
- `src/Mys.Core/ThemaRegeln.cs` (neu)
- `src/Mys.Data/ThemaRepository.cs` (neu)
- `src/Mys.Data/ThemaAblaeufe.cs` (neu)
- `src/Mys.Data/BeitragAblaeufe.cs` (Thema-Zuordnung beim Anlegen/Bearbeiten)
- `src/Mys.Data/BeitragRepository.cs` (`thema_id` beim Bearbeiten)
- `src/Mys.Data/BeitragVerlaufAblaeufe.cs` (`thema_id`, `thema_name` im Kopf)
- `src/Mys.Data/DependencyInjection.cs` (ThemaRepository/ThemaAblaeufe registriert)
- `src/Mys.Web/BeitragEndpunkte.cs` (`thema` in Anfragen, 400 bei ungültigem Thema)
- `src/Mys.Web/ThemaEndpunkte.cs` (neu, `GET /api/mys/v1/themen/{themaId:guid}`)
- `src/Mys.Web/DependencyInjection.cs` (ThemaEndpunkte registriert)
- `src/Mys.Web/wwwroot/schreiben.html`, `schreiben.js` (Feld „Thema (freiwillig)“)
- `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js` (Thema-Verweis auf A7, Bearbeiten-Feld)
- `src/Mys.Web/wwwroot/thema.html`, `thema.js` (neu, A7)
- `tests/Mys.Tests/ThemaEndpunktTests.cs` (neu)
- `tests/Mys.Tests/OberflaecheTests.cs` (A7-Pfade, Oberflächentest, Prüffall 409)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435): 330 gesamt, 330 erfolgreich, 0 übersprungen.
- Abnahmefälle aus dem Auftrag als Tests abgedeckt (Anlegen/Bearbeiten mit Thema, Themenseite über zwei Orte, 404, keine Konto-Kennung, kein RWI-Aufruf, Oberfläche A4/A3/A7, Prüffall „Sperren besteht bereits“ 409).

Noch nicht geprüft:
- Geräteproben (echter Browser, 320–430 CSS-Pixel, Tastatur/Screenreader) wurden nicht ausgeführt; nur Auslieferung und Skriptinhalte geprüft.

Blockierende Frage:
- keine
