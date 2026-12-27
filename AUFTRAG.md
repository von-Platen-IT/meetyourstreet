# Auftrag an Zoo Code

Kennung: MYS-08-15
Freigabe: WARTE
Auto-Weiter: NEIN

## WP-08l · Stufe-1-Abnahme durch Bernd vorbereiten (Abnahmeplan für die äußeren Grenzen)

Rolle: **Dokument** (kein Programmcode, keine Tests, kein Container). **MYS-08-14 ist geprüft und bestanden** (WP-08k): `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` **391 gesamt/391 erfolgreich/0 fehlgeschlagen/0 übersprungen** (eigene Prüfdatenbank); die vier Kontrast-Funde sind behoben, `.btn-outline-danger` als Paar aufgenommen; `app.css` führt weiterhin **keine** eigenen Farbwerte (nur `var()` auf Bootstrap-Variablen); `bootstrap.min.css` byte-gleich (SHA-256 `c9d46529…` = UI-02); Tabellenzahl 46 unverändert; `~/webprojects/rwi` und `~/webprojects/buergerlobby` unberührt.

### Ausgangslage

Alle technisch prüfbaren Muss-Anforderungen der Stufe 1 sind belegt (`docs/08-abnahmeprotokoll.md` § 1–§ 4). Offen sind ausschließlich die **äußeren Grenzen** — Personen-, Geräte- und Browserproben, die nur Bernd auf seinen Geräten und mit echten Personen durchführen kann — sowie der Einbau in das fremde Schwesterprojekt `buergerlobby.org` (M28, gesonderter Auftrag nach E-MYS-104). Es fehlt eine **einzige übersichtliche Sammelseite**, die diese Reste bündelt, für jeden Rest die **Fundstelle der Schritte** nennt (statt sie abzuschreiben) und für die beiden Personenproben — die bisher keinen Schrittkatalog haben — konkrete Schritte ergänzt.

### Ziel

1. **Neu `docs/07-abnahme-durch-bernd.md`** — der Abnahmeplan (Vorlage, die Bernd ausfüllt; sie ersetzt die Abnahme nicht):
   - **Kopf:** Fassung, Stand (27.12.2026), Zweck; dieser Plan **bereitet die Abnahme durch Bernd vor** und ersetzt sie nicht (`[ENT]` E-MYS-123).
   - **§ 1 Stand:** Stufe 1 technisch belegt — Verweis auf `docs/08-abnahmeprotokoll.md` § 4; knappe Nennung, was noch offen ist.
   - **§ 2 Rest-Tabelle:** je offener Rest eine Zeile mit den Spalten **Anforderung/Fall → Fundstelle der Schritte → was Bernd festhält**. Aufzunehmen: M20, NFA-05-Personenteil, M25/M26 (Ernstfall), T-06, T-07, T-08, T-09, T-10, T-11 (M43–M48), M28. Die Schritte der T-Fälle stehen im Prüfkatalog von `plans/06-echtzeit-pwa.md` (Zeilen T-01…T-11) und in `docs/wp-06e-pruefprotokoll.md` (Abschnitt „Offen" in `plans/06-nachweis.md`); **diese Schritte nicht abschreiben** — nur die Fundstelle und die Kennung nennen. Für M28 die Fundstelle `docs/06-betrieb-fuer-fremde.md` und den Hinweis auf E-MYS-104.
   - **§ 3 Personenproben (neu — diese Schritte fehlen bisher):** konkrete Schrittfolge für **M20 und den NFA-05-Personenteil** (eine Person über 60 ohne Chat-Erfahrung): Konto anlegen → Aushang schreiben → antworten, **ohne fremde Hilfe**; dazu Beobachtungsfragen (Tastaturbedienung ohne Maus, Schriftgröße ≥ 16 px, Ziele ≥ 44 px, Fokus deutlich sichtbar, Fehler melden sich verständlich mit Vorschlag). Und für den **M25/M26-Ernstfall**: zwei Personen — eine meldet einen Beitrag und blockiert ein Konto, eine moderiert (sieht Meldung und beigefügten Inhalt, **nicht** das ganze private Gespräch); was zu beobachten ist. Nur künstliche Testdaten (plans/06-echtzeit-pwa.md, „Prüfkatalog").
   - **§ 4 Rückmeldung:** Vorlage je Fall — Datum, geprüfte Fassung, Gerät/Browser + Version, Pfad, Soll/Ist, Ergebnis (**bestanden / fehlgeschlagen / nicht geprüft**), Beleg. Satz: kein offener Fall zählt als bestanden; Größenemulation ersetzt kein Gerät (aus `plans/06-echtzeit-pwa.md`).
   - **§ 5 Einbau in `buergerlobby.org` (M28):** äußere Grenze; gesonderter Auftrag (E-MYS-104) — nur benennen, **nicht** ausführen.
2. **`docs/08-abnahmeprotokoll.md` § 4:** den Absatz „**Äußere Grenzen:**" um **einen** Verweis auf `docs/07-abnahme-durch-bernd.md` ergänzen (Sammelseite für diese Reste). **Sonst nichts** in § 4 und nichts in § 1–§ 3 ändern.
3. **Aufräumen:** keine neue Tabelle (die Aufräum-Blöcke `DROP … CASCADE` in `tests/Mys.Tests/*.cs` **unverändert** lassen); **keine** Probecontainer, **kein** Browser, **kein** RWI-Lauf, **kein** Git-Befehl.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. **Kein** Programmcode in `src/`, `db/`, `tests/`; **keine** Änderung an Vorlagen, Skripten oder Bibliotheken. **Kein** Eingriff in `~/webprojects/rwi` oder `~/webprojects/buergerlobby` selbst.
- Keine Zugangsdaten, keine echten Betreiberangaben, keine erfundenen Zahlen oder Ergebnisse. Alles Offene bleibt Offenes.
- **Nur Bezeichner nennen, die es wirklich gibt.** Vor dem Schreiben gegen die Quellen prüfen: `docs/08-abnahmeprotokoll.md` (§ 1–§ 4), `plans/06-echtzeit-pwa.md` (Prüfkatalog), `plans/06-nachweis.md`, `docs/wp-06e-pruefprotokoll.md`, `docs/06-betrieb-fuer-fremde.md`, `README.md` § 7.1/§ 7.2. Die Kennungen T-01…T-11 und M-/NFA-Kennungen **wörtlich** aus den Quellen übernehmen (keine erfundenen Fälle).
- **Selbstnachweis:** `dotnet build Mys.slnx` → **0 Warnungen/0 Fehler** (kein Testlauf nötig — kein Code, keine Tabelle). Änderungsumfang ohne Git belegen: `find . -newermt '-3 hours' -type f -not -path '*/bin/*' -not -path '*/obj/*' -not -path './.git/*' -printf '%TH:%TM %p\n' | sort` und gegen die erlaubte Liste halten. Tabellenzahl melden: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` (unverändert 46).

### Erlaubte Änderungen

`docs/07-abnahme-durch-bernd.md` (neu), `docs/08-abnahmeprotokoll.md` (§ 4, nur der Verweis), `BERICHT.md`.

### Abnahme

- `docs/07-abnahme-durch-bernd.md` vorhanden; nennt je offenen Rest die **Fundstelle** der Schritte; **wiederholt** die T-Schritte **nicht**; enthält die Schrittfolge der Personenproben (M20, NFA-05-Personenteil, M25/M26-Ernstfall) und die Rückmeldungs-Vorlage; benennt M28 als äußere Grenze (E-MYS-104).
- `docs/08-abnahmeprotokoll.md` § 4 verweist auf die neue Seite; § 1–§ 3 unverändert.
- `dotnet build Mys.slnx` 0/0; keine neue Tabelle (46); `src/`, `db/`, `tests/` unberührt; kein Probecontainer zurückgelassen.
- `~/webprojects/rwi` und `~/webprojects/buergerlobby` unberührt (leerer `git status --short`).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
