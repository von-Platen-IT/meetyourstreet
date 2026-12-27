# Nachweis WP-06e Teil 2 · Getrennter Verbraucherwirt (M48; T-10; T-11; E-MYS-104)

Datum: 27.12.2026
Geprüfte Fassung: 0.1.0 (lokale Pakete aus `artifacts/`)
Wirt: `tests/Mys.Verbraucher/` (eigenständige Lösung, Paketbezug, kein `ProjectReference` auf `src/`)
Einbaupfad: `/verein/mys` (`MeetYourStreet:Pfadbasis=/verein/mys`, `UsePathBase`)
Prüfweg: Wirt gestartet, HTTP mit `curl` geprüft; Datenbank `mys_test` auf `127.0.0.1:5435` (nur `SELECT 1` für `/meta`).

## Paketbeleg

| Paket | Datei | sha256 |
|---|---|---|
| Core | `artifacts/ItKuemmerer.MeetYourStreet.Core.0.1.0.nupkg` | `af8b4b52ec7901c2aaa2a5acaae9e8aa3069c9bb07616fc7b3cddb861284d896` |
| Data | `artifacts/ItKuemmerer.MeetYourStreet.Data.0.1.0.nupkg` | `8da0f916efbb65a1cd157cb5842248f37065b17ee0357710810f3c34119da3aa` |
| Web | `artifacts/ItKuemmerer.MeetYourStreet.Web.0.1.0.nupkg` | `5916191aff332885e90c79b07feb6481985f863c57e86d9596ea2d19f0ad0908` |

Bau des Wirts: `dotnet build tests/Mys.Verbraucher/Mys.Verbraucher.slnx` — 0 Warnungen, 0 Fehler.

## T-10 · Einbau unter abweichendem Unterpfad

| Versuch | Pfad | Soll | Ist | Ergebnis | Beleg |
|---|---|---|---|---|---|
| Wirtsstartseite | `GET /` | eigene Wirtsseite, nicht mys | `200`, Titel „Wirt-Startseite“ | bestanden | `curl` |
| Wirts-Hintergrunddienst | `GET /sw.js` | eigener Dienst, Kennzeichen `WIRT-SW` | `200`, `WIRT-SW` | bestanden | `curl` |
| mys-Startseite | `GET /verein/mys/` | mys-Startseite, `200` | `200`, „Meine Nachbarschaft“ | bestanden | `curl` |
| mys-API | `GET /verein/mys/api/mys/v1/meta` | `200` | `200`, `{"mys":true,"rwi":false}` | bestanden | `curl` |
| SignalR-Aushandlung | `POST /verein/mys/api/mys/v1/realtime/negotiate` | nicht `404` | `200`, `connectionId` | bestanden | `curl` |
| mys-Manifest | `GET /verein/mys/manifest.webmanifest` | `200` unter dem Unterpfad | `200`, mys-Manifest | bestanden | `curl` |
| mys-`sw.js` | `GET /verein/mys/sw.js` | `200` unter dem Unterpfad | `200`, mys-Service-Worker | bestanden | `curl` |
| Manifest nicht an `/` | `GET /manifest.webmanifest` | nicht von mys | `404` | bestanden | `curl` |
| Programmdatei nicht an `/` | `GET /app.js` | nicht von mys | `404` | bestanden | `curl` |
| API nicht an `/` | `GET /api/mys/v1/meta` | nicht von mys | `404` | bestanden | `curl` |
| SignalR nicht an `/` | `POST /api/mys/v1/realtime/negotiate` | nicht von mys | `404` | bestanden | `curl` |
| Wirtsschnittstelle | `GET /wirt/info` | `200`, `mys_eingebaut: true` | `200`, `{"wirt":"Verbraucherwirt","mys_eingebaut":true}` | bestanden | `curl` |
| Gegenprobe ausgeschaltet | `Wirt__MysAktiv=false`: `GET /`, `GET /sw.js` | nur Wirtsseite und Wirts-`sw.js` | `200` Wirtsseite, `200` `WIRT-SW` | bestanden | `curl` |
| Gegenprobe ausgeschaltet | `Wirt__MysAktiv=false`: `GET /verein/mys/`, `GET /verein/mys/api/mys/v1/meta` | mys nicht erreichbar | `404`, `404` | bestanden | `curl` |
| Gegenprobe ausgeschaltet | `Wirt__MysAktiv=false`: `GET /wirt/info` | `mys_eingebaut: false` | `200`, `{"wirt":"Verbraucherwirt","mys_eingebaut":false}` | bestanden | `curl` |

Der Wirt schützt seine Wurzel zusätzlich mit einer eigenen Middleware: außerhalb von `/verein/mys` und außerhalb von `/wirt` liefert er `404`, damit mys weder Manifest noch Programmdateien noch API an `/` anbietet.

## T-11 · Pfadkonflikt und Rücknahme

| Versuch | Pfad | Soll | Ist | Ergebnis | Beleg |
|---|---|---|---|---|---|
| Wirtsregistrierung am Geltungsbereich `/` | `wwwroot/index.html` → `navigator.serviceWorker.register('/sw.js', { scope: '/' })` | eigene Wirtsregistrierung an `/` | Registrierung im Wirts-`index.html` verdrahtet; `GET /sw.js` liefert `WIRT-SW` | bestanden (HTTP/Code) | `tests/Mys.Verbraucher/wwwroot/index.html`, `wwwroot/sw.js` |
| mys-Registrierung getrennt | `js/pwa.js` → `navigator.serviceWorker.register('sw.js')` relativ zur Seite unter `/verein/mys/` | eigener Geltungsbereich `/verein/mys/`, Wirtsregistrierung unangetastet | mys-`sw.js` unter `/verein/mys/sw.js` (`200`), Wirts-`sw.js` unter `/sw.js` (`200`, `WIRT-SW`), verschiedene Dateien und Scopes | bestanden (HTTP/Code) | `src/Mys.Web/wwwroot/js/pwa.js`, `src/Mys.Web/wwwroot/sw.js` |
| Rücknahme der eigenen mys-Registrierung | `window.mysDienstAbschalten()` | entfernt nur die mys-Registrierung und `mys-app-*`-Speicher, Wirt unberührt | `getRegistration()` ohne Argument trifft nur den aktuellen Dokument-Scope (`/verein/mys/`); Cache-Löschung nur mit Präfix `mys-app-` | bestanden (Code) | `src/Mys.Web/wwwroot/js/pwa.js` Zeilen 199–224 |
| Browser bleibt nutzbar | Wirts-`sw.js` | keine Übernahme fremder Anfragen | `fetch`-Handler leer, Wirtsseite unter `/` erreichbar | bestanden (Code/HTTP) | `tests/Mys.Verbraucher/wwwroot/sw.js` |

## Offen (nicht als bestanden geführt)

Diese Fälle sind im echten Browser/Gerät nicht automatisiert prüfbar und bleiben für Bernds Endprüfung offen:

- T-06: Geräteprobe 320/390 CSS-Pixel, Bildschirmtastatur.
- T-07: Installation auf echtem Android/iPhone, eigenes Fenster und Startpfad.
- T-08: Netzausfall echt (auch Hintergrunddienst ohne Netz).
- T-09: Versionswechsel echt.
- T-10 im echten Browser: tatsächliche Registrierung, Scope und Abgleich unter `/verein/mys/`.
- T-11 im echten Browser: Pfadkonflikt mit der Wirtsregistrierung an `/` und Rücknahme der mys-Registrierung.

## Startbefehl (ohne Zugangsdaten in Dateien)

```
ConnectionStrings__Mys="Host=127.0.0.1;Port=5435;Database=mys_test;Username=mys;Password=<wert>" \
ASPNETCORE_URLS="http://127.0.0.1:5099" \
dotnet run --no-build --project tests/Mys.Verbraucher/Mys.Verbraucher.csproj
```

Gegenprobe ausgeschaltet: zusätzlich `Wirt__MysAktiv=false` setzen.
