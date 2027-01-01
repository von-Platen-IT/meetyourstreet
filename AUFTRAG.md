# Auftrag an Zoo Code

Kennung: MYS-12-32
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-32 · Fähigkeiten und Leihangebote, Teil 2: Liste und Eingabe in der Oberfläche

Rolle: **Oberfläche und Prüfungen.** Keine Änderung an `src/Mys.Data/**`, `src/Mys.Web/*Endpunkte.cs`, `src/Mys.Web/DependencyInjection.cs`, `db/mys-schema.sql`, `src/Mys.Core/**`, `scripts/`; kein neuer Endpunkt, keine neue Tabelle, kein RWI-Aufruf.
Grundlage: M40 (README § 7.3), Teil 1 gebaut mit `MYS-12-31`, `docs/entscheidungen.md` **E-MYS-176**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `src/Mys.Web/wwwroot/index.html` Z. 266–300: leerer Zustand und Liste der Beiträge; Z. 278 `x-show="zustand === 'gefuellt'"`. Der neue Abschnitt kommt **über** die Beitragsliste in derselben `aria-live`-Sektion.
2. `src/Mys.Web/wwwroot/app.js` Z. 395–403 `bereichArten()`, Z. 420–435 `init()` (nach `kontoLaden()`), Z. 843–866 `ladeUngelesen()` als Muster für einen stillen Ladevorgang mit Fehlerzustand, Z. 886–905 `ortWaehlen()`.
3. `src/Mys.Web/wwwroot/schreiben.html` Z. 101–175 Composer-Chips, Z. 176–260 die `x-show="editorOffen === '…'"`-Blöcke, Z. 75–85 die Erfolgsmeldung nach dem Senden.
4. `src/Mys.Web/wwwroot/schreiben.js` Z. 147 `formularZuruecksetzen()`, Z. 440–560 `aushangSenden()` mit dem Abzweig `istTermin` (nach `201/200` wird `beitragId` aus der Antwort gelesen).
5. Schnittstelle: `GET /api/mys/v1/leihangebote?art=&ort=&suche=` und `POST /api/mys/v1/beitraege/{beitragId}/leihangebot` (`docs/01-mys-schnittstelle.md` Z. 94–96) — Sitzungspflicht, `no-store`, `art` `faehigkeit`/`leihe`.

### Umsetzung
1. **`schreiben.html`** — in der Chip-Gruppe ein eigener Knopf „Leihangebot: <span x-text="leihangebotLabel()">" mit `@click="editorOeffnen('leihangebot')"` und `:disabled="!darfSchreiben() || !voreinstellungenAktiv || laeuft"` (Muster der Nachbarknöpfe). Darunter ein Block `x-show="editorOffen === 'leihangebot'"` mit:
   - `select` (id `leihangebot-art`, `x-model="leihangebotArt"`): Optionen `faehigkeit` = „Fähigkeit (ich kann etwas)" und `leihe` = „Leihe (ich verleihe etwas)";
   - `input` (id `leihangebot-gegenstand`, `maxlength="80"`, `x-model="leihangebotGegenstand"`, `aria-label="Gegenstand"`) mit Hinweis „3 bis 80 Zeichen. Wird am Beitrag gespeichert.";
   - Knopf „Kein Leihangebot", der beide Felder leert (`leihangebotZuruecksetzen()`).
   Ohne gesetzten Gegenstand ist der Composer unverändert bedienbar (der Block ist freiwillig).
2. **`schreiben.js`** —
   - Zustand `leihangebotArt: 'faehigkeit'`, `leihangebotGegenstand: ''`, `leihangebotHinweis: ''`; `leihangebotLabel()` liefert „kein" / „Fähigkeit" / „Leihe" (leer bei leerem Gegenstand).
   - Vor dem Beitragsaufruf: ist ein Gegenstand eingetragen, aber nach `trim` kürzer als 3 oder länger als 80 Zeichen → `fehlerText = 'Der Gegenstand muss 3 bis 80 Zeichen haben.'`, `fehlerCode = '400'`, **kein** Senden (Muster der Terminprüfung Z. 461–478).
   - Nach `201/200` des Beitrags und **nur** wenn `daten.beitrag_id` vorhanden ist und ein gültiger Gegenstand eingetragen war: `POST Mys.API_BASIS + '/beitraege/' + encodeURIComponent(daten.beitrag_id) + '/leihangebot'` mit `{ art: this.leihangebotArt, gegenstand: gegenstand }` und derselben Kopfzeile wie die übrigen Aufrufe.
     - `201`/`200` → `bestaetigung.text` um „ Leihangebot gespeichert." ergänzen, Felder zurücksetzen.
     - jeder andere Ausgang (auch Netzfehler) → **der Beitrag bleibt Erfolg** (`erfolg = true`, `bestaetigung` bleibt stehen), zusätzlich `leihangebotHinweis = 'Der Beitrag ist veröffentlicht. Das Leihangebot konnte nicht gespeichert werden.'`; **kein** erneuter Versuch, kein Rücksetzen des Beitrags, kein `ausfall`.
   - `formularZuruecksetzen()` leert die neuen Felder mit.
3. **`index.html`** — im Bereich `hilfe` **über** der Beitragsliste ein eigener Abschnitt:
   - `<section x-show="bereich === 'hilfe' && konto" aria-label="Fähigkeiten und Leihangebote">` mit Überschrift „Fähigkeiten und Leihangebote", kurzem Satz „Nachbarn, die etwas können oder verleihen. Kontakt über den Beitrag." (kein Ranking, keine Zahl).
   - Bedienung: Suchfeld (`x-model="leihSuche"`, `@keydown.enter="leihangeboteLaden()"`, `aria-label="Angebote durchsuchen"`), Knopf „Suchen", Knopf „Alle" / „Fähigkeiten" / „Leihen" (`leihArt` = `''`/`faehigkeit`/`leihe`, aktiver Knopf über `:class`), Knopf „Zurücksetzen".
   - Liste `leihangebote` mit `:key="a.leihangebotId"`: Abzeichen („Fähigkeit"/„Leihe" aus `a.art`), `a.gegenstand` fett, `a.anzeigename`, `zeitText(a.angebotenAm)`, Link „Beitrag öffnen" auf `./beitrag.html?id=` mit `encodeURIComponent(a.beitragId)`.
   - Zustände: `leihZustand === 'laedt'` („Angebote werden geladen …"), `'leer'` („Noch keine Angebote in deiner Nachbarschaft." bzw. bei Suche „Kein Angebot zu diesem Stichwort."), `'fehler'` („Die Angebote konnten nicht geladen werden." mit Knopf „Erneut versuchen" → `leihangeboteLaden()`).
   - Gäste (`!konto`) sehen den Abschnitt **nicht** und lösen **keinen** Aufruf aus.
4. **`app.js`** — Zustand (`leihangebote: []`, `leihSuche: ''`, `leihArt: ''`, `leihZustand: 'aus'`, `leihFehler: ''`), Methode `leihangeboteLaden()`:
   - ohne `konto` oder ohne `ort` sofort `leihZustand = 'aus'` und leer (kein Aufruf);
   - Abfrage über `Mys.API_BASIS + '/leihangebote'` mit `new URLSearchParams()`: `ort` = `this.ort.ort_id`, `art` und `suche` nur wenn gesetzt (getrimmt, höchstens 80 Zeichen — länger wird abgeschnitten, nicht gesendet und gemeldet);
   - `200` → Liste in der Reihenfolge der Antwort übernehmen (kein `sort`), `leihZustand = liste.length ? 'gefuellt' : 'leer'`;
   - `401` → wie `ladeUngelesen()` still leer, kein Fehlertext; andere Fehler → `leihZustand = 'fehler'` mit dem vorhandenen `Mys.fehlerAus`-Muster;
   - Aufruf in `init()` nach `kontoLaden()` und in `ortWaehlen()`; **kein** Intervall, keine Zahl, keine Zählung, kein Ranking (P5).
5. **`sw.js`** — `FASSUNG` auf **`v25`** erhöhen.
6. **`tests/Mys.Tests/OberflaecheTests.cs`** — (a) die neue Fassung `v25` an allen Fassungsstellen (Muster Z. 1220–1230, 1565–1630); (b) eine neue Methode `LeihangeboteInDerNachbarschaftshilfe`: `index.html` enthält „Fähigkeiten und Leihangebote" und bindet den Abschnitt an `bereich === 'hilfe'`, `app.js` enthält den Aufruf `/leihangebote`, `schreiben.html` den Knopf „Leihangebot", `schreiben.js` den Aufruf `/leihangebot` **nach** dem Beitragsaufruf und den Hinweistext „Das Leihangebot konnte nicht gespeichert werden."; (c) die bestehenden Prüfungen der übrigen Oberflächendateien auf ihre Prüfsummen nachziehen (nur die geänderten Dateien).
7. **Doku** —
   - `uistructure.md` Z. 1022 (A12 Datenbindungen) fortschreiben: „Fähigkeiten und Leihangebote (M40): gebaut mit `MYS-12-31` (Dienst) und `MYS-12-32` (Abschnitt im Bereich Nachbarschaftshilfe, Quelle `GET /api/mys/v1/leihangebote`, Suche und Art über die Abfrage, Zeile mit Abzeichen, Gegenstand, Anzeigename, Zeit, „Beitrag öffnen"; Kontakt über den Beitrag/M23; kein Ranking, keine Verfügbarkeit)."
   - `uistructure.md` A4 (Zielbild Chat-Eingabe) **eine** Zeile: freiwilliger Knopf „Leihangebot" im Composer, Art und Gegenstand, gespeichert nach dem Beitrag, Fehler lässt den Beitrag stehen.
   - `uistructure.md` UI-02: Prüfsummen der geänderten Dateien (`index.html`, `app.js`, `schreiben.html`, `schreiben.js`) und `sw.js` Fassung `v25` mit SHA-256 anhängen.
   - `README.md` § 1.8 (Paketliste, Zeile 237): `**12-32** Fähigkeiten und Leihangebote, Teil 2: Liste und Eingabe (gebaut)` anhängen; die früheren Einträge nicht anfassen.
   - `docs/01-mys-schnittstelle.md` bleibt **unverändert** (keine neue Schnittstelle).

### Abnahme
- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in einer eigenen, frischen Prüfdatenbank; Zusammenfassung („gesamt / fehlgeschlagen") in den Bericht, mit Rechnung von **545** auf die neue Gesamtzahl.
- Im Bericht: Zeilenangaben für Abschnitt in `index.html`, Methode `leihangeboteLaden()` in `app.js`, Knopf und Block in `schreiben.html`, den zweiten Aufruf in `schreiben.js`, die Prüfsummen und Fassung `v25`, die vier Doku-Stellen.
- Gegenproben nennen: Gast sieht den Abschnitt nicht und es wird kein `/leihangebote` gerufen; eingetragener Gegenstand mit 2 Zeichen verhindert das Senden; scheitert der Leihangebot-Aufruf, bleibt der Beitrag Erfolg mit Hinweis (kein zweiter Versuch); Suche und Art gehen als Abfrage an den Dienst (kein Filtern der geladenen Liste im Browser); leere Antwort zeigt den leeren Zustand, `401` bleibt still.
- Nicht im Paket: `beitrag.html`/`beitrag.js` (Anzeige am Beitrag = eigenes Paket), `src/Mys.Data/**`, `src/Mys.Web/*Endpunkte.cs`, `DependencyInjection.cs`, `db/mys-schema.sql`, `src/Mys.Core/Rwi/**`, `scripts/`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`, `AUFTRAG.md`/`BERICHT.md`.
