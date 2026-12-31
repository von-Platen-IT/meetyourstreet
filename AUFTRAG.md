# Auftrag an Zoo Code

Kennung: MYS-12-11
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-11 · Bereichsleiste: „Nachbarschaftshilfe“ und „Gemeinsam aktiv“ werden echte Bereiche (Filter auf A2)

Rolle: **Oberfläche, ein Prüffall, dazu Doku-Buchhaltung.** Grundlage: `uistructure.md` § 2.1/§ 2.2,
**E-MYS-155** (Wahl des Bereichs-Einstiegs; die Entscheidung steht in `docs/entscheidungen.md` —
**diese Datei ist nicht Teil des Pakets und bleibt unberührt**).

**Kein neuer Endpunkt, keine Schemaänderung, keine neue Tabelle, keine Änderung an
`db/mys-schema.sql`, am Dienst, an `schreiben.*`, `beitrag.*` oder an `gespraeche.*`.**

**Warum:** `index.html` Z. 46/47 zeigt „Nachbarschaftshilfe“ und „Gemeinsam aktiv“ als
`disabled`-Einträge — zwei Knöpfe, die nichts tun. `uistructure.md` § 2.1 verlangt für beide
„A2 mit Filter, kein zweiter Bestand“, und die Filtertechnik ist bereits vorhanden.

### 0. Befund (im Bericht bestätigen — nachprüfen, nicht neu erfinden)

1. `index.html` Z. 45–48: erster Eintrag „Für dich“ als aktives `<span>`, dann zwei
   `<span class="nav-link disabled" aria-disabled="true">` für „Nachbarschaftshilfe“ und
   „Gemeinsam aktiv“, danach „Veranstaltungen“ und „Gespräche“ als echte Links.
2. `app.js` Z. 356/357 `arten`/`gewaehlteArten`, Z. 555–557 wiederholter Query-Parameter `art`,
   Z. 593 `artenSammeln(beitraege)`, Z. 630 `filterAnwenden()`, Z. 686 `filterZuruecksetzen()`,
   Z. 380 `init()` (liest Ort und Thema aus der Ablage, lädt Meta, Konto, Nachrichten, Beiträge).
3. Art-Werte der Schreibseite (`schreiben.html` Z. 159–167), weiche Liste (E11):
   `nicht_bestimmt`, `Nachricht`, `Frage`, `Gesuch`, `Biete`, `Verschenke`, `Termin`, `Warnung`,
   `Verloren/Gefunden`. Der Dienst prüft keine feste Liste.
4. Der Beitragsweg `GET /api/mys/v1/beitraege` nimmt `art` mehrfach an; `ortsbezogen` bleibt
   `ort_id`, die Ortsspeicherung der Seite liegt im vorhandenen Helfer (`Mys.leseOrt`, Z. 17/34).

### 1. Die Regel, die gilt (E-MYS-155)

Drei Bereiche auf **derselben** Seite A2, kein zweiter Bestand:

| Bereich | Auswahl über | Arten-Vorauswahl |
|---|---|---|
| „Für dich“ | kein Parameter (oder `?bereich=`) | keine (alle Arten) |
| „Nachbarschaftshilfe“ | `?bereich=hilfe` | `Gesuch`, `Biete`, `Verschenke` |
| „Gemeinsam aktiv“ | `?bereich=aktiv` | `Frage`, `Termin` |

`nicht_bestimmt` bleibt in beiden Bereichen unsichtbar, weil es nichts über Hilfe oder Gemeinsamkeit
aussagt; es bleibt vollständig in „Für dich“ sichtbar. Ein unbekannter Wert (`?bereich=irgendwas`)
wird wie „Für dich“ behandelt (kein Fehler, keine leere Seite).

### 2. `src/Mys.Web/wwwroot/index.html`

- **Z. 45–48 (Bereichsleiste)** ersetzen durch drei echte Einträge:
  - `Für dich` → `<a class="nav-link" href="./index.html">` mit `:class="bereich === '' ? 'active' : ''"`
    und `aria-current="page"` nur im Grundbereich;
  - `Nachbarschaftshilfe` → `<a class="nav-link" href="./index.html?bereich=hilfe">` mit
    `:class="bereich === 'hilfe' ? 'active' : ''"`;
  - `Gemeinsam aktiv` → `<a class="nav-link" href="./index.html?bereich=aktiv">` mit
    `:class="bereich === 'aktiv' ? 'active' : ''"`.
  Die beiden `disabled`-Einträge entfallen vollständig.
- **Überschrift** (`<h1 class="h4 mb-0">Für dich</h1>`, Z. 24) auf
  `<h1 class="h4 mb-0" x-text="bereichTitel">Für dich</h1>` umstellen.
- **Regionale Neuigkeiten** (`<h2 class="h5">Regionale Neuigkeiten</h2>`, Z. 137): die zweite
  Überschrift bleibt, der leere Zustand der Beitragsliste (`„Noch nichts Neues …“`) bekommt je
  Bereich einen passenden Satz (Hilfe: „Noch keine Gesuche oder Angebote in deiner Nachbarschaft.“,
  Aktiv: „Noch nichts Gemeinsames in deiner Nachbarschaft.“, Grundbereich unverändert).
- Sonst nichts: Kopf, Nachrichtenblock, Zeitachse, Stichwortsuche, Ortssuche bleiben unverändert.

### 3. `src/Mys.Web/wwwroot/app.js`

- Neue Zustände neben `arten`/`gewaehlteArten`: `bereich: ''` und `bereichTitel: 'Für dich'`.
- Neue Helfer im `nachbarschaft`-Objekt:
  - `bereichLesen()` — liest `bereich` aus `location.search` (nur `hilfe`/`aktiv` gültig, sonst `''`);
  - `bereichArten()` — liefert die Arten-Vorauswahl aus der Tabelle in Abschnitt 1;
  - `bereichSetzen()` — setzt `bereich`, `bereichTitel`, `document.title` („Für dich“ /
    „Nachbarschaftshilfe“ / „Gemeinsam aktiv“) und `gewaehlteArten = bereichArten()`.
- In `init()` **vor** `beitraegeLaden(true)` (und vor dem Zweig `ort_waehlen`): `bereichSetzen()`.
- `filterZuruecksetzen()` (Z. 686): `this.gewaehlteArten = this.bereichArten();` statt `[]` — der
  Bereich wird nicht still verlassen; Zeitachse und Stichwort bleiben wie bisher zurückgesetzt.
- Keine absolute Adresse, kein `innerHTML`, kein `localStorage` über die vorhandenen Helfer hinaus.
- Die Arten-Vorauswahl darf die vom Dienst gelieferten Arten nicht überschreiben; `artenSammeln()`
  bleibt unverändert.

### 4. Doku-Buchhaltung (klein, im selben Lauf)

- `uistructure.md` (Fassung **0.32 → 0.33**): § 2.1, Spalte „Einstieg“ — bei „Nachbarschaftshilfe“
  und „Gemeinsam aktiv“ `A2 mit Filter, kein zweiter Bestand` → `A2 mit Filter (gebaut mit `MYS-12-11`),
  kein zweiter Bestand`; direkt nach dem Absatz „Der gewählte Ort bleibt beim Wechsel …“ einen Satz
  anfügen: „Die Bereichsleiste ist der einzige Einstieg: ‚Nachbarschaftshilfe‘ setzt die Arten
  Gesuch, Biete und Verschenke vor, ‚Gemeinsam aktiv‘ Frage und Termin; ‚nicht bestimmt‘ bleibt in
  ‚Für dich‘ (`[ENT]` E-MYS-155).“
- `uistructure.md` UI-02 (§ 5.2): neue Prüfsummen für `index.html`, `app.js` und `sw.js` eintragen.
- `src/Mys.Web/wwwroot/sw.js`: **nur** `var FASSUNG = 'v11';` → `'v12';` (Z. 9). Ablageliste unverändert.
- `README.md` (Fassung **0.16 → 0.17**): § 1.8 Z. 208 `[VOR]` → „(gebaut mit `MYS-12-02`/`12-08`)“,
  Z. 211 `[VOR]` → „(gebaut mit `MYS-12-03`/`12-07`)“, Z. 212–214 (Grundsatz 3) `[VOR]` → „(Start
  gebaut mit `MYS-12-04`; Benachrichtigungen `[VOR]`, E-MYS-155)“; in der Paketliste § 1.8 **12-10**
  als „(gebaut)“ aufnehmen. Sonst nichts in `README.md`.
- `docs/01-mys-schnittstelle.md`: **keine Änderung** (kein neuer Endpunkt). Im Bericht ausdrücklich
  als „unberührt“ nennen.

### 5. Erlaubter Änderungsumfang (nicht mehr)

`src/Mys.Web/wwwroot/index.html`, `src/Mys.Web/wwwroot/app.js`, `src/Mys.Web/wwwroot/sw.js`
(nur die Fassungsnummer), `tests/Mys.Tests/OberflaecheTests.cs`, `uistructure.md`, `README.md`,
`BERICHT.md`. Nichts sonst — kein Dienst, kein Schema, keine Prüfdatei außer der genannten,
`docs/entscheidungen.md` bleibt unberührt.

### 6. Abnahme und Bericht

- **Prüffälle** in `tests/Mys.Tests/OberflaecheTests.cs` ergänzen (Muster der bestehenden Fälle:
  Datei lesen, Zeichenketten prüfen), mindestens:
  1. `index.html` enthält `href="./index.html?bereich=hilfe"` und `?bereich=aktiv` und **keinen**
     `nav-link disabled`-Eintrag für diese beiden Namen;
  2. `app.js` liest `bereich` aus `location.search` und ordnet `hilfe` → `Gesuch`/`Biete`/`Verschenke`,
     `aktiv` → `Frage`/`Termin` zu;
  3. `filterZuruecksetzen()` setzt die Arten auf die Bereichs-Vorauswahl (nicht auf `[]`).
  Keine neue Tabelle → **keine** zusätzlichen Aufräum-Blöcke in den Prüfdateien.
- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler) und `dotnet test --solution Mys.slnx` selbst
  ausführen; Zahl der Prüfungen und der neuen Fälle nennen.
- Mit `grep -n` belegen: die drei Bereichseinträge in `index.html`, die neuen Helfer in `app.js`,
  die Fassungszeilen (`README.md` Z. 3, `uistructure.md` Z. 3), `sw.js` Z. 9, die Prüfsummen.
- Gegenprobe 1: `grep -n "disabled" src/Mys.Web/wwwroot/index.html` → kein Treffer für
  „Nachbarschaftshilfe“/„Gemeinsam aktiv“ (weitere Treffer einzeln benennen, falls vorhanden).
- Gegenprobe 2: `grep -n "E-MYS-155" uistructure.md README.md` → Treffer in beiden Dateien.
- Zeilenbereiche je Datei, keine neuen `[ENT]`-Nummern erfinden (nur E-MYS-155 zitieren).
- Offene Punkte nur, wenn wirklich eine äußere Grenze erreicht ist.
