# Auftrag an Zoo Code

Kennung: MYS-12-12
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-12 · „Schreiben" kennt den Bereich (Art-Vorauswahl und Rückweg auf A4)

Rolle: **Oberfläche, ein Prüffall, dazu Doku-Buchhaltung.** Grundlage: `uistructure.md` § 19.4
Zeile 3, § 2.1, **E-MYS-155/E-MYS-156** (die Entscheidungen stehen in `docs/entscheidungen.md` —
**diese Datei ist nicht Teil des Pakets und bleibt unberührt**).

**Kein neuer Endpunkt, keine Schemaänderung, keine neue Tabelle, keine Änderung an
`db/mys-schema.sql`, am Dienst, an `app.js` oder an den Beitrags-Endpunkten.**

**Warum:** `index.html` Z. 29 verlinkt fest `./schreiben.html`. Wer aus „Nachbarschaftshilfe" oder
„Gemeinsam aktiv" schreibt, bekommt A4 in der Grundart `nicht_bestimmt` (bzw. der Konto-
Voreinstellung) und kehrt über den festen Zurück-Weg (Z. 23, `href="./"`) nach „Für dich" zurück —
der Bereich geht auf halbem Weg verloren, obwohl `uistructure.md` § 19.4 Zeile 3 „öffnet A4 mit
passender Vorauswahl" verlangt.

### 0. Befund (im Bericht bestätigen — nachprüfen, nicht neu erfinden)

1. `index.html` Z. 29: `<a class="btn btn-primary ms-auto" href="./schreiben.html">Schreiben</a>` —
   feste Adresse ohne Bereich.
2. `app.js` Z. 358/359 `bereich`/`bereichTitel`, Z. 382 `bereichLesen()`, Z. 392 `bereichArten()`,
   Z. 402 `bereichSetzen()` — die Bereichsregel ist vorhanden (aus `MYS-12-11`).
3. `schreiben.html` Z. 23: `<a class="btn btn-outline-secondary" href="./">Zurück zur Nachbarschaft</a>`.
4. `schreiben.js`: Zustand `art: 'nicht_bestimmt'` (Z. 13), `voreinstellungenAnwenden()` (Z. 106)
   setzt `this.art = this.voreinstellungen.art || 'nicht_bestimmt'`, `formularZuruecksetzen()`
   (Z. 118) ebenso bzw. `nicht_bestimmt`, `init()` (Z. 37) liest Thema, Ort, Meta, Konto,
   Nachbarn, dann `voreinstellungenLaden()`.
5. `sw.js` Z. 9 steht auf `v12`; `schreiben.js` steht in der Positivliste, also **muss** die Fassung
   erhöht werden (E-MYS-127).

### 1. Die Regel, die gilt (E-MYS-156)

| Bereich | Adresse | Art-Vorauswahl in A4 |
|---|---|---|
| „Für dich" | `./schreiben.html` (kein Parameter) | wie bisher: Konto-Voreinstellung, sonst `nicht_bestimmt` |
| „Nachbarschaftshilfe" | `./schreiben.html?bereich=hilfe` | `Gesuch` (änderbar) |
| „Gemeinsam aktiv" | `./schreiben.html?bereich=aktiv` | `Frage` (änderbar) |

- Unbekannter Wert (`?bereich=irgendwas`) wird wie „Für dich" behandelt — kein Fehler, keine Sperre.
- **Vorrang:** Bereichsangabe **vor** Konto-Voreinstellung. Die Voreinstellung füllt weiter, was der
  Bereich offen lässt (Ort, Zeit, Empfängerkreis); nur die Art wird vom Bereich überschrieben.
- Der Nutzer darf die Art in A4 weiterhin umstellen (`artGeaendert()` bleibt unverändert); die
  Bereichs-Vorauswahl ist ein Vorschlag, keine Sperre.

### 2. `src/Mys.Web/wwwroot/index.html`

- **Nur Z. 29**: Ziel des Schreiben-Knopfes an den Bereich binden, z. B.
  `:href="bereich === 'hilfe' ? './schreiben.html?bereich=hilfe' : (bereich === 'aktiv' ? './schreiben.html?bereich=aktiv' : './schreiben.html')"`.
  Beschriftung „Schreiben", Klassen, Position (`ms-auto`) unverändert. Sonst nichts in dieser Datei.

### 3. `src/Mys.Web/wwwroot/schreiben.html`

- **Nur Z. 23**: Zurück-Knopf auf `:href="zurueckAdresse"` umstellen (Bindung, kein `innerHTML`).
  Beschriftung „Zurück zur Nachbarschaft" unverändert. Sonst nichts.

### 4. `src/Mys.Web/wwwroot/schreiben.js`

- Neuer Zustand: `bereich: ''` und `zurueckAdresse: './'` (neben `art`, Z. 13).
- Neue Helfer:
  - `bereichLesen()` — `new URLSearchParams(window.location.search).get('bereich')`; nur `hilfe`
    und `aktiv` gelten, sonst `''`;
  - `bereichArt()` — `'hilfe'` → `'Gesuch'`, `'aktiv'` → `'Frage'`, sonst `''`;
  - `zurueckSetzen()` — `bereich === 'hilfe'` → `'./index.html?bereich=hilfe'`, `'aktiv'` →
    `'./index.html?bereich=aktiv'`, sonst `'./'`.
- In `init()` **vor** `voreinstellungenLaden()` und vor `ortNachbarnLaden`: `this.bereich = this.bereichLesen(); this.zurueckAdresse = this.zurueckSetzen();`.
- `voreinstellungenAnwenden()` (Z. 106): `this.art = this.bereichArt() || this.voreinstellungen.art || 'nicht_bestimmt';`
- `formularZuruecksetzen()` (Z. 118): im `else`-Zweig `this.art = this.bereichArt() || 'nicht_bestimmt';`
  (der `voreinstellungenAktiv`-Zweig bleibt und gewinnt die Bereichsart über `voreinstellungenAnwenden`).
- Keine absolute Adresse, kein `innerHTML`, kein neuer `localStorage`-Zugriff, keine Fachlogik.

### 5. Doku-Buchhaltung (klein, im selben Lauf)

- `uistructure.md` (Fassung **0.33 → 0.34**): § 19.4 Zeile 3 („„Schreiben" | öffnet A4 mit
  passender Vorauswahl") um „(gebaut mit `MYS-12-12`)" ergänzen; einen Satz zu den drei Adressen und
  zum Vorrang (Bereich vor Voreinstellung, `[ENT]` E-MYS-156) anhängen; A4-Abschnitt: Schreiben aus
  einem Bereich setzt `Gesuch` bzw. `Frage` vor, der Zurück-Weg führt in den Bereich. UI-02 (§ 10):
  neue Prüfsummen für `index.html`, `schreiben.html`, `schreiben.js` und `sw.js` Fassung `v13`.
- `src/Mys.Web/wwwroot/sw.js`: **nur** `var FASSUNG = 'v12';` → `'v13';` (Z. 9). Ablageliste unverändert.
- `README.md` (Fassung **0.17 → 0.18**): in der Paketliste § 1.8 die Nummern richtigstellen —
  `12-10` ist der **Doku-Nachlauf** (gebaut), `12-11` **Bereichsleiste** (gebaut), `12-12`
  **Schreiben kennt den Bereich** (gebaut). Sonst nichts in `README.md`.
- `docs/01-mys-schnittstelle.md`: **keine Änderung** (kein neuer Endpunkt). Im Bericht ausdrücklich
  als „unberührt" nennen.

### 6. Erlaubter Änderungsumfang (nicht mehr)

`src/Mys.Web/wwwroot/index.html` (nur Z. 29), `src/Mys.Web/wwwroot/schreiben.html` (nur Z. 23),
`src/Mys.Web/wwwroot/schreiben.js`, `src/Mys.Web/wwwroot/sw.js` (nur die Fassungsnummer),
`tests/Mys.Tests/OberflaecheTests.cs`, `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`
und `tests/Mys.Tests/VerlaufOberflaecheTests.cs` (dort steht die Fassungsprüfung `v12` — auf `v13`
stellen, sonst roter Lauf), `uistructure.md`, `README.md`, `BERICHT.md`. Nichts sonst — kein Dienst,
kein Schema, `app.js` und `docs/entscheidungen.md` bleiben unberührt.

### 7. Abnahme und Bericht

- **Prüffälle** in `tests/Mys.Tests/OberflaecheTests.cs` ergänzen (Muster der bestehenden Fälle:
  Datei lesen, Zeichenketten prüfen), mindestens:
  1. `index.html` enthält `schreiben.html?bereich=hilfe` und `schreiben.html?bereich=aktiv`;
  2. `schreiben.js` enthält `bereichLesen`, `bereichArt`, `'Gesuch'` und `'Frage'` und setzt die
     Bereichsart **vor** der Voreinstellung (`this.bereichArt() || this.voreinstellungen.art`);
  3. `schreiben.html` enthält `x-bind:href="zurueckAdresse"` (oder `:href="zurueckAdresse"`) und
     nicht mehr `href="./"` am Zurück-Knopf.
  Keine neue Tabelle → **keine** zusätzlichen Aufräum-Blöcke in den Prüfdateien.
- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler) und `dotnet test --solution Mys.slnx` selbst
  ausführen; Zahl der Prüfungen und der neuen Fälle nennen (Ausgangslage: **450**).
- Mit `grep -n` belegen: der Schreiben-Knopf in `index.html`, der Zurück-Knopf in `schreiben.html`,
  die neuen Helfer und die Vorrang-Zeile in `schreiben.js`, `sw.js` Z. 9, die Fassungszeilen
  (`README.md` Z. 3, `uistructure.md` Z. 3), die Prüfsummen in UI-02.
- Gegenprobe 1: `grep -n "href=\"\./\"" src/Mys.Web/wwwroot/schreiben.html` → kein Treffer mehr.
- Gegenprobe 2: `grep -n "v12" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer.
- Zeilenbereiche je Datei, keine neuen `[ENT]`-Nummern erfinden (nur E-MYS-155/E-MYS-156 zitieren).
- Offene Punkte nur, wenn wirklich eine äußere Grenze erreicht ist.
