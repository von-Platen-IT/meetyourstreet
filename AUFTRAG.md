# Auftrag an Zoo Code

Kennung: MYS-12-28
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-28 · Die Antwort erbt die Reichweite ihres Beitrags

Rolle: **eine Zeile beim Anlegen, ein Vergleich beim Bearbeiten, ein Enum-Wert, Prüffälle, Doku.** Keine neue Spalte, keine Tabelle, keine Migration, kein RWI-Aufruf, kein `scripts/`-Eingriff, **keine Oberflächendatei** (also `sw.js` bleibt `v23`).
Grundlage: `src/Mys.Data/BeitragAblaeufe.cs` Z. 190–231 (`AntwortenAsync`, Eintrag mit `OrtId = elternteil.OrtId`, `Art = elternteil.Art`, **ohne** `Kreis`), Z. 7–15 (`enum BeitragAnlegenFehler`), Z. 469–545 (`BearbeitenAsync`, `kreisWert = kreis ?? beitrag.Kreis` Z. 517, Verfasserprüfung Z. 507–510), `src/Mys.Data/BeitragRepository.cs` Z. 94–96 (leerer Kreis → `KreisAusVoreinstellungAsync`) und Z. 168–181, `src/Mys.Web/BeitragEndpunkte.cs` Z. 453–489 (Kreisprüfung im PATCH) und der `switch` auf `ergebnis.Fehler` darunter, `db/mys-schema.sql` Z. 262 (`beitrag.kreis text NOT NULL DEFAULT 'nachbarschaft' CHECK (…'heimatort','nachbarschaft')`), `docs/entscheidungen.md` **E-MYS-172**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. Beim Anlegen setzt `AnlegenAsync` den Kreis aus der Konto-Voreinstellung (`BeitragRepository.HerkunftKreisAsync`, aufgerufen im Endpunkt), `SichernAsync` füllt ihn nur dann nach, wenn er leer ist (Z. 94–96).
2. `AntwortenAsync` baut seinen `BeitragEintrag` selbst (Z. 219–231) und setzt `OrtId`, `Art`, `Text`, `ElternbeitragId` — `Kreis` bleibt `string.Empty`, also greift die Nachfüllung aus der Voreinstellung des **Antwortenden**.
3. Der PATCH kann seit `MYS-12-27` `kreis` bei **jedem** eigenen Beitrag ändern, auch bei einer Antwort (`BeitragAblaeufe.BearbeitenAsync` prüft nur den Verfasser).

### Umsetzung
1. **Vererbung beim Anlegen:** in `BeitragAblaeufe.AntwortenAsync` im `BeitragEintrag` die Zeile `Kreis = elternteil.Kreis,` direkt hinter `Art = elternteil.Art,` ergänzen. Sonst nichts ändern (Reihenfolge von `SichernAsync`, `IndexierenAsync`, `VeroeffentlichenAsync` bleibt).
2. **Enum:** `BeitragAnlegenFehler` (Z. 7–15) bekommt als **letzten** Wert `ReichweiteGeerbt`.
3. **Bearbeiten:** in `BeitragAblaeufe.BearbeitenAsync` **nach** der Verfasserprüfung (Z. 507–510, damit ein Fremder weiter `403` bekommt und nichts über die Antwort erfährt) und **vor** der Berechnung von `kreisWert`: ist `kreis is not null` **und** `beitrag.ElternbeitragId is not null`, dann `return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.ReichweiteGeerbt);`.
4. **Endpunkt:** im `switch` von `BeitragEndpunkte.BearbeitenAsync` (der Block mit `NichtErlaubt`/`NichtGefunden`) einen Fall ergänzen: `400`, `ProblemHelfer.Fehler(http, 400, "eingabe", "Ungueltige Eingabe", "Die Reichweite einer Antwort folgt ihrem Beitrag.")`. Reihenfolge der übrigen Fälle unverändert.
5. **Prüffälle** (keine neue Tabelle, also kein neuer Aufräum-Block):
   - `tests/Mys.Tests/BeitragTests.cs` (Ablauf/Ablage): (a) Antwortender mit Voreinstellung `nachbarschaft` antwortet auf einen Beitrag mit `kreis = heimatort` → die gespeicherte Antwort hat `heimatort`; (b) umgekehrt: Voreinstellung `heimatort`, Elternbeitrag `nachbarschaft` → Antwort `nachbarschaft`; (c) `BearbeitenAsync` mit `kreis` auf einer Antwort → `ReichweiteGeerbt`, gespeicherter Kreis unverändert, `bearbeitet_am` unverändert; `PATCH`-Ablauf ohne `kreis` (nur `text`) auf einer Antwort → `Keiner`.
   - `tests/Mys.Tests/BeitragBearbeitenEndpunktTests.cs`: (d) `PATCH {kreis:"heimatort"}` auf die eigene **Antwort** → `400` mit dem Satz, danach `GET /beitraege/{id}` liefert den geerbten Wert; (e) `PATCH {text:…}` auf die eigene Antwort → `200`; (f) ein Fremder `PATCH {kreis:…}` auf die Antwort → `403` (nicht `400`).
   - `tests/Mys.Tests/BeitragAntwortTests.cs`: die Antwort trägt in der `201`-Antwort `kreis` = Reichweite des Elternbeitrags.
6. **Doku:** `docs/01-mys-schnittstelle.md` Z. 31 (Zeile **Antworten**) — „Art, Ort **und Reichweite** erben vom Elternteil“; Z. 29 (Zeile **Bearbeiten**) — Zusatz „bei einer Antwort ist `kreis` nicht änderbar → `400`“. `datastructure.md` § 55 (bei „Bearbeiten-Schreibweg“, Z. 1073) — Vererbung beim Anlegen (`Kreis = elternteil.Kreis`) und Ablehnung im Bearbeiten nennen, **keine** Schemaänderung. `uistructure.md` Z. 226 (Bearbeiten-Absatz auf A3) — „Die Reichweite steht nur beim Kopfbeitrag; eine Antwort erbt sie und zeigt sie nur an.“. `README.md` § 1.8 (Z. 237) — Paket **12-28** als gebaut eintragen. `UI-02` bleibt unverändert.

### Abnahme
- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in einer eigenen, frischen Prüfdatenbank; die Zusammenfassung („gesamt / fehlgeschlagen“) in den Bericht.
- Im Bericht: Zeilenangaben für Vererbung, Enum-Wert, Prüfung im Ablauf, Endpunktfall, jeden Prüffall; die Zahl der neuen Prüffälle und die Rechnung von der alten (524) auf die neue Gesamtzahl.
- Nicht im Paket: Änderungen unter `src/Mys.Core/Rwi/`, an `db/mys-schema.sql`, an `scripts/`, an `src/Mys.Web/wwwroot/**` (keine Oberflächendatei, `sw.js` bleibt `v23`), an `docs/entscheidungen.md`, an `AUFTRAG.md`/`BERICHT.md`.
