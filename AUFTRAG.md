# Auftrag an Zoo Code

Kennung: MYS-09-01
Freigabe: WARTE
Auto-Weiter: NEIN

## WP-09e · Nachbesserung aus Bernds erstem Test: Ortsauswahl unmissverständlich

Rolle: **Nachbesserung** (Betrieb). Befund aus Bernds Durchstich der Testinstanz am 27.12.2026: Die Suche
nach „Wassenberg“ liefert **drei gleich beschriftete Treffer** – Wassenberg (Stadt, 41849, Kreis Heinsberg),
Wassenberg (Verwaltungsgebiet `A/ADM4`, gleicher Ort) und Wassenberg (`S/FRM`, ein Hof in Niedersachsen,
Landkreis Vechta). Die Oberfläche zeigt nur den Namen; Bernd konnte nicht erkennen, welchen er wählen muss.

### Entscheidung (Hermes, E-MYS-125)

1. **Die Namenssuche für die Ortsauswahl bietet nur bewohnte Orte an** – `feature_class = 'P'`
   (PPL, PPLA*, PPLL, PPLX …). Verwaltungsgebiete (`A/ADM4`) und sonstige Objekte (`S/FRM`, Höfe,
   Schulen, Kirchen) bleiben in der `ort`-Tabelle und behalten ihre Kennungen (ORT-01), erscheinen aber
   **nicht** in Trefferlisten der Namenssuche. Die **PLZ-Suche bleibt unverändert** (sie liefert über
   `ort_plz` weiter genau die zugeordneten Orte).
2. **Jeder Treffer nennt unterscheidende Angaben**, soweit vorhanden: **PLZ**, **Landkreis** (`admin2_name`)
   und **Bundesland/Region** (`admin1_name`). Ohne Angabe entfällt das Feld, kein Platzhalter.
3. Damit bleiben gleichnamige Orte (z. B. Neustadt an der Weinstraße vs. Neustadt in Sachsen)
   unterscheidbar; die Auswahl wird für Personen ohne Vorwissen eindeutig.

### Ziel

1. **`GET /api/mys/v1/orte`** (Namenssuche): nur Orte mit `feature_class = 'P'`; Antwort je Treffer
   erweitert um `plz` (Liste der zugeordneten Postleitzahlen, aufsteigend; leer, wenn keine),
   `landkreis` (`admin2_name`, null wenn leer) und `region` (`admin1_name`, null wenn leer).
   Reihenfolge und Höchstzahl 20 bleiben. `plz`-Suche unverändert in der Filterlogik (alle über
   `ort_plz` gefundenen Orte), Antwort aber in derselben erweiterten Form.
   Fundstellen: `src/Mys.Data/OrtRepository.cs` (Suchabfrage; keine Schemaänderung),
   `src/Mys.Web/OrteEndpunkte.cs` (Antwortmodell `OrtZeile`).
2. **Oberfläche** (`wwwroot/anmelden.js`, `wwwroot/konto.js`, `wwwroot/app.js` und die zugehörigen
   HTML-Vorlagen – überall dort, wo die Ortssuche/-auswahl erscheint): Trefferzeile zeigt
   **Name · PLZ · Landkreis, Region**, z. B. „Wassenberg · 41849 · Kreis Heinsberg, Nordrhein-Westfalen“;
   in der Trefferliste der Konto-Anlage als klickbare Zeile, in „Orte in der Nähe“ ebenso. Fehlende
   Angaben werden übersprungen. Vorlesetext/Wert der Schaltfläche bleibt der Ortsname plus Zusatz
   (Schaltflächenbeschriftung darf mehrzeilig sein). Keine neue Bibliothek, gleiche Gestaltung.
3. **Schnittstellendokument** `docs/01-mys-schnittstelle.md` (Zeile „Ortskatalog: Orte suchen“) und
   `uistructure.md` anpassen; in `README.md` und `datastructure.md` **nur**, wo die Trefferliste oder
   die Unterscheidbarkeit beschrieben ist – nichts sonst umschreiben.
4. **Tests** (`tests/Mys.Tests/`): (a) Namenssuche „Wassenberg“ mit Ort des Kreis Heinsberg liefert
   **genau einen** Treffer der Klasse `P` mit PLZ 41849, Landkreis „Kreis Heinsberg“, Region
   „Nordrhein-Westfalen“; (b) ein `A/ADM4`- und ein `S/FRM`-Eintrag mit gleichem Namen erscheinen
   **nicht**; (c) gleichnamige bewohnte Orte in zwei Ländern sind über Landkreis/Region
   unterscheidbar; (d) PLZ-Suche liefert weiter die PLZ-Zuordnung mit den neuen Feldern.
5. **Gegenprobe an der Probe-Datenbank** (nur lesend gegen `mys_demo` im Container `mys-mys-db-1`
   zulässig, keine Schreibvorgänge): `Wassenberg` → ein Treffer, `Neustadt` → mehrere mit
   unterscheidenden Angaben. Ergebnis in `BERICHT.md` nennen.
6. **Keine** Schemaänderung, **kein** neuer Import, **kein** Eingriff in RWI/Bürgerlobby, **keine**
   Änderung an `ortsimport`; die Testinstanz (`~/mys-demo`) wird **nicht** gestartet oder verändert.

### Abnahme

- `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` alle grün (Zahl im Bericht).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge.
