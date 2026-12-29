# Rückmeldung von Zoo Code

Kennung: MYS-09-02
Status: FERTIG

Geänderte Dateien: `src/Mys.Web/wwwroot/sw.js` (FASSUNG `v2` + Kommentarregel), `src/Mys.Web/wwwroot/{anmelden.html,anmelden.js,konto.html,konto.js,index.html,app.js}` (Auswahlfeld `suchart` entfernt, ein Suchfeld mit Ziffern-/Namenserkennung, Platzhalter „z. B. 41849 oder Wassenberg“), `src/Mys.Data/OrtRepository.cs` (`landkreis` = `admin3_name`, sonst `admin2_name`, in Suche/PLZ/Nachbarn), `tests/Mys.Tests/OrteEndpunktTests.cs` (Wassenberg mit `admin2_name` Regierungsbezirk Köln und `admin3_name` Kreis Heinsberg; Nachbarn-Fälle für beide Zweige), `docs/01-mys-schnittstelle.md`, `uistructure.md` (Fassung 0.24, Ortssuche, `landkreis`, UI-12-Pflichtregel), `BERICHT.md`.
Prüfung und Ergebnis: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank `mys_test_zoo` (Rolle `mys_test_zoo`, Container `mys-mys-db-1`, Port 5435): **392 gesamt, 392 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (7m 04s). `dotnet build Mys.slnx -c Release` 0/0; Einheit `mys-demo` neu gestartet (`active`, `meta` 200). Gegenproben: `curl /sw.js` → `var FASSUNG = 'v2';`; `GET /api/mys/v1/orte?land=DE&name=Wassenberg` und `...&plz=41849` → je ein Treffer `Wassenberg`, `plz:["41849"]`, `landkreis:"Kreis Heinsberg"`, `region:"Nordrhein-Westfalen"`; `grep -c suchart` in `anmelden.html`, `konto.html`, `index.html` = 0. `rwi-demo` und `mys_demo` unangetastet.
Noch nicht geprüft: Browser-Geräteprobe der Cache-Übernahme auf `v2` (nicht Teil der Gegenprobe).
Blockierende Frage: –
