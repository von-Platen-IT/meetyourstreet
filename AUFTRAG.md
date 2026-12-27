# Auftrag an Zoo Code

Kennung: MYS-06-37
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06e Teil 2 · Getrennter Verbraucherwirt mit lokaler Paketinstallation (M48; T-10; T-11; E-MYS-104)

**Voraussetzung:** MYS-06-36 (WP-06e Teil 1) ist abgenommen — Bau 0 Warnungen/0 Fehler, Prüflauf
375 grün (von Hermes selbst nachgerechnet); Oberfläche und Webschnittstelle arbeiten unter einem
Unterpfad (relative Adressen, `UsePathBase`). Dieser Auftrag ist **Teil 2** und **schließt WP-06e ab**.

Maßgeblich: `plans/06-echtzeit-pwa.md` (WP-06e: „`tests/Mys.Verbraucher/` und `plans/06-nachweis.md`.
Lokales Paket erzeugen, in einem getrennten Testwirt **ohne Projektverweis** installieren. Projektdatei
nur durch Rolle Gerüst. Zuerst ausgeschaltet, dann mit Freigabe unter einem abweichenden Pfad prüfen.
**Keine Änderung an Bürgerlobby.** Nachweis je Fall zuerst im Browser, relevante Fälle danach
installiert."), `README.md` § 3.9 (Zeile „Einbau als Paket": Manifest/Startadresse/`sw.js` unter dem
freigegebenen Anwendungspfad, etwa `/verein/mys/`; „Keine Übernahme von `/`, keine Änderung eines
vorhandenen Hintergrunddienstes des Wirts. Bei Konflikt nur Browserbetrieb."), `uistructure.md` § 10
(UI-13). Die Entscheidung **E-MYS-104** steht in `docs/entscheidungen.md` und gilt — nicht neu
verhandeln.

**Entscheidung E-MYS-104 (umzusetzen, nicht zu verhandeln):**

- **Lokales Paket:** `dotnet pack` der drei Bibliotheken `src/Mys.Core`, `src/Mys.Data`, `src/Mys.Web`
  (Fassung 0.1.0) nach `artifacts/` (der `PackageOutputPath` steht bereits in `Directory.Build.props`).
- **Getrennter Wirt:** `tests/Mys.Verbraucher/` ist ein **eigenständiges** Projekt mit **eigener**
  Lösung `tests/Mys.Verbraucher/Mys.Verbraucher.slnx`, **nicht** in `Mys.slnx`. Er zieht die drei
  Bibliotheken als **Paket** über einen lokalen NuGet-Zuordnungsort (`tests/Mys.Verbraucher/nuget.config`
  mit `<add key="mys-lokal" value="../../artifacts" />`) — **kein** `ProjectReference` auf `src/`.
- **Eigene Wurzelinhalte des Wirts:** eine **eigene** Startseite `wwwroot/index.html` (Kennzeichen z. B.
  „Wirt-Startseite") und ein **eigener** Hintergrunddienst `wwwroot/sw.js` (Kennzeichen z. B.
  `WIRT-SW`, Registrierung im Geltungsbereich `/`), damit belegt ist, dass mys `/` **nicht** übernimmt.
- **Einbau von mys:** der Wirt ruft `AddMysWeb(...)`, `app.UsePathBase("/verein/mys")` (vor der
  Oberfläche), `MapMysApi(...)` und `MysOberflaeche.Verdrahte(app)`; Konfiguration
  `MeetYourStreet:Pfadbasis=/verein/mys`. Der Wirt hat ein **eigenes** Pfadstück (eigene Startseite an
  `/` und z. B. eine eigene Wirtsschnittstelle), das mys **nicht** belegt.

**Erlaubte Änderungen (nur diese Dateien/Ordner):**

- `tests/Mys.Verbraucher/**` (neu, das ganze Verzeichnis: Lösung/csproj, `Program.cs`, `nuget.config`,
  `appsettings*.json`, `wwwroot/index.html`, `wwwroot/sw.js` und was zum Starten nötig ist)
- `plans/06-nachweis.md` (neu)
- `BERICHT.md`

**Ausgeschlossen:** keine Änderung an `src/**` (insbesondere nicht `src/Mys.Api/Program.cs`,
`src/Mys.Web/wwwroot/**`, `src/Mys.Web/Oberflaeche.cs`, `src/Mys.Web/DependencyInjection.cs`, den
Endpunktdateien, `Realtime/**`), `tests/Mys.Tests/**` (auch nicht `EinbaupfadTests.cs`), `Mys.slnx`,
`Directory.Build.props`, `nuget.config` in der Projektwurzel, `datastructure.md`, `uistructure.md`,
`README.md`, `db/**`, `docs/**`, `plans/06-echtzeit-pwa.md`, `AGENTS.md`, `VORAB-PLAN.md`,
`HERMES-ZOOCODE.md`, `AUFTRAG.md`; keine Änderung unter `scripts/`; keine Änderung am RWI und nichts an
Bürgerlobby; **kein** neues Paket von außen (nur die drei eigenen); keine neue Tabelle, keine Migration,
keine neue Baukette außer der lokalen Paketerzeugung; keine Änderung außerhalb des Projektordners;
keine Git-Befehle; keine fremden Server; keine Zugangsdaten in Dateien; keine Systemmeldung, kein
Web-Push, keine Hintergrundsynchronisation, keine Gerätebenachrichtigung.

### 1. Lokales Paket erzeugen

`dotnet pack` für `Mys.Core`, `Mys.Data` und `Mys.Web` (Fassung 0.1.0) mit Ziel `artifacts/`. Beleg:
die drei Dateinamen `ItKuemmerer.MeetYourStreet.{Core,Data,Web}.0.1.0.nupkg` und ihre `sha256sum` im
Bericht nennen.

### 2. Getrennter Verbraucherwirt

Wie in E-MYS-104: eigenständige Lösung unter `tests/Mys.Verbraucher/`, Paketbezug aus `artifacts/`,
eigene Startseite und eigener Hintergrunddienst an `/`, mys unter `/verein/mys`. Eine eigene
Datenbankverbindung des Wirts ist erlaubt (z. B. `Host=127.0.0.1;Port=5435;Database=mys_test;…`); keine
neue Tabelle, keine Migration. Der Wirt muss **ohne** Projektverweis allein über das Paket startbar sein.

### 3. Nachweis `plans/06-nachweis.md`

Tabelle je Fall T-10 und T-11: geprüfte Fassung, Pfad, Versuch, Soll, Ist, Ergebnis (bestanden /
fehlgeschlagen / **nicht geprüft**), Beleg. Automatisiert belegbar (Wirt starten, HTTP prüfen):

- `GET /` → **eigene** Startseite des Wirts (nicht mys).
- `GET /sw.js` → **eigener** Hintergrunddienst des Wirts, Kennzeichen unverändert.
- `GET /verein/mys/` → mys-Startseite, `200`.
- `GET /verein/mys/api/mys/v1/meta` → `200`.
- `POST /verein/mys/api/mys/v1/realtime/negotiate` → **nicht** `404`.
- mys-Manifest und mys-`sw.js` liegen unter `/verein/mys/…`, **nicht** unter `/`.
- **Gegenprobe ausgeschaltet:** Wirt **ohne** verdrahtetes mys (Paket nicht eingebunden) startet und
  liefert nur die eigene Wirtsseite (mys nicht erreichbar) — erst ausgeschaltet, dann mit Freigabe.

T-11 Pfadkonflikt: der Wirt hat bereits eine eigene Registrierung am Geltungsbereich `/`; mys
**ersetzt** sie nicht (Browser bleibt nutzbar), und die Rücknahme der eigenen mys-Registrierung lässt
den Wirt unberührt.

**Offen benennen, nicht als bestanden führen** (im echten Browser/Gerät nicht automatisiert prüfbar):
Installation auf echtem Android/iPhone, eigenes Fenster und Startpfad, T-08 (Netzausfall echt),
T-09 (Versionswechsel echt), T-10 im echten Browser. Diese bleiben für Bernds Endprüfung offen.

### 4. Abnahme

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — kein Fehlschlag; Gesamtzahl selbst nennen | kein Fall übersprungen |
| Paket | `dotnet pack` erzeugt die drei `.nupkg` in `artifacts/` | Paketbezug ohne `ProjectReference` auf `src/` |
| Wirt | Wirt startet allein aus dem Paket; eigene Wurzelinhalte an `/` unverändert | mys belegt nur `/verein/mys`, nicht `/` |
| T-10 | Oberfläche, `/verein/mys/api/mys/v1/...` und SignalR-Aushandlung unter dem Unterpfad erreichbar | ohne Verdrahtung nur die Wirtsseite |
| T-11 | eigene mys-Registrierung unter `/verein/mys/`, fremde Wirtsregistrierung unangetastet | Rücknahme entfernt nur die eigene Registrierung |
| Umfang | nur die genannten Dateien geändert/neu | keine Änderung an `src/**`, `tests/Mys.Tests/**`, `Mys.slnx`, `docs/**` |

**Prüfung am Ende:** `dotnet build Mys.slnx` (muss unverändert grün bleiben); `dotnet test --solution
Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port **5435**). Vor dem Lauf das Passwort
selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht in
`BERICHT.md` mit Kennung **MYS-06-37**, danach Stopp.
