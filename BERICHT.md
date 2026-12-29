# Rückmeldung von Zoo Code

Kennung: MYS-09-06
Status: FERTIG

## Auftrag

WP-09j: `FASSUNG` in `sw.js` auf `'v4'` (Mangel aus MYS-09-05), Testbetrieb-Schalter mit
`bestaetigungsLink`/`resetLink`, ausschaltbares Testprotokoll. Einzelheiten in `AUFTRAG.md`
(Kennung MYS-09-06).

## Ergebnis

### Geänderte Dateien

- `src/Mys.Web/wwwroot/sw.js` — `FASSUNG` auf `'v4'` (Liste unverändert).
- `src/Mys.Web/Testprotokoll.cs` (neu) — Middleware `UseMysTestprotokoll`, Schalter
  `MeetYourStreet:Testprotokoll`/`MeetYourStreet:TestprotokollPfad`, JSON-Zeile je Anfrage,
  Datei ohne BOM, Schreibfehler werden verschluckt.
- `src/Mys.Web/Einbau.cs` — Testprotokoll nur bei Schalter wahr eingebunden; bei
  `MeetYourStreet:Testbetrieb=true` wird `TestbetriebVersandNaht` statt `KeinVersandNaht` registriert.
- `src/Mys.Web/KontoEndpunkte.cs` — `TestbetriebVersandNaht`, `RegistrierungAntwortMitLink`,
  `PasswortResetAntwort`; `RegistrierungAsync` liefert bei Testbetrieb `bestaetigungsLink`,
  `PasswortResetAnfordernAsync` liefert bei Testbetrieb `resetLink` (202); Link auf der
  Heimatadresse, ohne Heimatadresse entfällt das Feld.
- `src/Mys.Web/ProblemHelfer.cs` — setzt `mys.fehler_code` in `HttpContext.Items`, damit das
  Testprotokoll den ProblemDetails-Code schreiben kann (kleine, notwendige Ergänzung außerhalb
  der Auftragsliste).
- `src/Mys.Web/wwwroot/anmelden.js` — `schritt`/`token` aus der Adresse in `init()`, Testlink
  aus der Antwort anzeigen, bei Wechsel/Erfolg leeren.
- `src/Mys.Web/wwwroot/anmelden.html` — Testbetrieb-Link im Schritt `bestaetigen` und `neu`.
- `uistructure.md` — A1 um Testbetrieb-Link und Schritt/Token aus der Adresse ergänzt; Fassung 0.25.
- `docs/01-mys-schnittstelle.md` — `bestaetigungsLink`/`resetLink` als „nur bei Testbetrieb“;
  Fassung 0.19.
- `docs/06-betrieb-fuer-fremde.md` — beide Schalter und `TestprotokollPfad` in der Konfigurationstabelle.
- `SECURITY.md` — Testbetrieb/Testprotokoll nur Entwicklung/Test, in Produktion aus lassen.
- `tests/Mys.Tests/KontoEndpunkteTests.cs` — vier neue Prüffälle (ohne Schalter kein Link; mit
  Schalter Link und Bestätigung 204; Testprotokoll an genau eine Zeile; Testprotokoll aus keine Datei).

### Prüfungen

- `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank `mys_test` (Container
  `mys-mys-db-1`, Port 5435) — **401 gesamt, 401 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**
  (vorher 397; +4 neue Prüffälle).
- `dotnet build -c Release Mys.slnx` — 0 Warnungen, 0 Fehler.
- Gegenprobe Testinstanz: `systemctl --user restart mys-demo`;
  `curl -s http://127.0.0.1:5088/api/mys/v1/meta` → `{"mys":true,"rwi":true}`;
  `curl -s http://127.0.0.1:5088/sw.js | grep -n "FASSUNG ="` → `9:var FASSUNG = 'v4';`.
- `grep -n "FASSUNG =" src/Mys.Web/wwwroot/sw.js` → `9:var FASSUNG = 'v4';`.

### Abweichungen

- `src/Mys.Web/ProblemHelfer.cs` zusätzlich geändert, weil der ProblemDetails-Code sonst nicht
  ohne Pufferung des Antwortinhalts ins Testprotokoll gelangt.
- Die vier neuen Prüffälle stehen in `KontoEndpunkteTests.cs` (vom Auftrag erlaubte Alternative);
  dadurch bleibt der vorhandene `DROP … CASCADE`-Block unverändert.
- `uistructure.md` Fassung auf 0.25 und `docs/01-mys-schnittstelle.md` Fassung auf 0.19 erhöht.

### Offene Punkte

- Keine.
