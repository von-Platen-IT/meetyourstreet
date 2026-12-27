# Rückmeldung von Zoo Code

Kennung: MYS-06-34
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Web/wwwroot/manifest.webmanifest` (neu)
- `src/Mys.Web/wwwroot/icons/icon.svg`, `icon-192.png`, `icon-512.png`, `maskable-192.png`, `maskable-512.png`, `apple-touch-icon.png` (neu)
- `src/Mys.Web/wwwroot/js/pwa.js` (neu)
- `src/Mys.Web/wwwroot/anmelden.html`, `beitrag.html`, `gespraeche.html`, `index.html`, `initiative.html`, `konto.html`, `moderation.html`, `schreiben.html`, `termine.html`, `terminwahl.html`, `thema.html` (nur Kopfblock)
- `tools/mys-icons-erzeugen.py` (neu)
- `uistructure.md` (nur UI-11 in § 10)
- `tests/Mys.Tests/PwaTests.cs` (neu)
- `BERICHT.md`

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (eigene Prüfdatenbank `mys_test`, Container `mys-mys-db-1`, Port 5435): 368 gesamt, 368 erfolgreich, 0 fehlgeschlagen, 0 übersprungen (davon 9 neue PwaTests).
- Manifest: `GET /manifest.webmanifest` 200, `display: standalone`, `lang: de`, relative `start_url`/`scope`/`id` `.`, Symbole 192/512 (any + maskable), keine Kontokennung, kein `?`.
- Symbole: fünf PNGs abrufbar, PNG-Signatur und IHDR-Maße 192/512/192/512/180 geprüft; maskierbare Fassung randlos mit Inhalt im mittleren 80-%-Bereich.
- Seitenkopf: jede der 11 `wwwroot/*.html` lädt Manifest, Symbole, `theme-color`, Apple-Metas und `js/pwa.js`; Block nicht doppelt, keine `http://`/`https://`-Adresse.
- Installationshilfe: `beforeinstallprompt` gemerkt, `prompt()` erst im Klick-Handler, iOS-Hinweis „Zum Home-Bildschirm“, schließbar, kein `innerHTML`, keine absolute Adresse.
- Prüfsummen der Symbole in UI-11 eingetragen.

Noch nicht geprüft:
- Echte Installation auf echtem Android und iPhone, eigenes Fenster, Symbol und Startpfad (T-06/T-07 gehören zu WP-06e, hier nicht als bestanden behauptet).
- Kein Service Worker, kein `offline.html` (bewusst WP-06d).

Blockierende Frage: keine.
