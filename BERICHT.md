# Rückmeldung von Zoo Code

Kennung: MYS-07-01
Status: FERTIG

Geänderte Dateien: `src/Mys.Web/Einbau.cs` (neu), `src/Mys.Web/Oberflaeche.cs`, `src/Mys.Api/Program.cs`, `docs/01-mys-schnittstelle.md` (§ 9), `docs/wp-07-verbraucherprobe.md` (neu); Pakete in `artifacts/` (gitignored); Kopie unter `~/mys-verbraucherprobe/buergerlobby` (`nuget.config` neu, `Buergerlobby.csproj` +4, `Program.cs` +4).
Prüfung und Ergebnis: `dotnet pack Mys.slnx -c Release` → Core/Data/Web 0.1.0 + snupkg, MIT, Inhalt stichprobenartig geprüft (Web mit `staticwebassets/`, keine Geheimnisse/Testdateien). `dotnet build Mys.slnx` → 0 Warnungen, 0 Fehler. `dotnet test --solution Mys.slnx` (eigene DB `mys_pruef`) → 375 gesamt, 375 erfolgreich, 0 fehlgeschlagen, 0 übersprungen. Verbraucherprobe in der Kopie (Port 5080, eigene DBs `mys_probe` und `mys-probe-bl-db`): `/` 200 (Wirt), `/verein/mys/` 200 (mys), `/verein/mys/api/mys/v1/meta` 200 `{"mys":true,"rwi":false}`, Manifest/SW/Skripte/Bibliotheken unter `/verein/mys/` 200, `/manifest.webmanifest`/`/sw.js`/`/app.js`/`/api/mys/v1/meta` 404, `/Account/Login` 200; Rückbau ohne mys-Aufrufe startet weiter (`/` 200, `/verein/mys/` 404). Original `~/webprojects/buergerlobby`: `git status --short` leer, `log -1` unverändert `e42741d`. Container `mys-probe-bl-db` und Kopie gestoppt.
Noch nicht geprüft: Echte Browser-/Geräteprobe (T-08/T-09/T-10); Rückbau mit eingebauter Fassade ohne Heimatadresse verweigert den Start (A5, als Befund dokumentiert); Bürgerlobby hat keine Registrierungsseite (nur Login/Passwortweg geprüft).
Blockierende Frage: –
