# Auftrag an Zoo Code

Kennung: MYS-09-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09f · Nachbesserung: veraltete Programmdateien im Browser (Service-Worker-Ablage) und ORTSSUCHE

Rolle: **Nachbesserung**. Befund aus Bernds zweitem Test am 29.12.2026, 12:45:

- Die api-Aufrufe kamen an: `GET /api/mys/v1/orte?land=DE&name=Wassenberg` → **200** mit genau einem
  Treffer. Die Oberfläche zeigte trotzdem „kein Ort gefunden“.
- Ursache: `src/Mys.Web/wwwroot/sw.js` hat `FASSUNG = 'v1'` **unverändert** gelassen, obwohl in
  WP-09e `app.js`, `anmelden.js`, `konto.js` geändert wurden. Die Ablage (Cache-Name `mys-app-v1`)
  liefert die **alten** Skripte aus; die neu geladene HTML-Vorlage ruft `ortAnzeige(o)` auf, das es im
  alten `anmelden.js` nicht gibt → Anzeige bricht ab, obwohl die Antwort da ist.
- Zweiter Befund aus demselben Protokoll: `GET /orte?land=DE&plz=H%C3%BCckelhoven` usw. Der Nutzer
  hatte „Suche nach: Postleitzahl“ stehengelassen und einen Ortsnamen getippt → Antwort **leer**,
  Meldung „kein Ort gefunden“. Der Unterschied der beiden Suchwege ist nicht selbsterklärend.
- Dritter Befund: `landkreis` zeigt bei Wassenberg „Regierungsbezirk Köln“ (`admin2_name`); im
  deutschen GeoNames ist der Kreis aber `admin3_name` („Kreis Heinsberg“).

### Entscheidung (Hermes, E-MYS-127)

1. **`FASSUNG` in `sw.js` wird auf `'v2'` erhöht.** Ab jetzt ist das Fassungsband eine Pflicht bei
   **jeder** Änderung an einer gelisteten Datei; die Regel wird in `sw.js` als Kommentar und in
   `uistructure.md` (Abschnitt PWA/Offline) festgehalten: „Bei jeder Änderung an einer gelisteten
   Programmdatei FASSUNG erhöhen; sonst liefert der Browser die alten Dateien aus.“
2. **Ortsauswahl bekommt ein einziges Suchfeld ohne „Suche nach“-Auswahl:** sind alle Zeichen Ziffern
   (Leerzeichen erlaubt), wird nach Postleitzahl gesucht, sonst nach Ortsname. Der Doppelfall
   „Buchstabe bei Postleitzahl“ entfällt. Platzhalter „z. B. 41849 oder Wassenberg“.
3. **`landkreis` = `admin3_name`, falls vorhanden, sonst `admin2_name`** (deutsche Kreisebene; bei
   Ländern ohne admin3 bleibt die bisherige Angabe). Die PLZ- und Namenssuche sowie die Nachbarorte
   liefern dieses Feld. Dokumentation (01-mys-schnittstelle.md Zeilen „Orte suchen“ und „Orte in der
   Nähe“, uistructure.md) anpassen; für Wassenberg ist das Ergebnis „Kreis Heinsberg“,
   Region „Nordrhein-Westfalen“, PLZ 41849.
4. Kein neuer Baustein, keine Bibliothek, keine Schemaänderung, kein Eingriff in RWI/Bürgerlobby.

### Ziel

- `sw.js`: `FASSUNG = 'v2'`, Kommentarregel; `PLANS/…` nicht nötig.
- `wwwroot/anmelden.html`, `anmelden.js`, `konto.html`, `konto.js`, `index.html`, `app.js`: Auswahlfeld
  `suchart` entfernt; Suchfunktion erkennt Ziffernfolge gegen Ortsname selbst (auch in „Ort wählen“ und
  „Ort wechseln“). Bei leerer Eingabe bleibt die Meldung „Bitte gib eine Postleitzahl oder einen
  Ortsnamen ein.“; bei Namenssuche mit Umlauten gelten dieselben Regeln wie bisher.
- `OrtRepository`/`OrteEndpunkte`: `landkreis` = COALESCE(NULLIF(admin3_name,''), NULLIF(admin2_name,'')).
  Testfälle in `tests/Mys.Tests/OrteEndpunktTests.cs` um den deutschen Kreis (admin3 vor admin2)
  ergänzen und den Wassenberg-Fall auf `Kreis Heinsberg`/`Kreis Heinsberg`-Fall umstellen; `plz`
  (41849) und Region bleiben.
- Gegenprobe am laufenden Dienst erlaubt und verlangt: `dotnet build -c Release` und **Neustart der
  Einheit `mys-demo`** ist für diese Prüfung ausdrücklich erlaubt; danach `curl -s
  http://127.0.0.1:5088/sw.js | grep FASSUNG`, `curl "http://127.0.0.1:5088/api/mys/v1/orte?land=DE&name=Wassenberg"`
  und `...&plz=41849` (beide Treffer mit Landkreis Kreis Heinsberg, Region Nordrhein-Westfalen,
  PLZ 41849) sowie `curl http://127.0.0.1:5088/anmelden.html | grep -c "suchart"` = 0. Die Einheit
  `rwi-demo` und die Datenbank `mys_demo` (nur lesend) bleiben unangetastet.
- `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` alle grün (Zahl im Bericht).

### Abnahme

Kurzbericht mit den Gegenproben und der neuen Fassung. Keine Folgeaufträge.
