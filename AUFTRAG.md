# Auftrag an Zoo Code

Kennung: MYS-10-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-10c · Schreibseite A4 neu (Text im Mittelpunkt, Knopf „Speichern"), Anzeige und Bearbeiten der neuen Angaben

Rolle: **Oberfläche + Oberflächentests.** Grundlage: Betreiberentscheidung 31.12.2026
(`docs/entscheidungen.md` **E-MYS-139**, führt Hermes). Voraussetzungen: `MYS-10-01` (Thema entfernt,
`FASSUNG` `'v5'`) und `MYS-10-02` (Schnittstelle: `art`-Standard `nicht_bestimmt`, `ort`, `zeitpunktAm`,
`PATCH` erweitert) sind bestanden. **Hier keine Schema- oder Schnittstellenänderung** — nur was
`MYS-10-02` beschlossen hat, in der Oberfläche verwenden.

### Ziel

1. **Vertrag zuerst: `uistructure.md` § 12 (A4 Aushang schreiben) neu schreiben** — Zweck: „einen Aushang verfassen — der Text steht im Mittelpunkt, alles andere ist freiwillig"; Reihenfolge:
   **Kopf → Textfeld (groß, oben, Autofokus) → Vorlagen M38 (bleiben, wie sie sind) → „Art" → „Ort (freiwillig)" → „Zeit (freiwillig)" → Empfängerkreis „Öffentlich für alle" → Knopf „Speichern" → Rückweg.**
   - **Art:** Auswahl aus `nicht bestimmt` (Wert `nicht_bestimmt`, **Vorbelegung**) und den acht bisherigen Arten; steht **unter** dem Textfeld; die Option „Bitte wählen" entfällt.
   - **Ort (freiwillig):** Auswahlfeld mit Optionen: „Keine Angabe (mein Ort)" (Vorbelegung, Wert leer), dann die **Nachbarorte** des Kontos (aus `GET /api/mys/v1/orte/{ort_id}/nachbarn`, Name → `ortNennung`), „Anderer Ort …" (zeigt ein Freitextfeld 1–120 Zeichen), „Standort/Koordinaten" (zeigt zwei Zahlenfelder „Breite"/„Länge" und den Knopf „Meinen Standort verwenden"; der löst die Browser-Standortabfrage **nur auf Klick** aus, Fehlschlag/Ablehnung als verständlicher Satz, keine Vorratsabfrage).
   - **Zeit (freiwillig):** Eingabe Datum + Uhrzeit (`datetime-local`, Ortszeit des Browsers), leer = keine Zeit, Knopf „Zeit löschen".
   - **Knopf „Speichern"** (statt „Aushang veröffentlichen"); Text wird „Wird gespeichert …" gesperrt während des Sendens. **Wer nur Text eingibt und „Speichern" drückt, erzeugt einen gültigen Aushang** (`art = nicht_bestimmt`, ohne Ort, ohne Zeit).
   - Meldungen, Zustände (leer/lädt/Fehler/Erfolg/503/401), Tastatur-Reihenfolge (neu), Fokus, keine Fachlogik im Browser: wie bisher fortgeschrieben; „Kein Ortsfeld" von E-MYS-36 ersetzen: der Anker ist der Heimatort des Kontos, „Ort" ist eine **freiwillige Angabe zur Anzeige**.
   - **A2/A3 (`uistructure.md` § 9, § 10):** Karten/Beitrag zeigen **Art-Abzeichen nur, wenn `art ≠ nicht_bestimmt`**; „Ort: <ortNennung>" nur wenn gesetzt, sonst bei Koordinaten „Standort: <lat>, <lon>" (mit Punkt statt Komma, 4–5 Nachkommastellen); „Zeit: <Datum, Uhrzeit>" in Ortszeit des Browsers, nur wenn `zeitpunktAm` gesetzt. Das Bearbeiten in A3 umfasst Text, Art, Ort und Zeit.
2. **Code (`wwwroot`):** `schreiben.html`, `schreiben.js` nach § 12 umbauen (Reihenfolge im DOM wirklich Text zuerst; `autofocus` auf dem Textfeld; Art-`<select>` mit `<option value="nicht_bestimmt" selected>`; Standardart wird beim Senden mitgeschickt oder weggelassen — beides ergibt `nicht_bestimmt`); Nachbarorte über den vorhandenen Endpunkt laden (nur wenn angemeldet und Ort bestätigt; Fehler still als „keine Nachbarorte" behandeln, das Freitextfeld bleibt); `app.js` und `beitrag.js` für Anzeige und Bearbeiten (Art/Ort/Zeit) nachziehen; Art-Filter in A2 um die Option „nicht bestimmt" (`nicht_bestimmt`) ergänzen. Keine neuen Bibliotheken, keine CDNs.
3. **`wwwroot/sw.js`: `FASSUNG` auf `'v6'` erhöhen** (Regel E-MYS-127; alle geänderten Programmdateien müssen in der Positivliste stehen, sofern sie es vorher waren).
4. **Tests (`tests/Mys.Tests/`):** Oberflächenprüfungen ergänzen: in `schreiben.html` steht das Textfeld **vor** dem Art-Auswahlfeld; Option `nicht_bestimmt` ist vorausgewählt; Knopfbeschriftung „Speichern" vorhanden; kein Feld/Text „Thema"/„Aushang veröffentlichen"; Nachbarorte-Endpunkt wird referenziert; `FASSUNG` `'v6'`; PWA-Positivliste unverändert vollständig; Anzeige-Logik für `nicht_bestimmt` (kein Art-Abzeichen) in den JS-Prüfungen, soweit das Projekt so prüft. Bestehende Prüfungen anpassen, die noch „Aushang veröffentlichen" oder das alte „Pflicht-Art"-Verhalten festschreiben (im Bericht nennen). `dotnet test --solution Mys.slnx` **alle grün** (Zahl im Bericht).
5. **Sonstige Doku:** `docs/01-mys-schnittstelle.md` nur, falls ein Feldname/Beispiel aus `MYS-10-02` in der Oberfläche anders heißt (dann angleichen, E-MYS-139 nennt die Regel: fehlt = unverändert, `null` = leeren); `docs/wp-09-*`/`docs/08-*` nur, wenn sie die alte Schreibseite als Abnahmekriterium führen (Halbsatz „geändert durch MYS-10-03/E-MYS-139" genügt). **Nicht** ändern: `docs/entscheidungen.md`.

### Erlaubt / Ausgeschlossen

- Erlaubt: `uistructure.md` (§ 9, § 10, § 12 und betroffene Datenbindungen), `wwwroot/schreiben.html`, `schreiben.js`, `app.js`, `beitrag.js`, `sw.js` (Fassung + Liste), ggf. `app.css`, HTML/JS der betroffenen Ansichten soweit für die Anzeige nötig, `tests/Mys.Tests/**`, `docs/01` nur bei Namensabweichung, `BERICHT.md`.
- **Zusatz (Hermes, Prüfung MYS-10-01):** A7-Reste bereinigen — in `uistructure.md` § 11 den Satz
  „A1–A4, A6–A9, A10, A11 und **A7** sind … beschrieben“ auf die tatsächlich beschriebenen Ansichten
  ohne A7 umstellen und in `docs/01-mys-schnittstelle.md` die Zuordnungszeile `M22 | S | reine Ansicht A7`
  als „entfällt (E-MYS-139)“ kennzeichnen.

- **Ausgeschlossen:** `db/`, `datastructure.md`, neue Endpunkte, `docs/entscheidungen.md`, RWI, Bürgerlobby, `demo.env`; keine Karte/Landkarte, keine Suche nach Ort/Zeit (späterer Schritt).

### Abnahme (Nachweise im Bericht)

- Build 0/0; `dotnet test --solution Mys.slnx` alle grün (Zahl); geänderte Dateien; `sw.js` `FASSUNG = 'v6'`.
- Testinstanz mit neuem Stand gebaut/neu gestartet; `curl -s http://127.0.0.1:5088/api/mys/v1/meta` → `{"mys":true,"rwi":true}`; `curl -s http://127.0.0.1:5088/schreiben.html | grep -n "Speichern\|nicht_bestimmt\|Aushang veröffentlichen"` zeigt die neue Beschriftung/Option und **kein** „Aushang veröffentlichen"; `GET /sw.js` trägt `'v6'`.
- Gegenprobe Schnittstelle mit Testkonto (aus `~/mys-demo/testpersonen_anlegen.py`): `POST /api/mys/v1/beitraege` mit nur `text` → `201`, `art = nicht_bestimmt`; mit `ortNennung`/`ort` und `zeitpunktAm` wie in `MYS-10-02` → gespeichert; `GET /api/mys/v1/beitraege?ort_id=…` liefert die Felder.
- Kurzbericht. Keine Folgeaufträge schreiben — Hermes prüft und führt weiter.
