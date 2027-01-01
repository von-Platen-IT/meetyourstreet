# Auftrag an Zoo Code

Kennung: MYS-12-13
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-13 · „Danke" wird ein echter Knopf (lokale Rückmeldung ohne Zähler)

Rolle: **Oberfläche, zwei Prüffälle, Doku-Buchhaltung.** Grundlage: `uistructure.md` § 10
**UI-05** und **UI-03**, A3 (§ 11), E-MYS-157 (die Entscheidung steht in `docs/entscheidungen.md` —
**diese Datei ist nicht Teil des Pakets und bleibt unberührt**).

**Kein neuer Endpunkt, keine Schemaänderung, keine neue Tabelle, keine Änderung an
`db/mys-schema.sql`, am Dienst, an `app.js`, an `index.html` oder an `schreiben.*`.**

**Warum:** `beitrag.html` zeigt in den Aktionen einen Knopf „Danke (folgt)" mit
`disabled aria-disabled="true"` — eine sichtbare Attrappe. `uistructure.md` § 10 UI-05 verlangt eine
„lokale persönliche Rückmeldung ohne öffentlichen Zähler". Der Knopf bekommt seine Wirkung, ohne
dass irgendetwas gespeichert oder übertragen wird.

### 0. Befund (im Bericht bestätigen — nachprüfen, nicht neu erfinden)

1. `src/Mys.Web/wwwroot/beitrag.html` Z. 197:
   `<button type="button" class="btn btn-outline-secondary" disabled aria-disabled="true">Danke <span class="small">(folgt)</span></button>`.
2. `beitrag.html` Z. 178–180 trägt „Ich helfe" bei `art === 'Gesuch'`, Z. 186–189 „Ich mache mit"
   / „Zusage zurücknehmen" für `zeigeMitmachen()` — **UI-03 ist damit inhaltlich gebaut**, steht in
   § 10 aber noch auf `[VOR]`.
3. `beitrag.js`: Zustandsblock beginnt Z. 23 (`meta`, `konto`, …), `zugesagt: false` Z. 55,
   `beitrittLaeuft` Z. 60. Es gibt **keinen** Zustand für „Danke".
4. `sw.js` Z. 9 steht auf `v13`; `beitrag.html` und `beitrag.js` stehen in der Positivliste, also
   **muss** die Fassung erhöht werden (E-MYS-127).

### 1. Die Regel, die gilt (E-MYS-157)

| Punkt | Regel |
|---|---|
| Wirkung | Klick schaltet die eigene Rückmeldung ein, zweiter Klick nimmt sie zurück |
| Ablage | **nur im Arbeitsspeicher** der Ansicht — kein `fetch`, kein `localStorage`, kein Serverfeld, kein Zähler |
| Sichtbarkeit | nur für **fremde** Beiträge; beim eigenen Beitrag wird der Knopf nicht angezeigt |
| Dauer | geht beim Neuladen verloren — das ist gewollt („ohne Speicherung") |
| Beschriftung | „Danke" → „Danke gesagt" (einfache deutsche Wörter, P6) |

Kein „Danke"-Zähler, keine Anzeige bei anderen, keine Liste der Dankenden, keine Änderung am
Beitrag selbst.

### 2. `src/Mys.Web/wwwroot/beitrag.html`

- **Nur den einen Knopf in Z. 197 ersetzen** (Zeilen davor und danach unverändert):
  ```html
  <button type="button"
          class="btn"
          :class="dankeGesagt ? 'btn-primary' : 'btn-outline-secondary'"
          x-show="beitrag && beitrag.eigener_beitrag !== true"
          :aria-pressed="dankeGesagt ? 'true' : 'false'"
          @click="dankeUmschalten()"
          x-text="dankeGesagt ? 'Danke gesagt' : 'Danke'"></button>
  ```
- Kein `disabled`, kein `aria-disabled`, kein `(folgt)` mehr. Kein `innerHTML`, keine absolute
  Adresse. Sonst nichts in dieser Datei.

### 3. `src/Mys.Web/wwwroot/beitrag.js`

- Im Zustandsblock (bei `zugesagt: false`, Z. 55) ergänzen: `dankeGesagt: false,`.
- Neue Methode `dankeUmschalten()` direkt **unter** `zusageUmschalten()`:
  ```js
  dankeUmschalten() {
    this.dankeGesagt = !this.dankeGesagt;
  },
  ```
  Kein `fetch`, kein `localStorage`, kein `Mys.`-Aufruf, keine Fehlerbehandlung nötig (es kann
  nichts schiefgehen).
- Wird der Beitrag gewechselt oder neu geladen (`beitragLaden`/`init`), bleibt `dankeGesagt` wie es
  ist — die Ansicht lädt genau einen Beitrag; ein Zurücksetzen ist **nicht** nötig und nicht Teil
  des Auftrags.
- Keine Fachlogik, keine Rechteprüfung im Browser (U2).

### 4. `src/Mys.Web/wwwroot/sw.js`

- **Nur** `var FASSUNG = 'v13';` → `'v14';` (Z. 9). Ablageliste unverändert.

### 5. Doku-Buchhaltung (klein, im selben Lauf)

- `uistructure.md` (Fassung **0.34 → 0.35**):
  - § 10 **UI-05**: `[VOR]` → `[ENT]`, Stand: „gebaut mit `MYS-12-13`: lokaler Schalter je Beitrag
    („Danke" / „Danke gesagt"), nur im Arbeitsspeicher, kein Zähler, keine Anzeige bei anderen,
    beim eigenen Beitrag nicht sichtbar (`[ENT]` E-MYS-157)".
  - § 10 **UI-03**: `[VOR]` → `[ENT]`, Stand: „gebaut — `beitrag.html` trägt „Ich helfe" bei
    `Gesuch`, „Ich mache mit"/„Zusage zurücknehmen" bei Initiative und Termin; gebucht mit
    `MYS-12-13`".
  - **UI-02**: die Prüfsummen für `beitrag.html`, `beitrag.js` und `sw.js` Fassung `v14` auf die neuen
    Stände ziehen (die alten Zeilen für `v10` bleiben als Geschichte stehen, das Muster der
    Einträge zu `MYS-12-07`/`12-11`/`12-12` übernehmen).
- `README.md` (Fassung **0.18 → 0.19**): in der Paketliste § 1.8 `12-13` **„Danke" ohne Zähler
  (gebaut)** anhängen. Sonst nichts in `README.md`.
- `docs/01-mys-schnittstelle.md` und `datastructure.md`: **unberührt** (kein Endpunkt, kein Feld).
  Im Bericht ausdrücklich als „unberührt" nennen.

### 6. Erlaubter Änderungsumfang (nicht mehr)

`src/Mys.Web/wwwroot/beitrag.html` (nur der Danke-Knopf), `src/Mys.Web/wwwroot/beitrag.js`,
`src/Mys.Web/wwwroot/sw.js` (nur die Fassungsnummer), `tests/Mys.Tests/OberflaecheTests.cs`,
`tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs` und
`tests/Mys.Tests/VerlaufOberflaecheTests.cs` (dort stehen die Fassungsprüfungen `v13` — auf `v14`
stellen, sonst roter Lauf), `uistructure.md`, `README.md`, `BERICHT.md`.

Nichts sonst — kein Dienst, kein Schema, keine Migration, `app.js`, `index.html`, `schreiben.*` und
`docs/entscheidungen.md` bleiben unberührt.

### 7. Abnahme und Bericht

- **Prüffälle** in `tests/Mys.Tests/OberflaecheTests.cs` ergänzen (Muster der bestehenden Fälle:
  Datei über `app.Client` lesen, Zeichenketten prüfen), mindestens:
  1. `DankeKnopfIstBedienbarUndOhneZaehler`: `beitrag.html` enthält `@click="dankeUmschalten()"`,
     `x-text="dankeGesagt ? 'Danke gesagt' : 'Danke'"` und `:aria-pressed`, und enthält **nicht**
     mehr `>Danke <span class="small">(folgt)</span>`;
  2. `DankeOhneAblage`: `beitrag.js` enthält `dankeGesagt: false`, `dankeUmschalten() {`, und der
     Rumpf der Methode enthält weder `fetch(` noch `localStorage` noch `Mys.`.
  Die Fassungsprüfungen in allen drei Dateien auf `'v14'` umstellen (Methodennamen dürfen bleiben
  oder mitwandern — im Bericht nennen).
- **Keine neue Tabelle** → **keine** zusätzlichen Aufräum-Blöcke in den Prüfdateien.
- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler) und `dotnet test --solution Mys.slnx` selbst
  ausführen; Zahl der Prüfungen und der neuen Fälle nennen (Ausgangslage: **452**).
- Mit `grep -n` belegen: der neue Knopf in `beitrag.html`, `dankeGesagt: false` und
  `dankeUmschalten` in `beitrag.js`, `sw.js` Z. 9, die Fassungszeilen (`README.md` Z. 3,
  `uistructure.md` Z. 3), die neuen Prüfsummen in UI-02, die beiden § 10-Zeilen UI-03/UI-05.
- Gegenprobe 1: `grep -n "(folgt)" src/Mys.Web/wwwroot/beitrag.html` → kein Treffer.
- Gegenprobe 2: `grep -rn "v13" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer.
- Gegenprobe 3: `grep -n "dankeGesagt" src/Mys.Web/wwwroot/beitrag.js` → genau zwei Stellen (Zustand
  und Methode).
- Keine neuen `[ENT]`-Nummern erfinden (nur E-MYS-127 und E-MYS-157 zitieren).
- Offene Punkte nur, wenn wirklich eine äußere Grenze erreicht ist.
