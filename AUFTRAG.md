# Auftrag an Zoo Code

Kennung: MYS-06-34
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06c · Installation: Manifest, Symbole, Seitenkopf und Installationshilfe (M46; README § 3.9; T-06/T-07)

**Voraussetzung:** MYS-06-33 ist abgenommen (Bau 0 Warnungen/0 Fehler, Prüflauf 359 grün — von Hermes
selbst nachgerechnet, siehe `docs/wp-06b-pruefprotokoll.md`). WP-06b ist damit vollständig. Dieser
Auftrag ist der erste Teil von WP-06c; der Netzausfall-Teil (M47, `sw.js`, `offline.html`) gehört zu
WP-06d und ist **hier ausdrücklich nicht** zu bauen.

Maßgeblich: `plans/06-echtzeit-pwa.md` (Abschnitt WP-06c), `README.md` § 3.9 (Zeilen 465–474),
`uistructure.md` § 10 (neue Zeile UI-11). Die Entscheidung **E-MYS-100** steht in
`docs/entscheidungen.md` und gilt — nicht neu verhandeln.

**Hinweis zur Berichtszahl:** Der Bericht zu MYS-06-33 nannte „360 bestanden“; tatsächlich ermittelt
Hermes **359** (`355×[Fact]` + `1×[Theory]` mit `4×[InlineData]`, bestätigt mit
`dotnet test --solution Mys.slnx --list-tests`). Kein Mangel, aber künftig die eigene Summe aus dem
Prüflauf nennen.

**Entscheidung E-MYS-100 (Fassung der Installation, Stufe 1 — umzusetzen, nicht zu verhandeln):**

- **Manifest statisch** `src/Mys.Web/wwwroot/manifest.webmanifest`, mit **relativen** Adressen, damit
  derselbe Bau später auch unter einem Unterpfad trägt (T-10): `"id": "."`, `"start_url": "."`,
  `"scope": "."`, `"display": "standalone"`, `"display_override": ["standalone", "minimal-ui"]`,
  `"lang": "de"`, `"name": "MeetYourStreet"`, `"short_name": "Nachbarschaft"`,
  `"theme_color": "#0d6efd"`, `"background_color": "#ffffff"`, `"prefer_related_applications": false`.
  **Keine Kontokennung und keine Abfrageparameter in `start_url`.**
- **Farben:** nur Bootstrap-Vorgaben (`#0d6efd` = Bootstrap-Primär, `#ffffff`); keine eigenen Farbwerte
  (U1). Hell/Dunkel bleibt eine örtliche Anzeigewahl und ändert das Manifest nicht.
- **Symbole** unter `src/Mys.Web/wwwroot/icons/`: `icon-192.png` (192×192) und `icon-512.png`
  (512×512) je mit `"purpose": "any"`; zusätzlich `maskable-192.png` und `maskable-512.png` mit
  `"purpose": "maskable"` (randlose Fläche, Inhalt im mittleren 80-%-Sicherheitsbereich); für iOS
  `apple-touch-icon.png` (180×180). Dazu die Vorlage `icons/icon.svg`.
- **Bildmarke:** abgerundetes Quadrat in `#0d6efd`, darin ein weißes, **fontfreies** geometrisches
  Zeichen (schlichtes Haus-/Straßenmotiv, aus Rechtecken und einem Dreieck gezeichnet), zentriert und
  bei 192 px noch klar erkennbar. Kein Schriftzeichen, damit keine Schriftart-Abhängigkeit entsteht
  und die Erzeugung reproduzierbar bleibt.
- **Erzeugung reproduzierbar:** ein einmaliger Erzeuger `tools/mys-icons-erzeugen.py` (Pillow, kein
  Netz, keine neue Baukette) schreibt die PNGs aus der Bildmarke; die erzeugten PNGs **werden
  mitgeliefert** (die Seite hängt nicht vom Erzeuger ab). Fassung und Prüfsumme der Symbole gehören in
  UI-11.
- **Seitenkopf** in **jeder** `src/Mys.Web/wwwroot/*.html`, **relativ** und **vor** den
  Bootstrap-/Alpine-Verweisen:

  ```html
  <link rel="manifest" href="manifest.webmanifest">
  <link rel="icon" href="icons/icon-192.png" sizes="192x192">
  <link rel="apple-touch-icon" href="icons/apple-touch-icon.png">
  <meta name="theme-color" content="#0d6efd">
  <meta name="apple-mobile-web-app-capable" content="yes">
  <meta name="apple-mobile-web-app-status-bar-style" content="default">
  <meta name="apple-mobile-web-app-title" content="Nachbarschaft">
  <script src="js/pwa.js" defer></script>
  ```
- **Installationshilfe freiwillig, nicht erzwingend:** `src/Mys.Web/wwwroot/js/pwa.js` (defer). Android:
  `beforeinstallprompt` **merken** (nicht sofort auslösen) und einen schließbaren Hinweis mit Knopf
  „Installieren“ anbieten; iPhone/Safari (kein `beforeinstallprompt`): einen schließbaren Hinweis
  „Teilen → Zum Home-Bildschirm“ zeigen. Der normale Link funktioniert **ohne** Hinweis und **ohne**
  Installation vollständig. **Kein** erzwungener Hinweis, **kein** eigener Anwendungsladen, **keine**
  zweite Oberfläche, **keine** Annahme einer zwischen Browser und Installation geteilten Sitzung.
  Nur ein Merker „Hinweis gesehen“ darf örtlich gespeichert werden (kein Inhalt, keine Sitzungsdaten);
  Fehler nur als Konsolen-Notiz.
- **Kein Service Worker in diesem Auftrag.** Da `beforeinstallprompt` ohne `sw.js` ausbleiben kann,
  muss die Installationshilfe den manuellen Weg (Browsermenü / iOS-Teilen) beherrschen. `sw.js`,
  `offline.html` und die Registrierung gehören ausschließlich zu WP-06d.

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Web/wwwroot/manifest.webmanifest` (neu)
- `src/Mys.Web/wwwroot/icons/icon.svg`, `icon-192.png`, `icon-512.png`, `maskable-192.png`,
  `maskable-512.png`, `apple-touch-icon.png` (neu)
- `src/Mys.Web/wwwroot/js/pwa.js` (neu)
- alle vorhandenen `src/Mys.Web/wwwroot/*.html` — **nur** der Kopfblock oben:
  `anmelden.html`, `beitrag.html`, `gespraeche.html`, `index.html`, `initiative.html`, `konto.html`,
  `moderation.html`, `schreiben.html`, `termine.html`, `terminwahl.html`, `thema.html`
- `tools/mys-icons-erzeugen.py` (neu, einmaliger Erzeuger)
- `uistructure.md` (**nur** die neue Zeile UI-11 in § 10, Wortlaut in Punkt 4)
- `tests/Mys.Tests/PwaTests.cs` (neu) — oder Ergänzung in `tests/Mys.Tests/OberflaecheTests.cs`;
  nicht beides nötig
- `BERICHT.md`

**Ausgeschlossen:** keine Änderung an `src/Mys.Web/wwwroot/js/echtzeit.js`, an
`src/Mys.Web/wwwroot/lib/**`, an `src/Mys.Web/Realtime/**`, an `DependencyInjection.cs`, an
Endpunktdateien, an `src/Mys.Web/wwwroot/app.js`/`beitrag.js`/`gespraeche.js`/`initiative.js`/
`termine.js`/`terminwahl.js`/`anmelden.js`/`konto.js`/`moderation.js`/`schreiben.js`/`thema.js`, an
`sw.js` oder `offline.html`; keine Änderung an `datastructure.md`, `README.md`, `db/mys-schema.sql`,
`abbildung-rwi.md`, `AGENTS.md`, `VORAB-PLAN.md`, `HERMES-ZOOCODE.md`, `plans/`, `docs/` (außer den
Nachweisen unten), `AUFTRAG.md`; keine Änderung unter `scripts/`; keine neue Tabelle, keine Migration,
kein neues NuGet-Paket, keine neue Baukette, kein RWI-Aufruf; keine Änderung außerhalb des
Projektordners; keine Git-Befehle; keine fremden Server; keine Ausgabe von Zugangsdaten.

### 1. Manifest und Symbole (M46)

1. Bildmarke als `icons/icon.svg` anlegen (abgerundetes Quadrat `#0d6efd`, weißes Haus-/Straßenmotiv).
2. `tools/mys-icons-erzeugen.py` (Pillow) erzeugt `icon-192.png`, `icon-512.png`, `maskable-192.png`,
   `maskable-512.png`, `apple-touch-icon.png`; die maskierbaren Fassungen mit Inhalt im mittleren
   80-%-Bereich. Erzeuger ausführen, PNGs mitliefern, Prüfsummen ermitteln.
3. `manifest.webmanifest` mit den Feldern und relativen Adressen aus E-MYS-100 schreiben; keine
   Kontokennung in `start_url`.

### 2. Seitenkopf (M46)

Den Block aus E-MYS-100 in jede `wwwroot/*.html` **vor** den Bootstrap-/Alpine-Verweisen einfügen.
Relative Adressen beibehalten (`manifest.webmanifest`, `icons/…`, `js/pwa.js`).

### 3. Installationshilfe (M46)

`js/pwa.js`: wie in E-MYS-100 beschrieben. Kein `innerHTML`, keine absolute Adresse, keine fremde
Quelle; Helfer aus `app.js` (`window.Mys`), sofern passend. Der Hinweis ist jederzeit schließbar und
erscheint nicht aufdringlich; ohne Angebot bleibt die Seite unverändert benutzbar.

### 4. UI-11 (Wortlaut, in `uistructure.md` § 10 als neue Zeile einfügen)

```text
| UI-11 | Installation (Manifest, Symbole, Seitenkopf) | `[ENT]` | statisches `manifest.webmanifest` mit relativen Adressen (`id`/`start_url`/`scope` `.`, `display: standalone`, `lang: de`, `name: MeetYourStreet`, `short_name: Nachbarschaft`, `theme_color` `#0d6efd`, `background_color` `#ffffff`); Symbole `icons/icon-192.png`, `icon-512.png` (`any`) und `icons/maskable-192.png`, `maskable-512.png` (`maskable`) sowie `icons/apple-touch-icon.png`; jede `wwwroot/*.html` lädt `manifest.webmanifest`, die Symbole, `theme-color`, die Apple-Metas und `js/pwa.js` (freiwillige Installationshilfe, kein erzwungener Hinweis) (E-MYS-100); Fassung und Prüfsummen der Symbole siehe UI-02 | — |
```

### 5. Tests

Im Muster von `tests/Mys.Tests/OberflaecheTests.cs` (neu `tests/Mys.Tests/PwaTests.cs` oder dort
ergänzt):

- `GET /manifest.webmanifest` → `200`; enthält `"start_url"`, `"scope"`, `"display": "standalone"`,
  `"lang": "de"`, `name`, `short_name` und beide Symbolgrößen `192x192` und `512x512` sowie
  `maskable`; `start_url` trägt **keine** Kontokennung (`Assert.DoesNotContain("konto", …)` und keine
  Abfrage `?`).
- jede `wwwroot/*.html` enthält `rel="manifest"`, `rel="apple-touch-icon"`, `name="theme-color"` und
  `js/pwa.js`.
- `GET /icons/icon-192.png`, `/icons/icon-512.png`, `/icons/maskable-192.png`,
  `/icons/maskable-512.png`, `/icons/apple-touch-icon.png` → `200`; die ersten acht Bytes sind die
  PNG-Signatur; die aus dem IHDR gelesenen Maße stimmen (192, 512, 192, 512, 180).
- `js/pwa.js` enthält `beforeinstallprompt` und den iOS-Hinweis („Zum Home-Bildschirm“); enthält kein
  `http://`/`https://`, kein `innerHTML`, keine absolute Adresse.
- Gegenprobe: keine Ansicht löst den Installationshinweis selbsttätig aus (kein `prompt()`-Aufruf beim
  Laden) und keine Ansicht verlangt eine Installation.

### 6. Nachweis, der im Bericht zu benennen ist

Was automatisiert nicht prüfbar ist (echte Installation auf echtem Android und iPhone, eigenes
Fenster, Symbol und Startpfad) offen benennen. Die Gerätenachweise T-06 und T-07 gehören zu WP-06e
(echtes Gerät) und hier **nicht** als bestanden behaupten.

**Abnahme:**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — kein Fehlschlag; Gesamtzahl selbst nennen | kein Fall übersprungen |
| Manifest | `GET /manifest.webmanifest` `200` mit `standalone`, `lang: de`, relativer `start_url` und Symbolen 192/512 (any + maskable) | keine Kontokennung/Parameter in `start_url`; keine absolute Adresse |
| Symbole | die fünf PNGs sind abrufbar und tragen die Maße 192/512/192/512/180 | kein fehlendes Symbol; maskierbare Fassung mit Sicherheitsrand, nicht randlos beschnitten |
| Seitenkopf | jede `wwwroot/*.html` lädt Manifest, Symbole, `theme-color`, Apple-Metas und `js/pwa.js` | kein Block doppelt, keine absolute Adresse |
| Installationshilfe | schließbarer Hinweis; ohne Angebot bleibt der normale Link voll nutzbar | kein erzwungener Hinweis, kein eigener Anwendungsladen, keine zweite Oberfläche |
| Umfang | nur die im Auftrag genannten Dateien geändert | kein `sw.js`, kein `offline.html`, keine Änderung an `echtzeit.js`, `lib/`, `Realtime/`, Endpunktdateien, `app.js`/`beitrag.js`/`gespraeche.js`/`initiative.js`/`termine.js`/`terminwahl.js`; keine neue Tabelle, kein Paket, keine Baukette |

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort —
vor dem Lauf selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht
in `BERICHT.md` mit Kennung **MYS-06-34**, danach Stopp.
