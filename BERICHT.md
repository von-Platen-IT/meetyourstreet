# Rückmeldung von Zoo Code

Kennung: MYS-12-11
Status: FERTIG

## Auftrag

WP-12-11 · Bereichsleiste: „Nachbarschaftshilfe“ und „Gemeinsam aktiv“ werden echte Bereiche (Filter auf A2)

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).

## Befund bestätigt

- `index.html` Z. 45–48: „Für dich“ als aktives `<span>`, danach zwei `nav-link disabled` für „Nachbarschaftshilfe“ und „Gemeinsam aktiv“.
- `app.js`: `arten`/`gewaehlteArten` (Z. 356/357), wiederholter Query-Parameter `art` (Z. 555–557), `artenSammeln` (Z. 593), `filterAnwenden` (Z. 630), `filterZuruecksetzen` (Z. 686), `init` (Z. 380).
- Art-Werte der Schreibseite: `nicht_bestimmt`, `Nachricht`, `Frage`, `Gesuch`, `Biete`, `Verschenke`, `Termin`, `Warnung`, `Verloren/Gefunden`.
- `GET /api/mys/v1/beitraege` nimmt `art` mehrfach an; `ortsbezogen` bleibt `ort_id`.

## Umsetzung

- `src/Mys.Web/wwwroot/index.html`: drei echte Bereichseinträge (`./index.html`, `?bereich=hilfe`, `?bereich=aktiv`) mit `:class` und `aria-current` nur im Grundbereich; `disabled`-Einträge entfallen; `<h1>` auf `x-text="bereichTitel"`; leerer Zustand je Bereich (Hilfe/Aktiv/Grundbereich).
- `src/Mys.Web/wwwroot/app.js`: Zustände `bereich`/`bereichTitel`; Helfer `bereichLesen()`, `bereichArten()`, `bereichSetzen()`; `bereichSetzen()` in `init()` vor `beitraegeLaden(true)` und vor dem `ort_waehlen`-Zweig; `filterZuruecksetzen()` setzt `gewaehlteArten = this.bereichArten()`.
- `src/Mys.Web/wwwroot/sw.js`: `FASSUNG` `v11` → `v12` (Z. 9), Ablageliste unverändert.
- `uistructure.md`: Fassung 0.32 → 0.33; § 2.1 Einstieg „A2 mit Filter (gebaut mit `MYS-12-11`)“; Satz zur Bereichsleiste nach dem Absatz „Der gewählte Ort bleibt …“; UI-02 Prüfsummen für `index.html`, `app.js`, `sw.js` v12.
- `README.md`: Fassung 0.16 → 0.17; § 1.8 Z. 208/211/212–214 `[VOR]` ersetzt; Paketliste um **12-10** Bereichsleiste (gebaut) ergänzt.
- `docs/01-mys-schnittstelle.md`: **unberührt** (kein neuer Endpunkt).
- `docs/entscheidungen.md`: unberührt.

## Prüfungen

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (mit `MYS_TEST_CONNECTION` auf `mys_test`, Container `mys-mys-db-1`, Port 5435): **450 gesamt, 450 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (7m 09s).
- Neue Prüffälle in `tests/Mys.Tests/OberflaecheTests.cs` (2): `BereichsleisteFuehrtZuHilfeUndAktiv`, `BereichsartenWerdenAusAbfrageGelesen`; `SwFassungIstV11` → `SwFassungIstV12`.
- Zusätzlich nötige Anpassung außerhalb des genannten Umfangs: `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs` und `tests/Mys.Tests/VerlaufOberflaecheTests.cs` prüften `v11` und wurden auf `v12` umgestellt (sonst roter Lauf durch die Fassungserhöhung).

## Belege (grep)

- `index.html` Z. 23 `x-text="bereichTitel"`, Z. 48 `href="./index.html?bereich=hilfe"`, Z. 50 `href="./index.html?bereich=aktiv"`.
- `app.js` Z. 358/359 Zustände, Z. 382 `bereichLesen`, Z. 392 `bereichArten`, Z. 402 `bereichSetzen`, Z. 420 Aufruf in `init`, Z. 722 `filterZuruecksetzen`.
- `sw.js` Z. 9 `var FASSUNG = 'v12';`.
- `README.md` Z. 3 Fassung 0.17; `uistructure.md` Z. 3 Fassung 0.33.
- Gegenprobe 1: `grep -n "disabled" src/Mys.Web/wwwroot/index.html` → kein Treffer.
- Gegenprobe 2: `grep -n "E-MYS-155" uistructure.md README.md` → Treffer in beiden Dateien (uistructure.md Z. 50, README.md Z. 214).

## Offene Punkte

Keine.
