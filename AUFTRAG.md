# Auftrag an Zoo Code

Kennung: MYS-09-07
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09k · Sitzungscookie: `Secure` am Übertragungsweg entscheiden (http-Betrieb wieder anmeldbar)

Rolle: **Nachbesserung**. `MYS-09-06` ist bestanden (eigene Prüfung: `401/401` Prüffälle grün,
`FASSUNG = 'v4'` in `sw.js` und über `curl /sw.js`; Testbetrieb-Link, Bestätigung 204 und Testprotokoll
in der laufenden Testinstanz selbst nachgefahren). Bei dieser Gegenprobe ist ein **Fund** aufgetreten:

- Die Anmeldung setzt das Sitzungscookie mit `Secure`, weil `KontoEndpunkte.cs` Zeile 250
  `environment.IsProduction()` übergibt. Die Testinstanz läuft in `Production` und wird über
  `http://localhost:5088` ausgeliefert; `curl -i -X POST /api/mys/v1/konto/anmeldung` zeigt
  `mys_sitzung=…; path=/; secure; samesite=lax; httponly`.
- Folge: Chrome und Firefox nehmen ein `Secure`-Cookie nur auf `localhost` an. Auf jeder anderen
  http-Adresse (VM im Tailnet, `http://100.84.91.21:5088`, Testgerät im WLAN) meldet die Anmeldung
  **200**, der nächste Aufruf antwortet aber `401 nicht_angemeldet` — ein Fehlerbild, das wie ein
  Programmfehler aussieht, aber keiner ist (M20: die Anzeige darf nicht rätselhaft scheitern).
  Eigene Probe: derselbe Aufruf mit `Host=127.0.0.1` und ohne Sitzungscookie im Python-Client
  liefert genau dieses 401, obwohl die Anmeldung 200 war.

### Entscheidung (Hermes, E-MYS-134)

- `Secure` folgt dem **tatsächlichen** Übertragungsweg: `secure = http.Request.IsHttps` — bei allen
  sechs Aufrufen von `SitzungCookie.Setze`/`SitzungCookie.Loesche` in `src/Mys.Web/KontoEndpunkte.cs`.
  Ein Stellvertreter, der TLS beendet, setzt `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`; dann sieht der
  Dienst `https` und das Cookie trägt weiterhin `Secure` (Dokumentation, kein eigener Proxy-Code).
- Verworfen: an `IsProduction()` festhalten (jeder http-Betrieb — Testinstanz, LAN, Fremdbetrieb nach
  `docs/06-betrieb-fuer-fremde.md` — ist dann nicht anmeldbar); `Secure` ganz weglassen (Produktion über
  TLS verlöre den Schutz gegen Mitlesen im Klartext); eigene Kopfzeilen-Auswertung programmieren
  (doppelt zu dem, was ASP.NET Core mit dem Schalter schon kann).

### Ziel (kleinste erlaubte Änderung je Datei)

- `src/Mys.Web/KontoEndpunkte.cs`: an den sechs Stellen
  (Zeilen um 250, 265, 280, 364, 443, 549) `environment.IsProduction()` durch `http.Request.IsHttps`
  ersetzen. Die dadurch unbenutzt gewordenen Parameter `IHostEnvironment environment` in den
  betroffenen Endpunkt-Methoden entfernen (nur dort, keine andere Signatur ändern). Kein weiteres
  Verhalten ändern, keine neue Konfiguration.
- `SECURITY.md`: kurzer Absatz „Sitzungscookie und Transport": `Secure` wird nur bei TLS gesetzt; im
  Betrieb über TLS einen Stellvertreter mit `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` betreiben;
  unverschlüsseltes http bleibt unsicher und ist nur für Test/Entwicklung gedacht.
- `docs/06-betrieb-fuer-fremde.md`: in der Konfigurationstabelle die Zeile
  `ASPNETCORE_FORWARDEDHEADERS_ENABLED` (`true`, wenn ein Stellvertreter TLS beendet) ergänzen und in
  einem Halbsatz erklären, warum sie für die Anmeldung nötig ist.
- Tests in `tests/Mys.Tests/KontoEndpunkteTests.cs` (Muster `RegistriereUeberEndpunktAsync`,
  `MeldeAnAsync(geraet:)`):
  1. Anmeldung über **http** (Standard-Basisadresse der Prüfanwendung): `Set-Cookie` enthält **kein**
     `secure`, aber `httponly`;
  2. Anmeldung über **https** (eigener Client mit `BaseAddress = new Uri("https://localhost")`, z. B.
     `Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = … })`): `Set-Cookie`
     enthält `secure`;
  3. Abmeldung über http: das Lösch-Cookie (`mys_sitzung=; expires=…`) enthält **kein** `secure`.
     Neue Tabellen entstehen nicht; die Aufräum-Blöcke `DROP … CASCADE` in `tests/Mys.Tests/*.cs`
     bleiben unverändert (Zahl mitprüfen).
- **Kein Anstieg von `FASSUNG` in `src/Mys.Web/wwwroot/sw.js`:** es wird keine Datei aus der
  Positivliste geändert (nur Server-Code, Doku, Tests). Diese Feststellung ausdrücklich in den Bericht
  schreiben (Regel E-MYS-127).
- `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container
  `mys-mys-db-1`, Port 5435; Passwort vorher per `ALTER USER mys PASSWORD …` setzen). Stand vorher:
  **401 gesamt, alle grün**; alle Prüffälle grün, Zahl nennen.
- Gegenprobe Testinstanz: `dotnet build -c Release Mys.slnx`, Einheit neu starten
  (`pkill -f "Mys.Api.dll"`, dann `systemd-run --user --unit=mys-demo --collect /home/bernd/mys-demo/start.sh`;
  `systemctl restart` ist im Wächterlauf gesperrt), danach
  `curl -s -i -X POST http://127.0.0.1:5088/api/mys/v1/konto/anmeldung -H 'Content-Type: application/json' -d '{"email":"…","passwort":"…"}'\`
  → `Set-Cookie` **ohne** `secure`. Das vorhandene Testkonto `probe0906@example.org` gehört zur
  Testinstanz und darf mitbenutzt werden.
- Keine Schemaänderung, kein Eingriff in RWI/Bürgerlobby, keine Änderung an `scripts/`.

### Abnahme

Kurzbericht mit Testzahl, den drei neuen Prüffällen, dem `Set-Cookie`-Kopf über http und https, der
ausdrücklichen Feststellung „`FASSUNG` unverändert, keine Positivlisten-Datei geändert" und dem Satz,
dass `environment`-Parameter nicht mehr unbenutzt herumstehen.
