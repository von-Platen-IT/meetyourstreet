# Auftrag an Zoo Code

Kennung: MYS-09-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09g · Nachbesserung: Ablage-Positivliste gegen den Dateibestand prüfbar machen

Rolle: **Nachbesserung**. Befund aus der Prüfung von MYS-09-02 (29.12.2026):

- Die Ursache von Bernds Fehlbefund war **nicht** ein Rechenfehler, sondern eine Programmdatei,
  die im Browser aus einer **alten** Ablage kam (`FASSUNG` blieb `v1`, während `app.js`,
  `anmelden.js`, `konto.js` geändert wurden). Der Fehler fiel erst beim Klicken auf.
- Die **Positivliste** in `src/Mys.Web/wwwroot/sw.js` und das **Fassungsband** sind damit
  sicherheitsrelevante Angaben, aber ungeprüft: `tests/Mys.Tests/PwaOfflineTests.cs` prüft nur,
  dass HTML-Ansichtsseiten **nicht** im Speicher landen, nicht, dass jede Programmdatei
  **drinsteht** und dass kein Eintrag ins Leere zeigt. Eine neue Seite (z. B. `karte.js`) würde
  heute stillschweigend fehlen — dieselbe Fehlerklasse wie am 29.12.

### Entscheidung (Hermes, E-MYS-128)

1. Die Positivliste wird in **beide** Richtungen geprüft: (a) vollständig — jede Programmdatei
   unter `wwwroot` steht drin, (b) lebendig — jeder Eintrag verweist auf eine vorhandene Datei.
2. Die Pflicht „Änderung an einer gelisteten Programmdatei → `FASSUNG` erhöhen" wird dort
   festgehalten, wo Zoo Code sie liest: `AGENTS.md`, Abschnitt „Abschluss je Paket".
3. Keine Änderung am Programmverhalten, keine neue Bibliothek, kein Schema, kein Eingriff in
   RWI/Bürgerlobby, keine Erhöhung von `FASSUNG` (das Verhalten von `sw.js` bleibt unverändert;
   nur `sw.js` selbst wird gelesen, nicht geändert — falls doch nötig, gilt E-MYS-127).

### Ziel

- `tests/Mys.Tests/PwaOfflineTests.cs`, zwei neue Prüffälle (die bestehenden bleiben unverändert):
  - **`PositivlisteIstVollstaendig`**: Bestand des Quellordners `src/Mys.Web/wwwroot` ermitteln
    (aus `AppContext.BaseDirectory` aufwärts bis zum Ordner mit `Mys.slnx`; fehlt er, mit klarer
    Meldung fehlschlagen, nicht überspringen). Erwartet in der Liste: alle `*.js` **außer**
    `sw.js`, alle `*.css`, alle `js/*.js`, `manifest.webmanifest`, alle `icons/*` sowie
    `offline.html`. HTML-Ansichtsseiten (`*.html` außer `offline.html`) gehören **nicht** hinein —
    dieser Gegenfall ist ausdrücklich mitzuprüfen. Vergleich über die Einträge der Positivliste,
    die aus `GET /sw.js` gelesen wird (kein zweiter Dateipfad im Prüffall).
  - **`PositivlisteHatKeineTotenEintraege`**: jeder Eintrag der Liste lässt sich über den
    Testclient abrufen (`GET /<pfad>` → `200`); mindestens ein bekannter Eintrag (`app.js`) wird
    zusätzlich als Positivgegenprobe geprüft, damit der Prüffall nicht durch eine leere Liste
    besteht. `FASSUNG` ist nicht leer und `CACHE_NAME` wird daraus gebildet (Textprüfung).
- `AGENTS.md`: unter „Abschluss je Paket" ein Satz: „Wurde eine in `sw.js` gelistete
  Programmdatei geändert, `FASSUNG` in `src/Mys.Web/wwwroot/sw.js` erhöhen (E-MYS-127); ohne
  Erhöhung liefert der Browser die alten Dateien aus."
- `uistructure.md` (UI-12, Pflichtregel E-MYS-127): ergänzen, dass die Vollständigkeit der
  Positivliste durch einen Prüffall gegen den tatsächlichen Dateibestand abgesichert ist.
- Keine Änderung an `src/` (außer falls ein Prüffall eine fehlende Listung aufdeckt — dann
  **melden**, nicht selbst die Liste ändern; die Liste ist Verhalten, E-MYS-101/102).

### Nachweise im Bericht

- `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank.
- Vor dem Bau: kurz zeigen, dass der neue Prüffall **ohne** die Änderung fehlschlägt, indem du
  testweise einen erfundenen Eintrag (`karte.js`) in eine **Kopie** der Liste im Prüffall
  einsetzt oder die Prüffälle zuerst gegen eine absichtlich unvollständige Liste laufen lässt
  (kleinste Form genügt; keine Änderung an `sw.js` dafür).
- Ergebnis der Prüffälle nennen (Anzahl gesamt/erfolgreich/fehlgeschlagen/übersprungen).
- Tabellenzahl unverändert: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l`
  (Stand 46) — neue Tabellen gibt es hier nicht.

### Grenzen

Kein Eingriff in `~/webprojects/rwi` oder `~/webprojects/buergerlobby`. Keine Änderung an
`src/Mys.Web/wwwroot/sw.js` außer einer unvermeidbaren Korrektur (dann im Bericht begründen).
Blockierende Frage höchstens eine.
