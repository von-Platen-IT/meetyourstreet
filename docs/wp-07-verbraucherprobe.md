# WP-07 · Paketierung und echte Verbraucherprobe (M28)

**Kennung:** MYS-07-01 · **Stand:** 27.12.2026 · **Rolle:** Gerüst/Paket

## 1. Pakete (Teil A)

`dotnet pack Mys.slnx -c Release` erzeugt in `artifacts/` (gitignored):

| Paket | Fassung | sha256 |
|---|---|---|
| `ItKuemmerer.MeetYourStreet.Core.0.1.0.nupkg` | 0.1.0 | `a611c343837178c3982e38ee85f30972741f727e47a1aba8fc670149411593a6` |
| `ItKuemmerer.MeetYourStreet.Data.0.1.0.nupkg` | 0.1.0 | `2cb2d35da0d2ad51d6f4a0768ac0c06905b8812554e5e7efb6ca887a8aadcbc2` |
| `ItKuemmerer.MeetYourStreet.Web.0.1.0.nupkg` | 0.1.0 | `2e72adefa534ff8698ac2d55f72e9a748f7ddfa1d9ce3db9355396f14b9955be` |

Dazu je ein `.snupkg`. Die `.nuspec` tragen `<license type="expression">MIT</license>`, Version `0.1.0` und die Abhängigkeiten `Core → ItKuemmerer.Rwi.Core 0.1.0`, `Data → Core, Dapper 2.1.100, Npgsql 11.0.0`, `Web → Core, Data`.

**Stichprobe Paketinhalt:**

- `Web`: `lib/net10.0/Mys.Web.dll` + `.xml`, `staticwebassets/` mit allen Seiten (`index.html`, `beitrag.html`, `anmelden.html`, …), Skripten (`app.js`, `js/echtzeit.js`, `js/pwa.js`, …), `lib/` (Bootstrap, Alpine, SignalR), `icons/`, `manifest.webmanifest`, `sw.js`, `offline.html`; dazu die Static-Web-Assets-`.props` unter `build/`, `buildTransitive/`, `buildMultiTargeting/`.
- `Data`: nur `lib/net10.0/Mys.Data.dll` + `.xml` (Verwaltungscodes als Embedded Resource in der DLL). Keine Testdateien.
- `Core`: nur `lib/net10.0/Mys.Core.dll` + `.xml`.
- Keine `appsettings*`, keine Zugangsdaten, keine Betreiber-Domain, kein `bin/obj`-Ballast (Stichprobe per `unzip -l` und `grep` über die entpackten Pakete).

## 2. Fassade in mys (Teil A.3)

Für den Einbau fehlte eine gemeinsame Fassade; ergänzt wurde nur das Nötige:

- `src/Mys.Web/Einbau.cs` (neu): `AddMeetYourStreet(configuration)` prüft die Heimatadresse (A5) und ruft `AddMysData` + `AddMysWeb`; `UseMeetYourStreet()` setzt die Pfadbasis, sperrt `/api/mys/...` ohne Pfadbasis mit `404` und hängt die Oberfläche ein; `MapMeetYourStreet()` meldet die Endpunkte an.
- `src/Mys.Web/Oberflaeche.cs`: `Verdrahte(app, pfadbasis)` liefert die Oberfläche mit Pfadbasis nur unter dem Unterpfad aus (`UseWhen` auf `PathBase`); `/` wird ausdrücklich als `index.html` ausgeliefert, weil der Wirts-`WebRootFileProvider` (MapStaticAssets) keine Verzeichnisauflistung liefert.
- `src/Mys.Api/Program.cs`: nutzt die Fassade statt der Einzelaufrufe.
- `docs/01-mys-schnittstelle.md` § 9: Einbau und Konfigurationsschlüssel dokumentiert.

## 3. Kopie und Änderungen (Teil B)

Kopie: `~/mys-verbraucherprobe/buergerlobby` (per `rsync -a --exclude bin --exclude obj` aus `~/webprojects/buergerlobby`). Das Original wurde nicht angefasst.

Geänderte/neue Dateien in der Kopie:

| Datei | Änderung |
|---|---|
| `nuget.config` (neu) | Quellen `nuget.org`, `rwi-local` (`/home/bernd/webprojects/rwi/artifacts`), `mys-lokal` (`/home/bernd/webprojects/mys/artifacts`) |
| `src/Buergerlobby/Buergerlobby.csproj` (Zeilen 25–28) | `<PackageReference Include="ItKuemmerer.MeetYourStreet.Web" Version="0.1.0" />` |
| `src/Buergerlobby/Program.cs` (Zeile 8) | `using ItKuemmerer.MeetYourStreet.Web;` |
| `src/Buergerlobby/Program.cs` (Zeile 14) | `builder.Services.AddMeetYourStreet(builder.Configuration);` |
| `src/Buergerlobby/Program.cs` (Zeilen 145–146) | `app.UseMeetYourStreet();` und `app.MapMeetYourStreet();` nach `app.UseHttpsRedirection();` |

Konfiguration der Kopie (Umgebungsvariablen, lokale Probewerte):

- `MeetYourStreet__Heimatadresse=https://mys.test`
- `MeetYourStreet__Pfadbasis=/verein/mys`
- keine `MeetYourStreet__RwiAdresse` (RWI-Ausfall ist der erwartete Zustand)
- `ConnectionStrings__Mys` auf die eigene frische Datenbank `mys_probe` im mys-Container (`127.0.0.1:5435`)
- `ConnectionStrings__Default` auf die eigene Bürgerlobby-Datenbank im Container `mys-probe-bl-db` (`127.0.0.1:5436`)
- `ASPNETCORE_URLS=http://127.0.0.1:5080`, `ASPNETCORE_ENVIRONMENT=Development`
- `ADMIN_EMAIL`/`ADMIN_PASSWORD` nur als lokale Probewerte für den Seeder (nicht im Repo)

## 4. Datenbanken und Container

- **mys:** Datenbank `mys_probe` in `mys-mys-db-1` (Port 5435), Schema aus `db/mys-schema.sql` eingespielt (`ON_ERROR_STOP=1`, ohne Fehler).
- **Bürgerlobby:** neuer Container `mys-probe-bl-db` (`postgres:17`, `127.0.0.1:5436`, eigener Name/Port), Datenbank `buergerlobby`; die Migrationen der Kopie liefen beim Start (`MigrateAsync`), danach der Seeder. Der Container wurde nach der Probe gestoppt.
- **Kopie:** lief auf `127.0.0.1:5080`, danach gestoppt. Original-Container (`buergerlobby-db-1`, `buergerlobby-pgadmin-1`) blieben unberührt.

## 5. HTTP-Proben gegen die laufende Kopie

| Pfad | Status | Inhalt/Bemerkung |
|---|---|---|
| `/` | 200 | Wirts-Startseite, Titel „Deine Stimme wird gehört – Bürgerlobby“ |
| `/verein/mys/` | 200 | mys-Oberfläche, Titel „Meine Nachbarschaft“ |
| `/verein/mys` | 200 | wie `/verein/mys/` |
| `/verein/mys/index.html` | 200 | mys-Oberfläche |
| `/verein/mys/app.js`, `/verein/mys/app.css` | 200 | mys-Skript/Stil |
| `/verein/mys/manifest.webmanifest` | 200 | mys-Manifest (`name: MeetYourStreet`) |
| `/verein/mys/sw.js`, `/verein/mys/offline.html` | 200 | mys-Service-Worker und Ersatzseite |
| `/verein/mys/lib/bootstrap/bootstrap.min.css`, `/verein/mys/lib/alpinejs/alpine.min.js`, `/verein/mys/lib/signalr/signalr.min.js` | 200 | lokale Bibliotheken |
| `/verein/mys/icons/icon-192.png` | 200 | mys-Icon |
| `/verein/mys/api/mys/v1/meta` | 200 | `{"mys":true,"rwi":false}` |
| `POST /verein/mys/api/mys/v1/realtime/negotiate` | 200 | Echtzeit-Hub unter der Pfadbasis |
| `/manifest.webmanifest`, `/sw.js`, `/app.js` | 404 | kein mys-Pfad auf `/` |
| `/api/mys/v1/meta`, `POST /api/mys/v1/realtime/negotiate` | 404 | mys-API ohne Pfadbasis gesperrt |
| `/Account/Login` | 200 | Wirts-Anmeldung |
| `/Account/ForgotPassword` | 200 | Wirts-Passwortweg |
| `/Home/Privacy` | 200 | Wirts-Seite |

Die Kopie hat keine eigene Registrierungsseite (`/Account/Register` → 404, auch im Original); geprüft sind daher Anmeldung und Passwortweg. Kein Route-Konflikt mit den Wirts-Controllern.

## 6. Rückbaubarkeit

- **Ohne mys-Aufrufe:** In der Kopie wurden `using`, `AddMeetYourStreet`, `UseMeetYourStreet` und `MapMeetYourStreet` entfernt, neu gebaut und ohne `MeetYourStreet`-Konfiguration gestartet: `/` → 200, `/Account/Login` → 200, `/verein/mys/` → 404, `/verein/mys/api/mys/v1/meta` → 404. Die Kopie startet also ohne mys weiter. Danach wurde der eingebaute Stand wiederhergestellt.
- **Befund A5:** Mit eingebauter Fassade, aber ohne `MeetYourStreet:Heimatadresse`, verweigert der Start mit `MeetYourStreet:Heimatadresse fehlt. Der Dienst verweigert den Start (A5).` Für einen dauerhaften Rückbau in Produktion muss der Wirt die drei Aufrufe entfernen oder hinter einen eigenen Schalter legen; die Heimatadresse ist Pflicht, sobald die Fassade aufgerufen wird.

## 7. Original unberührt

- `git -C ~/webprojects/buergerlobby status --short` → leer.
- `git -C ~/webprojects/buergerlobby log -1 --oneline` → `e42741d Impressum & Datenschutz: Geschaeftssitz nach Wassenberg-Orsbeck umgemeldet (Gewerbe umgemeldet)` (unverändert).

## 8. Kurzrezept für den Einbau in Produktion

1. Paketquelle auf die mys-Pakete zeigen lassen (oder die `.nupkg` in eine lokale Quelle legen) und `ItKuemmerer.MeetYourStreet.Web` 0.1.0 referenzieren; `Data` und `Core` kommen transitiv.
2. Eigene mys-Datenbank anlegen und `db/mys-schema.sql` einspielen; `ConnectionStrings:Mys` setzen. Keine gemeinsame Datenbank mit dem Wirt.
3. In `Program.cs`:
   - `builder.Services.AddMeetYourStreet(builder.Configuration);`
   - früh in der Pipeline (vor Routing und vor den statischen Inhalten des Wirts): `app.UseMeetYourStreet();`
   - `app.UseRateLimiter();` (falls der Wirt die Drosselung nicht schon einhängt)
   - `app.MapMeetYourStreet();`
4. Konfiguration im Abschnitt `MeetYourStreet:`: `Heimatadresse` (Pflicht), `Pfadbasis` (z. B. `/verein/mys`), optional `RwiAdresse`, Drosselungswerte und Betreiberangaben. Ohne `RwiAdresse` startet mys und meldet RWI-Ausfall.
5. Keine Änderung an den Wirts-Routen nötig; mys belegt nur die Pfadbasis. Die Wurzel und die Wirts-Pfade bleiben frei.

## 9. Offene Punkte

- **Rückbau:** siehe Befund A5; ein Schalter im Wirt ist nicht Teil dieses Pakets.
- **NuGet-Cache:** Bei unveränderter Version 0.1.0 verwendet `dotnet restore` sonst die zwischengespeicherte Fassung; für die Probe wurde der lokale Paket-Cache der drei mys-Pakete geleert. In Produktion mit fester Fassung einmalig einspielen.
- **Echte Browser-/Geräteprobe:** nicht Teil dieses Pakets (T-08/T-09/T-10 bleiben offen).
- **Registrierung:** Die Kopie von Bürgerlobby hat keine Registrierungsseite; geprüft sind Anmeldung und Passwortweg.
