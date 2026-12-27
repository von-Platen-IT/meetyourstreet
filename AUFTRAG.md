# Auftrag an Zoo Code

Kennung: MYS-08-06
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09b · Umzugslauf-Werkzeug und Weiterleitungstabelle

Rolle: **Programm + Nachweis**. **MYS-08-05 ist geprüft und bestanden**: `docs/06-betrieb-fuer-fremde.md` (Betriebsanleitung, NFA-11) und `SECURITY.md` (Weg für Sicherheitsmeldungen, O6) liegen vor; Stichproben gegen das Projekt hielten (global.json 10.0.100, compose.yaml postgres:19 auf Port 5435, `tools/Mys.Ortskatalog` mit `--land/--dump/--zip/--schema/--connection-env/--help`, die Heimatadresse-Meldungen in `src/Mys.Core/Heimatadresse.cs`, `.env.example` mit leeren Platzhaltern, `db/mys-schema.sql`, `artifacts/` mit den drei `.nupkg`); keinen Code geändert. Dieses Paket setzt **WP-09** fort (README § 9): das **Umzugslauf-Werkzeug** `tools/Mys.Umzug/` samt **Weiterleitungstabelle** (README § 5.6, E22; Prüffall ZM9). **Änderungen am RWI, an dessen Quelltext oder an einem fremden Projekt sind verboten.**

### Ziel

1. **Nachtrag in `datastructure.md`** (Regel V0: erst hier, dann SQL): neue Tabelle `weiterleitung` (Zweck: Umzugslauf, alte Ortsadresse → neue Kennung/Adresse) in der Tabellenübersicht und ein eigener Abschnitt mit den Spalten unten. Gegenprobe in beide Richtungen wie bei den anderen Tabellen.
2. **`db/mys-schema.sql`**: `CREATE TABLE weiterleitung` im Stil der vorhandenen Tabellen (Kommentare, Fremdverweise, Typen wie in `datastructure.md`).
3. **Umzugslauf-Logik**, prüfbar abgetrennt in `src/Mys.Data/Umzug/` (nicht im Werkzeug): die sechs Schritte aus README § 5.6 in dieser Reihenfolge. RWI-Ansprache **ausschließlich** über das vorhandene `IRwiZugriff` (`KarteAnlegenAsync`, `KarteWiderrufenAsync`); kein zweiter Weg zur Datenhaltung, kein neues RWI-Verhalten.
4. **`tools/Mys.Umzug/`** (Console, Vorbild `tools/Mys.Ortskatalog`): dünne Hülle über der Logik. Schalter: `--alt <alte Heimatadresse>`, `--neu <neue Heimatadresse>`, `--connection-env NAME` (Standard `MYS_CONNECTION`), `--rwi-adresse <url>` (sonst aus `MeetYourStreet__RwiAdresse`), `--probelauf` (zeigt die geplanten Schritte, ändert **nichts** — weder Datenbank noch RWI), `--help`. Fehlt `--alt` oder `--neu`, bricht das Werkzeug mit einer Meldung ab.
5. **Eintrag in `Mys.slnx`** für das neue Projekt unter `/tools/`.
6. **Prüfungen** in `tests/Mys.Tests`: Prüffall ZM9 auf kleiner Datenmenge mit einem **Fake-`IRwiZugriff`** (kein echtes RWI): Adresse tauschen, jede Kennung nachrechnen, `weiterleitung` enthält eine Zeile je öffentlichem Objekt, Kartenzahl vorher = nachher. Gegenproben: `--probelauf` schreibt nichts; ein Abbruch mitten im Lauf lässt den Bestand unverändert bzw. nachholbar; private Objekte (Konten, Nachrichten) werden **nicht** angefasst.

### Tabelle `weiterleitung` (entschieden, E-MYS-114)

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung |
|---|---|---|---|
| `alte_adresse` | Text | Primärschlüssel, nicht leer | die alte, aus der alten Heimatadresse gebildete Adresse des Objekts |
| `neue_adresse` | Text | nicht leer | die neue Adresse desselben Objekts |
| `neue_kennung` | Text | leer erlaubt | die neue RWI-Kennung (UUIDv5); leer, wenn das Objekt keine Karte hat |
| `beitrag_id` | UUIDv7 | Fremdverweis auf `beitrag`, leer erlaubt | betroffener Beitrag, sofern vorhanden |
| `angelegt_am` | Zeitpunkt | nicht leer | Zeitpunkt des Eintrags (Umzugslauf) |

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. **Kein** Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt, keine Verbraucherkopie.
- **Die neue Tabelle `weiterleitung` muss in JEDEM Aufräum-Block der Tests eingetragen werden** — die Blöcke (`DROP … CASCADE`) sind über `tests/Mys.Tests/*.cs` dupliziert; fehlt der Eintrag, scheitert der nächste Test am doppelten `CREATE TABLE`. Beleg: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` und dieselbe Zahl mit dem Muster `DROP[[:space:]]*TABLE IF EXISTS.*weiterleitung`.
- Nur Bezeichner, Schalter, Dateien und Spalten nennen, die es wirklich gibt. Vor dem Schreiben gegen `src/Mys.Data` (`IRwiZugriff`, `BeitragRepository`), `datastructure.md` § 26 (`beitrag`: `rwi_kennung`, `rwi_adresse`, `veroeffentlichungs_status`, `zustand`), `tools/Mys.Ortskatalog/Program.cs` (Muster der Hülle) und `Mys.slnx` prüfen.
- Keine Geheimnisse, keine echten Betreiberangaben, keine festen Adressen im Code (A1–A5, ZM8); die Adressen kommen aus den Schaltern bzw. der Konfiguration.
- Keine Git-Befehle.

### Erlaubte Änderungen

`datastructure.md`, `db/mys-schema.sql`, `src/Mys.Data/Umzug/` (neu), `tools/Mys.Umzug/` (neu), `Mys.slnx`, `tests/Mys.Tests/`, `docs/wp-09-pruefprotokoll.md` (neu), `BERICHT.md`.

### Abnahme

- `dotnet build Mys.slnx` ohne Fehler, `dotnet test --solution Mys.slnx` grün — die Zahl im Bericht nennen und die vorgewiesenen Werte sind selbst nachzufahren.
- `datastructure.md` und `db/mys-schema.sql` deckungsgleich für `weiterleitung`; Gegenprobe beidseitig.
- Prüffall ZM9 belegt: Kennungen nachgerechnet, `weiterleitung` vollständig, Kartenzahl vorher = nachher; `--probelauf` schreibt nichts; privates unberührt.
- `tools/Mys.Umzug/` als eigener Aufruf belegt: Start mit `--help` nennt die Schalter.
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
