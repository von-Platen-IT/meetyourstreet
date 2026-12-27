# Prüfprotokoll WP-06e · Einbauprobe

Abnahme durch Hermes (Federführung). Jeder Eintrag nennt Kennung, Umfang, eigene Nachrechnung und
Ergebnis.

## MYS-06-36 · WP-06e Teil 1: Einbaupfad unter abweichendem Unterpfad (M48; T-10; E-MYS-103) — abgenommen am 27.12.2026

- **Bericht:** `FERTIG`, „Blockierende Frage: keine". Der Bericht benennt ehrlich, was nur im echten
  Wirt/Browser prüfbar ist (T-10 im getrennten Verbraucherwirt, T-11 Pfadkonflikt, Gerätefälle
  T-08/T-09) und schiebt diese auf WP-06e Teil 2.
- **Dateiumfang:** `find . -newermt '-5 hours' …` gegen die erlaubte Liste gehalten. Geändert/neu um
  13:03–13:28: `src/Mys.Api/Program.cs`, `src/Mys.Web/wwwroot/app.js`, `src/Mys.Web/wwwroot/js/echtzeit.js`,
  die elf `wwwroot/*.html`, die Ansichtsskripte (`anmelden.js`, `beitrag.js`, `gespraeche.js`,
  `initiative.js`, `konto.js`, `moderation.js`, `termine.js`, `terminwahl.js`), `uistructure.md` (nur
  UI-13), `tests/Mys.Tests/EinbaupfadTests.cs` (neu), `BERICHT.md`. `schreiben.js` und `thema.js` waren
  in der erlaubten Liste, aber ohne führende `/`-Adressen — daher zu Recht unverändert. Keine Änderung an
  `sw.js`, `offline.html`, `js/pwa.js`, `manifest.webmanifest`, `icons/**`, `app.css`, `lib/**`, `Realtime/**`,
  `DependencyInjection.cs`, den `*Endpunkte.cs`, `Oberflaeche.cs`, `datastructure.md`, `README.md`, `db/`,
  `abbildung-rwi.md`, `AGENTS.md`, `VORAB-PLAN.md`, `plans/`, `scripts/`. Hermes-eigene Dateien
  (`AUFTRAG.md`, `docs/entscheidungen.md`, `BERICHT.md`, dieses Protokoll) sind abgezogen.
- **Pfadbasis (`Program.cs`):** liest `MeetYourStreet:Pfadbasis`, ruft `UsePathBase(pfadbasis)` (Zeile 18)
  **vor** `UseRateLimiter()` (Zeile 21) und `MysOberflaeche.Verdrahte(app)` (Zeile 22); ohne Angabe
  unverändert. `IstGueltigePfadbasis` als reine Prüffunktion.
- **Oberfläche relativ:** `grep -rl 'href="/\|src="/' src/Mys.Web/wwwroot/*.html` → **0 Dateien**;
  „Zurück zur Nachbarschaft" zeigt in allen Seiten auf `./`. Keine führende `/`-Adresse in den
  Ansichtsskripten (Gegenprobe über `location.assign`. /= '//`).
- **API-Basispfad:** `app.js` leitet `PFADBASIS` aus `window.location.pathname` ab und setzt
  `API_BASIS = PFADBASIS + 'api/mys/v1'`; kein festes `'/api/mys/v1'` mehr. `js/echtzeit.js` nutzt
  `window.Mys.API_BASIS` (Rückfall über dasselbe Seitenverzeichnis); `REALTIME_PFAD = API_BASIS + '/realtime'`.
- **UI-13:** in `uistructure.md` § 10 als neue Zeile (Zeile 458) vorhanden, Wortlaut wie beauftragt,
  `[ENT]`, mit Verweis auf E-MYS-103.
- **Test (`EinbaupfadTests.cs`):** zwei Fälle. Mit `MeetYourStreet:Pfadbasis=/verein/mys`: `GET
  /verein/mys/index.html` → 200 ohne `href="/`/`src="/`; `GET /verein/mys/app.js` → 200 und kein
  `'/api/mys/v1'` mehr (Endstück `api/mys/v1` bleibt); `/verein/mys/api/mys/v1/meta` → 200;
  `POST /verein/mys/api/mys/v1/realtime/negotiate` → nicht 404. Gegenprobe ohne Pfadbasis: `/` → 200,
  `/api/mys/v1/meta` → 200.
- **Eigene Nachrechnung:** `dotnet build Mys.slnx` auf der VM selbst ausgeführt → **0 Warnungen, 0
  Fehler** (20 s). `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (`mys-mys-db-1`, Port
  5435, Passwort vorher per `ALTER USER` gesetzt) → **375 gesamt, 375 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (5 m 45 s). Deckt sich mit dem Bericht; die 2 neuen Tests sind eingeschlossen, die
  bisherigen 373 bleiben grün.
- **Hinweis zur Schreibweise:** Die relativen Verweise sind mit `./` geschrieben (z. B. `./anmelden.html`),
  damit die absoluten Teilzeichenketten in `OberflaecheTests.cs` unverändert grün bleiben; `OberflaecheTests.cs`
  wurde dabei **nicht** geändert (Änderungszeit 11:42, außerhalb dieses Pakets).
- **Ergebnis:** **abgenommen.** Kein Mangel. WP-06e Teil 1 ist damit vollständig; WP-06e Teil 2
  (`tests/Mys.Verbraucher/`, `plans/06-nachweis.md`, T-10/T-11) ist als MYS-06-37 beauftragt (E-MYS-104).
- **Offen (für Bernds Endprüfung):** T-08/T-09 im echten Browser, T-10 im echten Browser, Installation
  auf echtem Android/iPhone — werden in Teil 2 nur soweit automatisiert möglich belegt, sonst offen geführt.

## MYS-06-37 · WP-06e Teil 2: Getrennter Verbraucherwirt (M48; T-10; T-11; E-MYS-104) — abgenommen am 27.12.2026

- **Bericht:** `FERTIG`, „Blockierende Frage: keine". Kennung in `AUFTRAG.md` und `BERICHT.md` gleich.
- **Dateiumfang:** `git diff --stat f007116..HEAD` zeigt nur `tests/Mys.Verbraucher/**` (neu),
  `plans/06-nachweis.md` (neu) und `BERICHT.md` — dazu die von `dotnet pack` erzeugten
  `artifacts/*.nupkg`. Keine Änderung an `src/**`, `tests/Mys.Tests/**`, `Mys.slnx`, `README.md`,
  `datastructure.md`, `uistructure.md`, `db/**`, `docs/**` (Hermes-eigene Dateien abgezogen).
- **Paket:** `sha256sum artifacts/*.nupkg` selbst nachgerechnet — stimmt mit Bericht und
  `plans/06-nachweis.md` überein (Core `af8b4b5…`, Data `8da0f91…`, Web `5916191…`).
- **Getrennter Wirt:** `nuget.config` mit `<add key="mys-lokal" value="../../artifacts" />`; **kein**
  `ProjectReference` in `tests/Mys.Verbraucher/`; Wirt **nicht** in `Mys.slnx` (beides geprüft).
- **Eigene Nachrechnung Bau:** `dotnet build Mys.slnx` → 0 Warnungen, 0 Fehler (26 s);
  `dotnet build tests/Mys.Verbraucher/Mys.Verbraucher.slnx` → 0 Warnungen, 0 Fehler.
- **Eigene Nachrechnung Prüflauf:** `dotnet test --project tests/Mys.Tests/Mys.Tests.csproj` mit eigener
  Prüfdatenbank (`mys-mys-db-1`, Port 5435, Passwort vorher per `ALTER USER` gesetzt) → **375 gesamt,
  375 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (5 m 41 s). Deckt sich mit dem Bericht.
- **Eigene Nachrechnung Wirt (HTTP, Port 5099):** `GET /` → 200 „Wirt-Startseite", `GET /sw.js` → 200 mit
  `WIRT-SW`, `GET /verein/mys/` → 200, `GET /verein/mys/api/mys/v1/meta` → 200 (`{"mys":true,"rwi":false}`),
  `POST /verein/mys/api/mys/v1/realtime/negotiate` → 200; `/manifest.webmanifest`, `/app.js`,
  `/api/mys/v1/meta`, `POST /api/mys/v1/realtime/negotiate` an `/` → **404**. Gegenprobe
  `Wirt__MysAktiv=false` (Port 5097): `/` und `/sw.js` → 200 (Wirt), `/verein/mys/` und
  `/verein/mys/api/mys/v1/meta` → **404**, `/wirt/info` → `mys_eingebaut:false`. Deckt sich mit
  `plans/06-nachweis.md`.
- **T-11:** `src/Mys.Web/wwwroot/js/pwa.js` `dienstAbschalten` nutzt `getRegistration()` **ohne Argument**
  und löscht nur `mys-app-*`-Speicher — wie im Nachweis beschrieben (Zeilen geprüft).
- **Ergebnis:** **abgenommen.** Kein Mangel. **WP-06e (Teil 1 + Teil 2) ist damit vollständig.**
- **Offen (für Bernds Endprüfung):** T-06–T-11 im echten Browser/Gerät (Installation, eigenes Fenster,
  echter Netzausfall, Versionswechsel, echte Service-Worker-Registrierung und Rücknahme).
- **Nächster Schritt:** **WP-07** (Paketierung und Einbau; M28: echter Drittverbraucher `buergerlobby.org`).
  Der Einbau in das Schwesterprojekt ist eine Änderung **außerhalb** des mys-Projekts (VORAB-PLAN:
  „Änderungen am echten Schwesterprojekt nur mit gesondertem Auftrag"; E-MYS-104) — als **äußere Grenze**
  Bernd vorgelegt, **keine neue Kennung**.
