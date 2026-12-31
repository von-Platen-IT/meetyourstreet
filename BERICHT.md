# Rückmeldung von Zoo Code

Kennung: MYS-10-03
Status: FERTIG

## Auftrag

WP-10c · Schreibseite A4 neu (Text im Mittelpunkt, Knopf „Speichern"), Anzeige und Bearbeiten der neuen Angaben
(E-MYS-139). Einzelheiten in `AUFTRAG.md` (Kennung MYS-10-03).

## Ergebnis

**Vertrag zuerst (U0):** `uistructure.md` § 12 (A4) neu geschrieben (Text zuerst, Autofokus, Vorlagen M38, Art mit
Vorbelegung `nicht_bestimmt`, Ort/Zeit freiwillig, Knopf „Speichern", Zustände/Tastatur/Fokus fortgeschrieben);
§ 4 (A2) und § 5 (A3) um die Anzeige-Regeln (Art-Abzeichen nur bei `art ≠ nicht_bestimmt`, „Ort: …"/„Standort: …",
„Zeit: …") und das erweiterte Bearbeiten ergänzt; § 9 um Gegenprobe 11, § 10 um UI-14 ergänzt; § 11 ohne A7.
`docs/01-mys-schnittstelle.md`: M22 als „entfällt (E-MYS-139)" gekennzeichnet.

**Code (`wwwroot`):**
- `schreiben.html`/`schreiben.js`: DOM-Reihenfolge Text → Vorlagen → Art → Ort → Zeit → Empfängerkreis → „Speichern";
  `autofocus`; `<option value="nicht_bestimmt" selected>`; Nachbarorte über `GET /api/mys/v1/orte/{ort_id}/nachbarn`
  (Fehler still als keine Nachbarorte); „Anderer Ort …" (1–120 Zeichen); „Standort/Koordinaten" mit „Meinen Standort
  verwenden" (Browser-Ortung nur auf Klick, Fehlschlag als Satz); `datetime-local` + „Zeit löschen"; „Wird gespeichert …";
  nur Text ergibt gültigen Aushang (`art = nicht_bestimmt`, ohne Ort/Zeit).
- `app.js`: gemeinsame Helfer `artAbzeichen`, `ortZeile`, `zeitZeile`, `lokalZuIso`, `isoZuLokal`, `ortAuswahlDaten`
  (Nachbarorte, Ort-Auswahl, Standort); Art-Filter in A2 um „nicht bestimmt" (`nicht_bestimmt`) ergänzt.
- `index.html`: Art-Abzeichen nur bei `art ≠ nicht_bestimmt`, Ort/Standort/Zeit in Liste und Suchtreffern.
- `beitrag.html`/`beitrag.js`: Anzeige Art/Ort/Zeit; Bearbeiten umfasst Text, Art, Ort und Zeit (`PATCH` mit
  `text`, `art`, `ort`, `zeitpunktAm`; `null` leert).
- `sw.js`: `FASSUNG = 'v6'`; Positivliste unverändert vollständig.

**Tests (`tests/Mys.Tests/OberflaecheTests.cs`):** `SchreibseiteWirdAusgeliefertUndAushangOhneSitzungIst401` auf
„Speichern" umgestellt (kein „Aushang veröffentlichen" mehr); neu `SchreibseiteA4TextZuerstUndFreiwilligeAngaben`,
`SwFassungIstV6`, `AnzeigeNichtBestimmtOhneArtAbzeichen`. Keine weiteren Prüfungen schrieben altes Verhalten fest.

**Prüfung:**
- `dotnet build Mys.slnx` (Debug) und `dotnet build -c Release Mys.slnx`: 0 Warnungen / 0 Fehler.
- `dotnet test --solution Mys.slnx` (Prüfdatenbank `mys_test`): **407 gesamt / 407 erfolgreich / 0 fehlgeschlagen /
  0 übersprungen** (6m 19s).
- Testinstanz mit neuem Stand (Release) neu gebaut und neu gestartet; `GET /api/mys/v1/meta` → `{"mys":true,"rwi":true}`;
  `GET /schreiben.html` zeigt `nicht_bestimmt` (selected) und „Speichern", kein „Aushang veröffentlichen";
  `GET /sw.js` trägt `var FASSUNG = 'v6';`.
- Gegenprobe Schnittstelle mit Testkonto (Erika Muster): `POST /api/mys/v1/beitraege` nur mit `text` → `201`,
  `art = nicht_bestimmt`; mit `ort` (`{name, lat, lon}`) und `zeitpunktAm` → `201`; `GET /api/mys/v1/beitraege?ort_id=…`
  liefert `ortNennung`, `geoLat`, `geoLon`, `zeitpunktAm` (UTC `Z`).

**Geänderte Dateien:** `uistructure.md`, `docs/01-mys-schnittstelle.md`, `src/Mys.Web/wwwroot/app.js`,
`index.html`, `schreiben.html`, `schreiben.js`, `beitrag.html`, `beitrag.js`, `sw.js`,
`tests/Mys.Tests/OberflaecheTests.cs`, `BERICHT.md`.

**Fehlende Nachweise:** keine. Keine blockierende Frage.
