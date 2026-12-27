# Prüfprotokoll WP-06c · Installation

Abnahme durch Hermes (Federführung). Jeder Eintrag nennt Kennung, Umfang, eigene Nachrechnung und
Ergebnis.

## MYS-06-34 · WP-06c Teil 1: Manifest, Symbole, Seitenkopf und Installationshilfe (M46; E-MYS-100) — abgenommen am 27.12.2026

- **Bericht:** `FERTIG`, keine blockierende Frage. Der Bericht benennt ehrlich, was automatisiert
  nicht prüfbar ist (echte Installation auf echtem Android/iPhone, eigenes Fenster, Startpfad);
  T-06/T-07 bleiben bei WP-06e.
- **Dateiumfang:** `find . -newermt '-6 hours' …` gegen die erlaubte Liste gehalten. Geändert/neu um
  12:00–12:22: `wwwroot/manifest.webmanifest` (neu), `wwwroot/icons/{icon.svg,icon-192.png,icon-512.png,
  maskable-192.png,maskable-512.png,apple-touch-icon.png}` (neu), `wwwroot/js/pwa.js` (neu), die elf
  `wwwroot/*.html` (nur Kopfblock), `tools/mys-icons-erzeugen.py` (neu), `uistructure.md` (nur UI-11),
  `tests/Mys.Tests/PwaTests.cs` (neu), `BERICHT.md`. Keine Änderung an `js/echtzeit.js`, `lib/**`,
  `Realtime/`, `DependencyInjection.cs`, Endpunktdateien, den Ansichtsskripten, `sw.js`/`offline.html`
  (beide noch nicht vorhanden), `datastructure.md`, `README.md`, `db/`, `abbildung-rwi.md`, `AGENTS.md`,
  `VORAB-PLAN.md`, `plans/`, `scripts/`. Hermes-eigene Dateien (`AUFTRAG.md`, `docs/entscheidungen.md`,
  dieses Protokoll, `BERICHT.md`) sind abgezogen.
- **Manifest (`GET /manifest.webmanifest`):** Felder wie E-MYS-100 — `id`/`start_url`/`scope` = `.`,
  `display: standalone` mit `display_override`, `lang: de`, `name: MeetYourStreet`,
  `short_name: Nachbarschaft`, `theme_color #0d6efd`, `background_color #ffffff`, vier Symbole
  (192/512 je `any`/`maskable`). Kein `konto`, kein `?` in der Startadresse.
- **Symbole:** eigenhändig per IHDR gelesen — PNG-Signatur jeweils gültig, Maße 192/512/192/512/180.
  `sha256sum` stimmt mit den in UI-11 eingetragenen Prüfsummen überein
  (`icon-192` `54914a52…`, `icon-512` `32ca6d3b…`, `maskable-192` `385f63b4…`, `maskable-512`
  `3982e19d…`, `apple-touch-icon` `d41ff8e1…`).
- **Seitenkopf:** jede der elf `wwwroot/*.html` trägt den Block in den Zeilen 7–14 (Manifest, Icon,
  Apple-Symbol, `theme-color`, Apple-Metas, `js/pwa.js`) **vor** dem Bootstrap-Verweis (Zeile 15),
  mit relativen Adressen, ohne Doppelung. Der Prüflauf zählt `rel="manifest"` je Datei genau einmal
  und prüft, dass kein `http://`/`https://` vorkommt.
- **Installationshilfe (`js/pwa.js`):** `beforeinstallprompt` wird gemerkt (kein sofortiges
  `prompt()`); `prompt()` steht erst im Klick-Handler (Gegenprobe im Test: Position `prompt()` >
  Position `addEventListener('click'`); iOS-Hinweis „Zum Home-Bildschirm"; Hinweis jederzeit
  schließbar; kein `innerHTML`, keine absolute Adresse, kein `http://`/`https://`. Kein `sw.js`.
- **Eigener Bau und Prüflauf (Hermes):** `dotnet build Mys.slnx` → 0 Warnungen, 0 Fehler.
  `dotnet test --solution Mys.slnx` mit eigener Prüf-Datenbank (Container `mys-mys-db-1`, Port 5435,
  Passwort vor dem Lauf per `ALTER USER` gesetzt): **368 gesamt, 368 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (davon 9 neue PwaTests). Damit 359 + 9 = 368 gegenüber MYS-06-33 stimmig.
- **Abweichung (kein Mangel):** Der Wortlaut in Auftragspunkt 4 endete auf „Fassung und Prüfsummen der
  Symbole siehe UI-02"; umgesetzt wurden die Prüfsummen unmittelbar in UI-11 eingetragen. Das folgt
  E-MYS-100 („Fassung und Prüfsumme der Symbole gehören in UI-11") und ist inhaltlich gleichwertig.
- **Ergebnis:** abgenommen. WP-06c (Installation) ist damit vollständig; offen bleibt allein der echte
  Gerätenachweis (T-06/T-07, WP-06e).
