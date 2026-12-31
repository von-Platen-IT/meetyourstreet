# Auftrag an Zoo Code

Kennung: MYS-12-08
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-08 · A6 „Meine Voreinstellungen" — die Seite zur schon gebauten Vorbelegung

Rolle: **Doku, Oberfläche, Prüfungen.** Grundlage: **E-MYS-144** (Voreinstellungen je Konto),
**E-MYS-146** (Paketnummerierung), **E-MYS-152** (Schnitt dieses Pakets), `uistructure.md` § 7.9,
`README.md` § 1.8, `docs/01-mys-schnittstelle.md` § 11.

**Neu gebaut wird in diesem Paket genau eines:** der Abschnitt **„Meine Voreinstellungen"** in A6
(`konto.html`/`konto.js`) — Anzeige über `GET /api/mys/v1/konto/voreinstellungen`, Änderung über
`PATCH` denselben Pfad (§ 11), mit klarer Rückmeldung. **Kein neuer Endpunkt, keine Spalte, keine
Migration, keine Änderung am Dienst.** Die Vorbelegung selbst (A4/Chips) ist mit `MYS-12-02`/`12-03`
gebaut und bleibt unberührt.

**Nicht in diesem Paket:** Chips auf A3, A12/„Für dich"-Benachrichtigungen, neue Arten oder
Sichtbarkeiten, Änderungen am RWI, `datastructure.md` (die Tabelle `konto_voreinstellung` steht in § 53).

### 0. Doku zuerst

1. **`uistructure.md`** (Fassung **0.30 → 0.31**):
   - **§ 7.9** Kopfzeile: `[VOR]` **entfernen** und den Einleitungssatz auf „Gebaut mit `MYS-12-08`
     (E-MYS-152)" stellen; den Schlusssatz „die eigene Seite ‚Meine Voreinstellungen' in A6 bleibt
     `[VOR]` (folgt mit 12-04/12-05)" **ersetzen** durch „die Seite ‚Meine Voreinstellungen' in A6
     bindet an dieselben Endpunkte (gebaut mit `MYS-12-08`, E-MYS-152)". Die vier Feldzeilen auf die
     echten Feldnamen und Grenzen ziehen: `art` (wie die neun Arten auf A4, Standard `nicht_bestimmt`),
     `ortId`/`ortName` (leer = Heimatort), `empfaengerkreis` (`heimatort` | `nachbarschaft`),
     `zeitVon`/`zeitBis` (`HH:mm`, leer = keine Vorbelegung).
   - **§ 7.2** (Ansichtentabelle A6) den Bereich „Voreinstellungen" in die Aufgabenliste aufnehmen.
   - **§ 7.7** Zuständetabelle, Zeile **Gefüllt**: „… Anzeigename, Ort, **Voreinstellungen**,
     Erscheinungsbild, Sitzungen, Löschbereich".
   - **§ 7.8** Tab-Reihenfolge: „Kopf → Anzeigename → Ort → **Voreinstellungen** → Erscheinungsbild →
     Sitzungen → Löschbereich → Abmelden".
   - **UI-02** Prüfsummen der geänderten Dateien (`konto.html`, `konto.js`, `sw.js`) nachziehen.
     Sonst nichts in `uistructure.md` ändern.
2. **`README.md`** (Fassung **0.13 → 0.14**): § 1.8 Paketliste — hinter `12-07` einen Punkt
   „**12-08** A6-Seite ‚Meine Voreinstellungen' (gebaut)" anhängen; die Sätze zu 12-01…12-07
   unverändert lassen.
3. **`docs/01-mys-schnittstelle.md`** (Fassung **0.25 → 0.26**): in § 11 **einen Satz** ergänzen:
   „Die Seite A6 (‚Meine Voreinstellungen') nutzt genau diese beiden Endpunkte (gebaut mit
   `MYS-12-08`)." Keine Pfade, Codes oder Feldnamen ändern, keinen Endpunkt ergänzen.
4. **`datastructure.md` unverändert lassen** (§ 53 trägt die Tabelle bereits). Auch
   `tests/Mys.Tests/VoreinstellungEndpunkteTests.cs` bleibt unverändert — die Dienstseite ist geprüft.

### 1. Oberfläche

**`src/Mys.Web/wwwroot/konto.html`:** neue `<section class="card mb-3">` **„Meine Voreinstellungen"**
zwischen „Ort und Zugehörigkeit" (Z. 79) und „Erscheinungsbild" (Z. 125):

- Hinweissatz: „Gilt für neue Beiträge; bestehende bleiben wie sie sind."
- **Art:** `<select id="voreinstellung-art" x-model="voreinstellungen.art">` mit **denselben neun
  Optionen** wie `schreiben.html` Z. 159–167 (`nicht_bestimmt`, `Nachricht`, `Frage`, `Gesuch`,
  `Biete`, `Verschenke`, `Termin`, `Warnung`, `Verloren/Gefunden`).
- **Ort:** nur Anzeige (`x-text="voreinstellungen.ortName || 'Mein Heimatort'"`) und ein Knopf
  „Keine Angabe (mein Ort)" (`ortId = null`). **Kein** zweites Suchfeld — die Ortsauswahl bleibt auf A4.
- **Zeitfenster:** zwei `<input type="time">` (`zeitVon`, `zeitBis`), beide leer erlaubt; `zeitBis`
  nur zusammen mit `zeitVon` senden, sonst Meldung in einfacher Sprache.
- **Empfängerkreis:** zwei Radio-Knöpfe „Nur mein Ort" (`heimatort`) und „Mein Ort und Nachbarorte"
  (`nachbarschaft`), Standard `heimatort`.
- **Knopf „Voreinstellungen speichern"** → `PATCH` mit allen fünf Feldern (`art`, `ortId`,
  `empfaengerkreis`, `zeitVon`/`zeitBis` als `HH:mm` oder `null`). Bei `200` Meldung „Deine
  Voreinstellungen sind gespeichert." und Felder aus der Antwort neu setzen; bei `400` Klartext plus
  technischer Code klein darunter (M16); bei `401` Weiterleitung nach `./anmelden.html`.
- Zustände: „lädt" (Knöpfe gesperrt, ruhiger Platzhalter), „Fehler" mit „Erneut versuchen", „Gefüllt".

**`src/Mys.Web/wwwroot/konto.js`:** Zustände `voreinstellungen` (Objekt mit den fünf Feldern),
`voreinstellungenZustand`, `voreinstellungenMeldung`, `voreinstellungenFehlerText`/`-Code`; Methoden
`voreinstellungenLaden()` (in `init()` **nach** `kontoLaden()`) und `voreinstellungenSpeichern()`;
`laedt`-Schutz gegen Doppelklick. Keine Fachlogik im Browser (Werte prüft der Dienst), kein Token im
lokalen Speicher, keine absoluten Adressen.

**`src/Mys.Web/wwwroot/sw.js`:** `FASSUNG` **`'v10'` → `'v11'`** (die Ablage liefert cache-first).

### 2. Prüfungen (neu: `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`)

Muster: `tests/Mys.Tests/VerlaufOberflaecheTests.cs` (Seiteninhalt aus `wwwroot` lesen, keine Sitzung
nötig). Fünf Prüffälle:

1. `konto.html` enthält „Meine Voreinstellungen", alle neun Art-Optionen, `zeitVon`/`zeitBis` sowie
   beide Empfängerkreis-Werte `heimatort` und `nachbarschaft`.
2. `konto.js` spricht `'/konto/voreinstellungen'` mit `GET` **und** `PATCH` an und ruft
   `voreinstellungenLaden()` in `init()` auf.
3. `sw.js` trägt `'v11'`.
4. Der neue Abschnitt enthält keine absolute Adresse (`http`) und keine Konto-Kennung.
5. `WortwahlTests.cs` bleibt unverändert grün (keine neuen „Aushang"/„Pinnwand"-Stellen).

**Bereits vorhanden und unverändert:** `VoreinstellungEndpunkteTests.cs` prüft die Dienstseite. Keine
neue Tabelle ⇒ die Aufräum-Blöcke bleiben **48 = 48** (`grep -l "DROP[[:space:]]*TABLE IF EXISTS"
tests/Mys.Tests/*.cs | wc -l`).

### 3. Erlaubter Änderungsumfang (nicht mehr)

`uistructure.md`, `README.md`, `docs/01-mys-schnittstelle.md`, `src/Mys.Web/wwwroot/konto.html`,
`src/Mys.Web/wwwroot/konto.js`, `src/Mys.Web/wwwroot/sw.js`,
`tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs` (neu), `BERICHT.md`.
`app.css` nur, wenn ohne Stiländerung nichts Lesbares entsteht — dann im Bericht begründen. Alles
andere (`datastructure.md`, `db/mys-schema.sql`, Dienstcode, `app.js`, `schreiben.*`) bleibt unberührt.

### 4. Abnahme und Bericht

- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler) und `dotnet test --solution Mys.slnx` mit eigener
  Prüfdatenbank; Zahlen und Laufzeit nennen.
- Geänderte Dateien mit Zeilenbereichen, die fünf Prüffälle, die Fassungsnummern
  (`uistructure.md` 0.31, `README.md` 0.14, `docs/01` 0.26, `sw.js` `v11`) und die Prüfsummen aus
  UI-02 gegen `sha256sum` nennen.
- Eigene Entscheidungen mit `[ENT]` und Begründung aufführen; offene Punkte und eine blockierende
  Frage nur, wenn wirklich eine äußere Grenze erreicht ist.
