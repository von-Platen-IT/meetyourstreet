# Rückmeldung von Zoo Code

Kennung: MYS-06-37
Status: FERTIG

Geänderte Dateien:
- `tests/Mys.Verbraucher/**` (neu: `Mys.Verbraucher.slnx`, `Mys.Verbraucher.csproj`, `nuget.config`, `Program.cs`, `appsettings.json`, `wwwroot/index.html`, `wwwroot/sw.js`)
- `plans/06-nachweis.md` (neu)
- `BERICHT.md`
- `artifacts/` (erzeugt durch `dotnet pack`: `ItKuemmerer.MeetYourStreet.{Core,Data,Web}.0.1.0.nupkg`)

Prüfung und Ergebnis:
- `dotnet pack` der drei Bibliotheken nach `artifacts/`; sha256: Core `af8b4b52ec7901c2aaa2a5acaae9e8aa3069c9bb07616fc7b3cddb861284d896`, Data `8da0f916efbb65a1cd157cb5842248f37065b17ee0357710810f3c34119da3aa`, Web `5916191aff332885e90c79b07feb6481985f863c57e86d9596ea2d19f0ad0908`.
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet build tests/Mys.Verbraucher/Mys.Verbraucher.slnx`: 0 Warnungen, 0 Fehler.
- Wirt HTTP (T-10/T-11): `GET /` = Wirt-Startseite `200`; `GET /sw.js` = `WIRT-SW` `200`; `GET /verein/mys/` = mys `200`; `GET /verein/mys/api/mys/v1/meta` = `200`; `POST /verein/mys/api/mys/v1/realtime/negotiate` = `200`; mys-Manifest und mys-`sw.js` nur unter `/verein/mys/`; `/manifest.webmanifest`, `/app.js`, `/api/mys/v1/meta` an `/` = `404`; Gegenprobe `Wirt__MysAktiv=false`: nur Wirtsseite, `/verein/mys/` = `404`. Details in `plans/06-nachweis.md`.
- `dotnet test --solution Mys.slnx`: scheitert am Testhost-Handshake (Exitcode 5, 0 Tests, „Handshake failures“); kein Testfehlschlag, sondern Werkzeugproblem zwischen `dotnet test` (SDK 10.0.116) und dem xUnit-v3-Testhost. Ersatzlauf direkt mit demselben Testprojekt und derselben Prüfdatenbank: **Total 375, Errors 0, Failed 0, Skipped 0, Not Run 0** (344 s). Kein Fall übersprungen.

Noch nicht geprüft:
- T-06, T-07, T-08, T-09, T-10 und T-11 im echten Browser/Gerät (Installation auf Android/iPhone, eigenes Fenster und Startpfad, echter Netzausfall, echter Versionswechsel, echte Service-Worker-Registrierung und Rücknahme).

Blockierende Frage:
- Keine.
