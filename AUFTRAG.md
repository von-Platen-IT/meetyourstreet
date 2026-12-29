# Auftrag an Zoo Code

Kennung: MYS-09-06
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09j · Nachbesserung: Ablagefassung erhöhen, Testbetrieb-Bestätigungslink, ausschaltbares Testprotokoll

Rolle: **Nachbesserung**. Ein Mangel aus `MYS-09-05` und zwei Lücken aus dem Oberflächentest
vom 29.12.2026 (Hermes, E-MYS-132):

1. **Mangel aus `MYS-09-05`:** `src/Mys.Web/wwwroot/konto.js` wurde geändert, steht aber in der
   Positivliste von `src/Mys.Web/wwwroot/sw.js` (Zeile 34); `FASSUNG` blieb trotzdem `'v3'`
   (`sw.js` Zeile 9). Nach der Regel E-MYS-127 liefert der Browser damit weiterhin die **alte**
   `konto.js` aus — die Korrektur erreicht den Nutzer nie. (Der Bericht hat `sw.js` als „unverändert“
   gemeldet, das war der Fehler.)
2. **Kein E-Mail-Versand** (`KeinVersandNaht`): Nach der Registrierung steht „Wir haben dir eine E-Mail
   geschickt“ mit Token-Feld, es kommt aber nie ein Token. Für Prüfläufe fehlt ein Schalter, der den
   Bestätigungslink (Registrierung, Passwort-Reset) sichtbar macht.
3. **Kein Testprotokoll in mys**: Für die Beweisführung fehlt ein ausschaltbares Anfrageprotokoll wie im
   RWI (`src/Rwi.Web/Testprotokoll.cs` als Vorbild; dort `UseRwiTestprotokoll`, Schalter
   `Rwi:Testprotokoll` / `Rwi:TestprotokollPfad`).

### Entscheidungen (Hermes, E-MYS-132)

- **(0) `FASSUNG` in `src/Mys.Web/wwwroot/sw.js` steigt auf `'v4'`** — wegen der geänderten `konto.js`
  (Mangel aus MYS-09-05) und der in diesem Paket geänderten `anmelden.js`.
- **(1) `MeetYourStreet:Testbetrieb`** (Standard `false`; Env `MeetYourStreet__Testbetrieb=true`): nur wenn
  wahr, enthält die Antwort von `POST /api/mys/v1/konto` (201) zusätzlich `bestaetigungsLink` und die von
  `POST /api/mys/v1/konto/passwort-reset` (202) zusätzlich `resetLink` — **vollständige Adresse** auf der
  Heimatadresse: `…/anmelden.html?schritt=bestaetigen&token=<token>` bzw.
  `…/anmelden.html?schritt=neu&token=<token>`. Fehlt die Heimatadresse (soll nicht vorkommen, A5), entfällt
  das Feld. Die Oberfläche zeigt im Testbetrieb den Link als anklickbaren Text („Testbetrieb:
  Bestätigungslink öffnen“) und sonst **nichts** davon. In Produktion (`false`) sind Antworten und
  Oberfläche unverändert. Aufnahme in `docs/06-betrieb-fuer-fremde.md` (Konfigurationstabelle) und
  `SECURITY.md`: „nur Entwicklung/Test — in Produktion aus lassen“.
  **Es gibt keine Seiten `bestaetigen.html`/`passwort-neu.html`** — die Anmeldeseite `anmelden.html` hat die
  Schritte `formular|bestaetigen|anfordern|neu` (`anmelden.html`, `anmelden.js`). Deshalb liest `anmelden.js`
  in `init()` **einmal** die Adressparameter `schritt` (nur `bestaetigen` oder `neu` zulässig) und `token`;
  danach steht der richtige Schritt mit gefülltem Token, der Nutzer drückt nur noch den vorhandenen Knopf.
  Keine neuen Seiten, keine neuen Feldnamen.
- **(2) `MeetYourStreet:Testprotokoll`** (Standard `false`) und `MeetYourStreet:TestprotokollPfad`
  (Standard `mys-testprotokoll.jsonl` neben der Anwendung): Middleware wie im RWI. Zeile je Anfrage:
  `zeit` (UTC, `yyyy-MM-ddTHH:mm:ss.fffZ`), `art` `"anfrage"`, `methode`, `pfad`, `abfrage` (Query ohne
  Host), `status`, `dauer_ms`, `antwort_bytes`, `konto` (erste 8 Zeichen der `konto_id` **nur** wenn
  angemeldet, sonst leer), `vorgang` (Endpunktname, z. B. `SuchenAsync`), `fehler` (ProblemDetails-Code,
  nur wenn gesetzt). **Keine** Kopfzeilen, **keine** Inhalte, **keine** Passwörter/Token; Datei ohne BOM;
  Schreibfehler dürfen die Anwendung nie stören (try/catch wie im RWI); Standard aus. Konfigurationstabelle
  in `docs/06-betrieb-fuer-fremde.md` ergänzen.

### Ziel (kleinste erlaubte Änderung je Datei)

- `src/Mys.Web/wwwroot/sw.js`: **nur** `var FASSUNG = 'v4';` (Liste unverändert).
- `src/Mys.Web/Testprotokoll.cs` (neu): Middleware nach dem Vorbild aus dem RWI, aber Schalter
  `MeetYourStreet:Testprotokoll`/`MeetYourStreet:TestprotokollPfad`; Einbindung als Erweiterung
  `UseMysTestprotokoll(this WebApplication app, IConfiguration configuration)`.
- `src/Mys.Web/Einbau.cs`: in `UseMeetYourStreet` die Erweiterung einbinden, **nur** wenn der Schalter wahr
  ist (`if (configuration[...Testprotokoll] == true)`); `Program.cs` bleibt unverändert, wenn dort schon
  `UseMeetYourStreet` steht.
- `src/Mys.Web/KontoEndpunkte.cs`: `RegistrierungAsync` gibt bei `Testbetrieb` statt `Results.Created(...)`
  dieselbe 201-Antwort **mit** `bestaetigungsLink`; `PasswortResetAnfordernAsync` bei `Testbetrieb` statt
  `Results.Accepted()` ein 202 mit `resetLink`. Inhalt in Produktion unverändert (kein Feld, kein anderer
  Statuscode). Heimatadresse aus `IConfiguration`/`Heimatadresse`-Baustein, keinen Ersatzwert erfinden.
- `src/Mys.Web/wwwroot/anmelden.js`: in `init()` `schritt`/`token` aus `window.location.search` übernehmen
  (nur die zwei erlaubten Schrittnamen); im Testbetrieb-Zustand den Link aus der Antwort anzeigen.
- `src/Mys.Web/wwwroot/anmelden.html`: im Schritt `bestaetigen`/`neu` einen Absatz für den Testbetrieb-Link
  (`x-show` nur wenn vorhanden), Link als `<a :href>` mit Text „Testbetrieb: Bestätigungslink öffnen“.
- Doku: `uistructure.md` (A1: Testbetrieb-Link und Schritt/Token aus der Adresse — je ein Halbsatz),
  `docs/01-mys-schnittstelle.md` (`bestaetigungsLink`/`resetLink` als „nur bei Testbetrieb“),
  `docs/06-betrieb-fuer-fremde.md` (beide Schalter in der Konfigurationstabelle), `SECURITY.md`
  (Testbetrieb nur Entwicklung/Test).
- Tests in `tests/Mys.Tests/` (neue Datei `TestbetriebTests.cs` oder Ergänzung in `KontoEndpunkteTests.cs`;
  Muster `RegistriereUeberEndpunktAsync`, `MitCookie`): 1. ohne Schalter enthält die 201-Antwort **kein**
  `bestaetigungsLink`; 2. mit Schalter enthält sie einen Link, der `anmelden.html?schritt=bestaetigen&token=`
  enthält, und der Token daraus bestätigt das Konto (204); 3. Testprotokoll an → genau eine Zeile mit
  `methode`, `pfad`, `status` und leerem `konto` bei einer Gastanfrage; 4. Testprotokoll aus → keine Datei
  oder keine neue Zeile. Neue Tabellen entstehen nicht; die Aufräum-Blöcke `DROP … CASCADE` in
  `tests/Mys.Tests/*.cs` bleiben deshalb unverändert (Zahl mitprüfen).
- `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container
  `mys-mys-db-1`, Port 5435; Passwort vorher per `ALTER USER mys PASSWORD …` setzen). Stand vorher:
  397 gesamt, alle grün; alle Prüffälle grün, Zahl nennen.
- Gegenprobe in der Testinstanz (erlaubt, wenn nach dem Bau der Bericht noch nicht geschrieben ist):
  `dotnet build -c Release Mys.slnx`, Einheit `mys-demo` neu starten
  (`systemctl --user restart mys-demo`), `curl -s http://127.0.0.1:5088/api/mys/v1/meta` →
  `{"mys":true,"rwi":true}`, `curl -s http://127.0.0.1:5088/sw.js | grep FASSUNG` → `'v4'`.
  Ein Testkonto auf `@example.org` in `mys_demo` ist dafür erlaubt (keine anderen Daten ändern).
- Keine Schemaänderung, kein Eingriff in RWI/Bürgerlobby.

### Abnahme

Kurzbericht mit Testzahl, `grep -n "FASSUNG =" src/Mys.Web/wwwroot/sw.js` und den Gegenproben.
Keine Folgeaufträge.
