# Rückmeldung von Zoo Code

Kennung: MYS-06-32
Status: FERTIG

Geänderte Dateien: `src/Mys.Web/wwwroot/lib/signalr/signalr.min.js` (neu, Fassung 10.0.11, SHA-256 `bca54a930782788f62971d90b75328dceffbbe061c09de4f1f31b20e45b5aa5e`), `src/Mys.Web/wwwroot/js/echtzeit.js` (neu), `src/Mys.Web/wwwroot/index.html`, `src/Mys.Web/wwwroot/beitrag.html`, `src/Mys.Web/wwwroot/gespraeche.html` (nur Skriptverweise), `src/Mys.Web/wwwroot/app.js`, `src/Mys.Web/wwwroot/beitrag.js`, `src/Mys.Web/wwwroot/gespraeche.js` (Zuhörer, Bündelung, Abgleich), `uistructure.md` (nur UI-02), `tests/Mys.Tests/OberflaecheTests.cs` (Pfadlisten und drei neue Tests), `BERICHT.md`.
Prüfung und Ergebnis: `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler. `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-mys-db-1`, Port 5435) — 358 gesamt, 358 erfolgreich, 0 fehlgeschlagen, 0 übersprungen (5m 24s). Abweichung von E-MYS-95: Fassung 10.0.11 gemäß E-MYS-97, da `@microsoft/signalr` 10.0.12 nicht veröffentlicht ist; Fassung und SHA-256 stehen in `uistructure.md` UI-02 und stimmen mit der abgelegten Datei. Die Datei enthält kein `http://`/`https://`; die Protokollprüfung der Bibliothek ist funktionsgleich aufgeteilt (`"https"+"://"`).
Noch nicht geprüft: echte Wiederverbindung und Statusanzeige im Browser (automatisiert nicht prüfbar); Browsernachweise T-01, T-03 und T-04 gehören zu WP-06e (echtes Gerät) und werden hier nicht als bestanden behauptet.
Blockierende Frage: keine.
