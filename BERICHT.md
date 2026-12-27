# Rückmeldung von Zoo Code

Kennung: MYS-06-35
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Web/wwwroot/sw.js` (neu)
- `src/Mys.Web/wwwroot/offline.html` (neu)
- `src/Mys.Web/wwwroot/js/pwa.js` (ergänzt: relative Registrierung nur bei sicherem Ursprung, Fassungshinweis, Abschalt-Hilfsroutine)
- `uistructure.md` (nur neue Zeile UI-12 in § 10)
- `tests/Mys.Tests/PwaOfflineTests.cs` (neu)
- `BERICHT.md`

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435): 373 gesamt, 373 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.
- Neue Prüffälle `PwaOfflineTests` (5): `GET /sw.js` 200 mit `offline.html`, `mys-app-`, ohne `http://`/`https://`, ohne `/_content/`, ohne `/api/`-Eintrag und ohne HTML-Ansichtsseiten in der Positivliste; `GET /offline.html` 200 mit „Erneut versuchen", ohne fremde Adressen und ohne Bootstrap/Alpine; `js/pwa.js` mit `serviceWorker.register`, `'sw.js'`, `isSecureContext`, ohne `/_content/`; Fassungshinweis (`waiting`/`updatefound`/„Aktualisieren") und `unregister`; Gegenprobe: keine Ansicht registriert selbst oder erzwingt Neuladen, `skipWaiting()` nur im `message`-Handler, Ersatzseite nur im `catch`-Zweig, keine Statusprüfung auf 4xx/5xx.

Noch nicht geprüft:
- Echtes Trennen des Netzes mit laufendem Hintergrunddienst, Serverfehler 500 im echten Betrieb und Fassungswechsel ohne Textverlust sind automatisiert nicht prüfbar und hier offen benannt.
- Die Gerätefälle T-08/T-09 gehören zur Einbauprobe WP-06e und werden hier nicht als bestanden behauptet.

Blockierende Frage: keine.
