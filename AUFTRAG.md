# Auftrag an Zoo Code

Kennung: MYS-06-36
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06e Teil 1 · Einbaupfad unter abweichendem Unterpfad (M48; T-10; E-MYS-103)

**Voraussetzung:** MYS-06-35 ist abgenommen (Bau 0 Warnungen/0 Fehler, Prüflauf 373 grün — von Hermes
selbst nachgerechnet). WP-06d ist damit vollständig. Dieser Auftrag ist **Teil 1** der Einbauprobe
WP-06e: die Oberfläche und die Webschnittstelle unter einem vom Wirt gewählten Unterpfad tragfähig
machen und das automatisiert belegen. Der **getrennte Verbraucherwirt** mit lokaler Paketinstallation
(`tests/Mys.Verbraucher/`, `plans/06-nachweis.md`, T-11 und Pfadkonflikt) gehört zu **Teil 2** und ist
**hier ausdrücklich nicht** zu bauen.

Maßgeblich: `plans/06-echtzeit-pwa.md` (WP-06e, Fälle T-10/T-11), `README.md` § 3.9 (Zeile „Einbau als
Paket", Unterpfad z. B. `/verein/mys/`), `uistructure.md` § 10 (neue Zeile UI-13). Die Entscheidung
**E-MYS-103** steht in `docs/entscheidungen.md` und gilt — nicht neu verhandeln.

**Entscheidung E-MYS-103 (umzusetzen, nicht zu verhandeln):**

- `Mys.Api` liest optional `MeetYourStreet:Pfadbasis` (z. B. `/verein/mys`) und ruft bei gültigem Wert
  `app.UsePathBase(...)` **vor** `app.UseRateLimiter()` und `MysOberflaeche.Verdrahte(app)` auf. Ohne
  Angabe bleibt der Betrieb an der Wurzel unverändert.
- Alle **eigenen** Verweise der Oberfläche sind relativ (ohne führenden Schrägstrich); „Zurück zur
  Nachbarschaft" zeigt auf `./`.
- Der API-Basispfad wird **einmal** in `app.js` aus dem Verzeichnis der ladenden Seite abgeleitet;
  `js/echtzeit.js` verwendet denselben Wert (`window.Mys.API_BASIS`). Navigationsadressen der
  Ansichtsskripte sind relativ.

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Api/Program.cs` (Pfadbasis lesen, `UsePathBase`)
- `src/Mys.Web/wwwroot/app.js` (API-Basispfad relativ ableiten)
- `src/Mys.Web/wwwroot/js/echtzeit.js` (denselben Basispfad verwenden)
- die 11 Ansichtsseiten: `src/Mys.Web/wwwroot/anmelden.html`, `beitrag.html`, `gespraeche.html`,
  `index.html`, `initiative.html`, `konto.html`, `moderation.html`, `schreiben.html`, `termine.html`,
  `terminwahl.html`, `thema.html` (Verweise relativ)
- die Ansichtsskripte: `src/Mys.Web/wwwroot/anmelden.js`, `beitrag.js`, `gespraeche.js`,
  `initiative.js`, `konto.js`, `moderation.js`, `schreiben.js`, `termine.js`, `terminwahl.js`,
  `thema.js` (nur führende `/`-Adressen eigener Seiten → relativ)
- `uistructure.md` (**nur** die neue Zeile UI-13 in § 10, Wortlaut in Punkt 5)
- `tests/Mys.Tests/EinbaupfadTests.cs` (neu)
- `BERICHT.md`

**Ausgeschlossen:** keine Änderung an `src/Mys.Web/wwwroot/sw.js`, `offline.html`, `js/pwa.js`,
`manifest.webmanifest`, den Symbolen (`icons/**`), `app.css`, `lib/**`, `src/Mys.Web/Realtime/**`,
`src/Mys.Web/DependencyInjection.cs`, den Endpunktdateien (`src/Mys.Web/*Endpunkte.cs`),
`Oberflaeche.cs`, `Drosselung.cs`, `Sitzung.cs`, `datastructure.md`, `README.md`, `db/mys-schema.sql`,
`abbildung-rwi.md`, `AGENTS.md`, `VORAB-PLAN.md`, `HERMES-ZOOCODE.md`, `plans/`, `docs/` (außer den
Nachweisen unten), `AUFTRAG.md`; keine Änderung unter `scripts/`; keine neue Tabelle, keine Migration,
kein neues NuGet-Paket, keine neue Baukette, kein RWI-Aufruf; keine Systemmeldung, kein Web-Push,
keine Hintergrundsynchronisation, keine Gerätebenachrichtigung; keine Änderung außerhalb des
Projektordners; keine Git-Befehle; keine fremden Server; keine Ausgabe von Zugangsdaten.
**Keine Änderung der API-Routen und keine Präfixe/Ports in `MapMysApi`** — die vorhandenen Routen
(`/api/mys/v1/...`) bleiben Wort für Wort unverändert; allein `UsePathBase` verschiebt sie unter den
Unterpfad.

### 1. Pfadbasis im Wirt (`Mys.Api/Program.cs`)

Nur ergänzen: Wert `builder.Configuration["MeetYourStreet:Pfadbasis"]` lesen; ist er gesetzt, beginnt
mit `/`, ist nicht `/` allein, enthält kein `//` und kein Schema, dann `app.UsePathBase(pfad)` **vor**
`app.UseRateLimiter()` aufrufen. Fehlt der Wert oder ist er unbrauchbar, bleibt alles wie bisher. Kein
neuer Dienst, kein Paket, keine weitere Änderung an `Program.cs`.

### 2. Oberfläche relativ (die 11 HTML-Seiten)

Alle **eigenen** Verweise ohne führenden Schrägstrich: `/lib/bootstrap/...` → `lib/bootstrap/...`,
`/app.css` → `app.css`, `/app.js` → `app.js`, `/anmelden.html` → `anmelden.html`,
`/lib/alpinejs/alpine.min.js` → `lib/alpinejs/alpine.min.js` usw., in `<link href>`, `<script src>` und
`<a href>`. `href="/"` („Zurück zur Nachbarschaft") → `./`. Der Kopf bleibt sonst unverändert:
`manifest.webmanifest`, die Symbole (`icons/...`), die `apple-*`-Metas und `js/pwa.js` sind bereits
relativ und bleiben Wort für Wort stehen.

### 3. API-Basispfad (`app.js`, `js/echtzeit.js`)

- In `app.js` `API_BASIS` nicht mehr fest `'/api/mys/v1'`, sondern aus dem Verzeichnis der ladenden
  Seite ableiten, z. B.:
  ```
  var PFADBASIS = (function () {
    var p = window.location.pathname;
    return p.substring(0, p.lastIndexOf('/') + 1) || '/';
  })();
  var API_BASIS = PFADBASIS + 'api/mys/v1';
  ```
  `window.Mys.API_BASIS` bleibt die einzige Quelle für alle Seiten. Keine absolute Wurzel.
- `js/echtzeit.js` verwendet `window.Mys.API_BASIS` (bzw. dieselbe Ableitung aus dem Seitenverzeichnis);
  `var REALTIME_PFAD = API_BASIS + '/realtime';` bleibt. Nur die Adressableitung ändert sich, keine
  Funktion.

### 4. Navigationsadressen in den Ansichtsskripten

Führende `/`-Adressen **eigener** Seiten relativ setzen: `window.location.assign('/anmelden.html')` →
`window.location.assign('anmelden.html')`, `ANMELDEN_PFAD = '/anmelden.html'` → `'anmelden.html'`,
`window.location.assign('/')` → `window.location.assign('./')` usw. Keine Adresse mit fremdem Ursprung
einführen; keine Adresse ändern, die bereits relativ ist.

### 5. UI-13 (Wortlaut, in `uistructure.md` § 10 als neue Zeile einfügen)

```text
| UI-13 | Einbaupfad unter wechselndem Unterpfad | `[ENT]` | Wirt bestimmt den Einbaupfad (`MeetYourStreet:Pfadbasis`, `UsePathBase`); alle eigenen Adressen der Oberfläche relativ (HTML-Verweise ohne führenden Schrägstrich, „Zurück" = `./`); API-Basispfad einmal in `app.js` aus dem Seitenverzeichnis abgeleitet, `js/echtzeit.js` nutzt denselben; vorhandene Routen `/api/mys/v1/...` unverändert (E-MYS-103) | — |
```

### 6. Tests (`tests/Mys.Tests/EinbaupfadTests.cs`, neu)

Im Muster von `tests/Mys.Tests/PwaOfflineTests.cs` (eigene `TestAnwendung`, `MYS_TEST_CONNECTION`):

- Wirt mit `MeetYourStreet:Pfadbasis=/verein/mys` starten (Config-Wert im Test host ergänzen).
- `GET /verein/mys/index.html` → `200`; Rumpf enthält **kein** `href="/` und **kein** `src="/`.
- `GET /verein/mys/app.js` → `200`; `API_BASIS` wird abgeleitet (kein fester Wert `'/api/mys/v1'` mehr;
  das Endstück `api/mys/v1` bleibt zulässig).
- `GET /verein/mys/api/mys/v1/meta` → `200` (Endpunkt unter dem Unterpfad erreichbar).
- `POST /verein/mys/api/mys/v1/realtime/negotiate` → **nicht** `404` (SignalR-Aushandlung unter dem
  Unterpfad erreichbar; `200`/`401`/`403` sind zulässig).
- **Gegenprobe** ohne `Pfadbasis`: `GET /` → `200`, `GET /api/mys/v1/meta` → `200` (Betrieb an der
  Wurzel unverändert).

### 7. Nachweis, der im Bericht zu benennen ist

Was nur im echten Wirt/Browser prüfbar ist (T-10 im getrennten Verbraucherwirt, T-11 Pfadkonflikt),
offen benennen und **nicht** als bestanden behaupten. Die Gerätefälle T-08/T-09 bleiben bei WP-06e
Teil 2.

**Abnahme:**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — kein Fehlschlag; Gesamtzahl selbst nennen | kein Fall übersprungen |
| Pfadbasis | mit `Pfadbasis=/verein/mys`: Oberfläche und `/verein/mys/api/mys/v1/...` erreichbar | ohne `Pfadbasis` alles unverändert an der Wurzel |
| Verweise | HTML ruft eigene Dateien relativ ab; „Zurück" = `./` | kein `href="/`/`src="/` mehr in den 11 Seiten |
| API-Basis | `app.js` leitet `API_BASIS` aus dem Seitenverzeichnis ab; SignalR unter dem Unterpfad erreichbar | kein festes `'/api/mys/v1'` mehr in `app.js`/`echtzeit.js` |
| Umfang | nur die genannten Dateien geändert | keine Änderung an `MapMysApi`/Routen, `lib/`, `sw.js`, `pwa.js`, Manifest, `Realtime/`, `*Endpunkte.cs`; kein Paket, keine neue Tabelle |

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (Container `mys-mys-db-1`, Port **5435**). Vor dem Lauf das Passwort selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht in
`BERICHT.md` mit Kennung **MYS-06-36**, danach Stopp.
