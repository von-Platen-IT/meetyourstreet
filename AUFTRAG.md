# Auftrag an Zoo Code

Kennung: MYS-12-30
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-30 · Ungelesen am eigenen Ort, Teil 2: Anzeige in „Für dich"

Rolle: **eine Hinweiszeile, zwei Methoden, ein Knopf, Fassungserhöhung, Doku, zwei Prüfungen.** Kein Dienst-, kein Schema- und kein Endpunkt-Eingriff (die Endpunkte aus `MYS-12-29` bleiben Wort für Wort unverändert), kein RWI-Aufruf, kein `scripts/`-Eingriff.
Grundlage: M24 (README § 7.3, „Ungelesen am Ort", Stufe 2, Prio S), `uistructure.md` A12 (§ 19) und `docs/entscheidungen.md` **E-MYS-173** (Teil 1) sowie **E-MYS-174** (dieses Paket).
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. Die Anzeige fehlt bisher: `uistructure.md` Z. 1021 sagt es selbst („die Anzeige folgt in `MYS-12-30`").
2. `index.html` Z. 167–170 beginnt die Sektion „Regionale Neuigkeiten" (`<section class="card mb-3" x-show="ort">` … `<h2 class="h5">Regionale Neuigkeiten</h2>`); dort steht heute nur die Filterzeile.
3. `app.js` Z. 344 beginnt `Alpine.data('nachbarschaft', function () { … })`; der Ort steht als `this.ort = { ort_id, name }` (gesetzt z. B. Z. 843 und Z. 856), Nachbarn werden in `ladeNachbarn` (Z. 820 ff.) über `Mys.API_BASIS + '/orte/' + … + '/nachbarn'` geholt — dasselbe Muster ist für die zwei neuen Wege zu verwenden (`credentials` wie dort).
4. Die beiden Endpunkte aus Teil 1: `GET /api/mys/v1/orte/{ort_id}/ungelesen` → `200 {anzahl, seit}`, `401`, `404`; `POST /api/mys/v1/orte/{ort_id}/gelesen` → `204`, `401`, `404`; beide mit Sitzungspflicht (`src/Mys.Web/OrteEndpunkte.cs` Z. 61–64).

### Umsetzung
1. **`src/Mys.Web/wwwroot/index.html`** — in der Sektion „Regionale Neuigkeiten" **direkt unter** der Überschrift `<h2 class="h5">Regionale Neuigkeiten</h2>` eine Hinweiszeile einfügen, die nur bei `ungelesenAmOrt > 0` erscheint (`<template x-if="ungelesenAmOrt > 0">` mit `<div class="alert alert-info d-flex …">`):
   - Text: „<span x-text="ungelesenAmOrt"></span> neue Beiträge seit deinem letzten Besuch in <span x-text="ort && ort.name"></span>."
   - Knopf: `<button type="button" class="btn btn-sm btn-outline-primary" @click="alsGelesenMarkieren()">Alles als gelesen markieren</button>`.
   - Wortwahl nach dem Leitbild (E-MYS-146): „Beiträge", nicht „Aushänge"; kein „zuletzt online", kein Personenname in der Zeile.
2. **`src/Mys.Web/wwwroot/app.js`** — im von `Alpine.data('nachbarschaft', …)` zurückgegebenen Objekt:
   - Zustand: `ungelesenAmOrt: 0`, `ungelesenSeit: null`.
   - `ladeUngelesen()`: ohne `this.ort` oder ohne `this.konto` sofort `ungelesenAmOrt = 0`; sonst `fetch(Mys.API_BASIS + '/orte/' + encodeURIComponent(this.ort.ort_id) + '/ungelesen', { credentials: 'same-origin' })`; bei `200` `anzahl` und `seit` übernehmen; bei `401`/`404`/Netzfehler still auf `0`/`null` (kein Fehlerbanner, kein `console.error`-Rauschen) — ein Zähler ist Beiwerk, kein Blocker.
   - `alsGelesenMarkieren()`: `POST` auf `…/gelesen` mit `credentials: 'same-origin'`; bei `204` `ungelesenAmOrt = 0` und `ungelesenSeit` auf jetzt; bei allem anderen nichts ändern.
   - Einbindung: `ladeUngelesen()` **nach** dem Setzen des Ortes in `ladeAlles`/`ortWaehlen` (die Stelle, an der heute `ladeNachbarn()` läuft) und erneut, wenn ein `mys:abgleich`-Ereignis eintrifft (Muster der bestehenden Abgleichbehandlung). **Nicht** beim bloßen Rendern und **nicht** in einem Intervall.
   - Keine Fachlogik im Browser (U2): die Zahl kommt ausschließlich aus der Antwort des Dienstes, sie wird nicht aus der geladenen Beitragsliste gerechnet.
3. **`src/Mys.Web/wwwroot/sw.js`** — `var FASSUNG = 'v24';` (Fassungserhöhung ist Pflicht: die Ablage liefert cache-first, sonst erreicht die Änderung niemanden).
4. **`uistructure.md`**:
   - Z. 1021 (A12, Absatz „Ungelesen am Ort"): fortschreiben — Anzeige **gebaut** mit `MYS-12-30`: Hinweiszeile über der Liste, Knopf „Alles als gelesen markieren" setzt `POST …/gelesen`; die Zahl wird nur angezeigt, nie an andere gesendet; kein Zähler für andere, kein „zuletzt online".
   - `UI-02` (die eine lange Zeile mit den Prüfsummen): hinten anfügen `eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-30):` mit den **selbst berechneten** SHA-256 von `index.html`, `app.js` und `sw.js` (Fassung `v24`), Format wie bei `MYS-12-27`.
5. **`README.md`** § 1.8 (Paketliste, Zeile mit `12-29`): `**12-30** Ungelesen am eigenen Ort, Teil 2: Anzeige in „Für dich" (gebaut)` anhängen, den Klammerzusatz bei 12-29 auf „(gebaut)" kürzen.
6. **`tests/Mys.Tests/OberflaecheTests.cs`**:
   - Die vier Stellen mit `Assert.Contains("var FASSUNG = 'v23';", sw)` (Z. 1225, 1574, 1606, 1626) auf **`v24`** ziehen.
   - Eine neue Prüfmethode (`[Fact]`) „UngelesenAmOrtZeigtHinweisUndRuftDienst": holt `GET /` und prüft, dass die Antwort `ungelesenAmOrt` enthält, sowie `GET /app.js` und prüft `/ungelesen` und `/gelesen`; Muster: die bestehenden statischen Prüfungen derselben Datei (`app.Client.GetStringAsync("/sw.js")`).
7. **Redaktion (aus der Prüfung von `MYS-12-29`):** in `docs/entscheidungen.md` **nicht** ändern (nicht Teil des Pakets) — der Beleg „datastructure.md § 56" in E-MYS-173 ist mit diesem Auftrag erledigt, weil der Abschnitt als § 57 steht; im Bericht nur bestätigen.

### Abnahme
- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in einer eigenen, frischen Prüfdatenbank; Zusammenfassung („gesamt / fehlgeschlagen") in den Bericht, mit Rechnung von 536 auf die neue Gesamtzahl.
- Im Bericht: Zeilenangaben für Hinweiszeile, beide Methoden, Einbindungsstelle, die vier `v24`-Stellen, die neue Prüfmethode, die drei Prüfsummen und die vier Doku-Stellen; `sw.js`-Fassung bestätigen (`grep -n "var FASSUNG" src/Mys.Web/wwwroot/sw.js`).
- Gegenprobe im Bericht nennen: Anzeige erscheint nur bei `ungelesenAmOrt > 0`; ein `401`/`404` erzeugt keine Fehlermeldung; ohne Sitzung bleibt `ungelesenAmOrt` 0.
- Nicht im Paket: `src/Mys.Web/OrteEndpunkte.cs`, `src/Mys.Data/**`, `db/**`, `src/Mys.Core/Rwi/**`, `scripts/`, `docs/01-mys-schnittstelle.md`, `datastructure.md`, `docs/entscheidungen.md`, `AUFTRAG.md`/`BERICHT.md`.
