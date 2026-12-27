# Rückmeldung von Zoo Code

Kennung: MYS-06-23
Status: FERTIG

Geänderte Dateien:
- src/Mys.Web/InitiativeEndpunkte.cs (neuer öffentlicher Lese-Endpunkt GET /api/mys/v1/initiativen/{initiativeId:guid}, ohne SitzungFilter; OptionaleKontoIdAsync nachgebaut)
- src/Mys.Web/wwwroot/initiative.html (neu, A10)
- src/Mys.Web/wwwroot/initiative.js (neu, A10)
- src/Mys.Web/wwwroot/beitrag.html (initiative_titel als Verweis auf /initiative.html?id=)
- src/Mys.Web/wwwroot/beitrag.js (403-Satz beim Gründen erweitert)
- uistructure.md (Fassung 0.19, § 17 neu, § 5.4/5.5/5.7/11/Kopf)
- docs/01-mys-schnittstelle.md (Fassung 0.10, Zeile „Initiative lesen“, Gegenrichtung)
- tests/Mys.Tests/InitiativeEndpunktTests.cs (InitiativeLesenOeffentlichMitMitgliedUndLeitung)
- tests/Mys.Tests/OberflaecheTests.cs (InitiativeOberflaeche_A10, EigenePfade, A3-Verweis)

Prüfung und Ergebnis:
- dotnet build Mys.slnx: 0 Warnungen, 0 Fehler.
- dotnet test --solution Mys.slnx (MYS_TEST_CONNECTION, Container mys-mys-db-1, Port 5435): 336 gesamt, 336 erfolgreich, 0 übersprungen.

Noch nicht geprüft:
- Keine Geräteprobe im Browser (320–430 CSS-Pixel, Tastatur, Kontrast); nur statische Auslieferung und Prüffälle.

Blockierende Frage:
- keine
