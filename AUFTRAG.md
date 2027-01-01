# Auftrag an Zoo Code

Kennung: MYS-12-16
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-16 · Benachrichtigungen: Hinweiszeile „Neu seit deinem letzten Besuch" in fester Reihenfolge

Rolle: **eine Schemaänderung, Datenweg, zwei Endpunkte, Oberfläche, Prüffälle, Doku.**
Grundlage: `uistructure.md` § 19.9 (Z. 1043) und § 19; `datastructure.md` konto-Abschnitt;
`docs/01-mys-schnittstelle.md`; `docs/entscheidungen.md` **E-MYS-160** — diese Datei und
`AUFTRAG.md`/`docs/entscheidungen.md` sind **nicht** Teil des Pakets.

### Ausgangslage (im Bericht mit Zeilen belegen)
1. `konto` (`db/mys-schema.sql` Z. 127–160) hat kein Feld für „zuletzt gesehen". Die Start-Übersicht
   (A12, `uistructure.md` § 19) zeigt Bestand, aber keinen Hinweis darauf, was **seit dem letzten
   Besuch** neu ist; § 19.9 führt Benachrichtigungen als `[VOR]` mit fester Reihenfolge.
2. Ungelesene Nachrichten gibt es bereits: `GespraechRepository.EigeneAktiveAsync` (Z. 182) liefert
   je Gespräch `ungelesen` (Z. 197), ausgegeben über `GET /api/mys/v1/gespraeche`
   (`src/Mys.Web/KontaktEndpunkte.cs` Z. 88).
3. Beiträge lassen sich ab einem Zeitpunkt lesen: `PinnwandAblaeufe.PinnwandLesenAsync(...)` nimmt
   `DateTimeOffset? von` (Z. 58–67).
4. `src/Mys.Web/wwwroot/app.js` lädt die Nachrichten in `nachrichtenLaden()` (Z. 434 ff.) und filtert
   `ungelesen > 0` (Z. 452). `index.html` Z. 58 ff. beginnt den Hauptbereich mit Block 1.

### Entscheidung (E-MYS-160, genau so umsetzen)
1. **Schema:** `konto` bekommt `benachrichtigungen_gesehen_am timestamptz` (leer erlaubt), direkt
   nach `zuletzt_angemeldet_am` (`db/mys-schema.sql` Z. 144). **Keine neue Tabelle** → kein neuer
   Aufräum-Block in `tests/Mys.Tests/*.cs`. Bei Kontolöschung wird die Spalte mit geleert
   (`datastructure.md` Löschfolge im konto-Abschnitt ergänzen).
2. **Datenweg:** neue Datei `src/Mys.Data/BenachrichtigungAblaeufe.cs` mit
   - `record BenachrichtigungZeile(art, anzahl, titel, zeit)` (JSON-Namen `art`, `anzahl`, `titel`,
     `zeit`; `art` ist `"nachricht"` oder `"neuigkeit"`),
   - `record BenachrichtigungListe(gesehen_am, nachrichten, neuigkeiten, gesamt)` (JSON-Namen
     `gesehen_am`, `nachrichten`, `neuigkeiten`, `gesamt`),
   - `BenachrichtigungenLesenAsync(Guid kontoId, DateTimeOffset jetzt)`:
     Schwelle = `benachrichtigungen_gesehen_am`, sonst `erstellt_am` des Kontos (ein frisches Konto
     wird nicht mit Altem überschwemmt). `nachrichten` = die Gespräche aus
     `EigeneAktiveAsync` mit `ungelesen > 0`, verdichtet zu **einer** Zeile (Art `nachricht`,
     `anzahl` = Summe der ungelesenen, `titel` = „Neue Nachrichten", `zeit` = Zeitpunkt der letzten
     Nachricht, falls der Übersichtsdatensatz ihn führt, sonst `null`). `neuigkeiten` =
     `PinnwandLesenAsync(ort des Kontos, 50, null, null, kontoId, von: Schwelle)`, gefiltert auf
     `veroeffentlicht_am > Schwelle`, verdichtet zu **einer** Zeile (Art `neuigkeit`, `anzahl`,
     `titel` = „Neue Beiträge in deiner Nachbarschaft", `zeit` = jüngster). `gesamt` = Summe beider
     `anzahl`. Reihenfolge ist **strukturell**: `nachrichten` steht vor `neuigkeiten`, im Dienst
     festgelegt, nicht im Browser.
   - `GesehenMarkierenAsync(Guid kontoId, DateTimeOffset jetzt)` → setzt die Spalte.
3. **Endpunkte:** neue Datei `src/Mys.Web/BenachrichtigungEndpunkte.cs` mit `Map`, eingetragen in
   `src/Mys.Web/DependencyInjection.cs` neben Z. 60 (`BenachrichtigungEndpunkte.Map(endpoints);`):
   `GET /api/mys/v1/benachrichtigungen` (Sitzung Pflicht, sonst **401**; Ort aus dem Konto, kein
   Parameter) und `POST /api/mys/v1/benachrichtigungen/gesehen` → **204**. Keine Gastvariante.
4. **Oberfläche:** `index.html` über Block 1 eine Hinweiszeile (nur angemeldet, nur wenn
   `hinweise.gesamt > 0`): „Neu seit deinem letzten Besuch:" + **zuerst** Nachrichten, **dann**
   Neuigkeiten (Wortlaut aus `hinweise.nachrichten[0].titel`/`.anzahl` und
   `hinweise.neuigkeiten[0].titel`/`.anzahl`), daneben Knopf „Als gelesen markieren". In `app.js`
   `hinweiseLaden()` (in `init()` nach `nachrichtenLaden()` aufrufen, nur wenn `konto`) und
   `hinweiseGelesenMarkieren()` (POST, danach neu laden). Kein Badge, kein Zähler im Kopf.
5. **`sw.js`:** `FASSUNG = 'v16'` → `'v17'` (Z. 9); Fassungsprüfungen in `tests/Mys.Tests/` mitziehen.
6. **Prüffälle** in neuer Datei `tests/Mys.Tests/BenachrichtigungTests.cs` (mindestens vier), Aufbau
   wie `tests/Mys.Tests/ReichweiteAnzeigeTests.cs`: (a) ohne Sitzung 401; (b) Konto mit einer
   ungelesenen Nachricht und einem neuen Beitrag → beide Listen gefüllt, `gesamt` = Summe,
   `nachrichten` vor `neuigkeiten`; (c) ein Beitrag **vor** der Schwelle erscheint nicht;
   (d) `POST …/gesehen` → 204, danach `gesamt` = 0 und `gesehen_am` gesetzt.
7. **Doku:** `datastructure.md` (Spalte im konto-Abschnitt + Löschfolge, Fassung hoch),
   `docs/01-mys-schnittstelle.md` (beide Endpunkte, Antwortfelder, Fassung hoch), `uistructure.md`
   § 19.9 „gebaut mit `MYS-12-16`" + UI-02 (`index.html`, `app.js`, `sw.js` Fassung `v17`),
   `README.md` § 1.8 Punkt 3 („Benachrichtigungen gebaut") und Paketliste um `12-16`, Fassung hoch.

### Erlaubte Dateien (nur diese)
`db/mys-schema.sql`, `src/Mys.Data/BenachrichtigungAblaeufe.cs` (neu),
`src/Mys.Web/BenachrichtigungEndpunkte.cs` (neu), `src/Mys.Web/DependencyInjection.cs`,
`src/Mys.Web/wwwroot/index.html`, `src/Mys.Web/wwwroot/app.js`, `src/Mys.Web/wwwroot/sw.js`,
`tests/Mys.Tests/BenachrichtigungTests.cs` (neu), `tests/Mys.Tests/OberflaecheTests.cs`,
`tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`, `datastructure.md`, `uistructure.md`,
`README.md`, `docs/01-mys-schnittstelle.md`, `BERICHT.md`.
**Nicht anfassen:** `docs/entscheidungen.md`, `AUFTRAG.md`, alles unter `src/Mys.Core/Rwi/`,
`scripts/`, `src/Mys.Web/BeitragEndpunkte.cs`, `src/Mys.Data/GespraechRepository.cs` (nur lesen).

### Prüfungen (im Bericht mit Zahlen)
- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler).
- Voller Lauf mit **eigener frischer** Prüfdatenbank (`CREATE DATABASE mys_test_… OWNER mys`,
  `ALTER USER mys PASSWORD` vorher, `MYS_TEST_CONNECTION=…` Port 5435) — Ausgangslage **461**,
  danach 461 + neue Fälle, 0 fehlgeschlagen. Neue Tabellen gibt es nicht; die Spalte kommt über
  `db/mys-schema.sql` in die Prüfdatenbank.
- `grep`-Belege: `benachrichtigungen_gesehen_am` in `db/mys-schema.sql` und `datastructure.md`;
  `FASSUNG = 'v17'`; Gegenprobe `grep -rn "v16" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` →
  kein Treffer; `BenachrichtigungEndpunkte.Map` in `DependencyInjection.cs`.
- Prüfsummen in UI-02 selbst nachrechnen (`sha256sum`) und im Bericht nennen.
