# Auftrag an Zoo Code

Kennung: MYS-04-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-04 · RWI-Zugriff: Zugriffsnaht, HTTP-Klient, Fehlerauswertung und Kennungsgleichheit (Code)

Rolle: Schnittstellen und Datenhaltung. WP-03 (Konto) ist mit `MYS-03-05` abgeschlossen. Jetzt folgt WP-04 aus `VORAB-PLAN.md` / README § 9: **genau eine** Zugriffsnaht `IRwiZugriff` und **eine** Umsetzung (HTTP-Klient), die den RWI über `GET /api/v1/rwi/by-url` auflöst, die Fehlerantworten auswertet und die Kennungsgleichheit (ZM1) belegt. Noch **kein** Schreibvorgang (`PUT`/`DELETE`, das ist WP-05), kein Endpunkt, keine Oberfläche.

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Core/Rwi/IRwiZugriff.cs` — **neu**. Zugriffsnaht und Ergebnistypen, ohne Datenbank und ohne Oberfläche (V2):
  - `public enum RwiErgebnis { Gefunden, NichtGefunden, UnbrauchbareUrl, Ausfall }`
  - `public sealed record RwiAufloesung(RwiErgebnis Ergebnis, Guid? Kennung);`
  - `public interface IRwiZugriff { Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default); }`
- `src/Mys.Core/Rwi/Kennungsrechner.cs` — **neu**. `public static bool Versuche(string url, out Guid kennung)`: kanonisiert über `ItKuemmerer.Rwi.Core.Url.Kanonisierer.Kanonisieren` und rechnet die Kennung über `ItKuemmerer.Rwi.Core.Ableitung.Kennung.Aus`. Bei unbrauchbarer URL (`ArgumentException` des Kanonisierers) → `false`, `kennung` = `Guid.Empty`. **Keine eigene UUIDv5-Umsetzung** — mys ruft ausdrücklich das RWI-Paket; das ist der Kern von ZM1 (E-MYS-10).
- `src/Mys.Web/Rwi/HttpRwiZugriff.cs` — **neu**. `internal sealed class HttpRwiZugriff : IRwiZugriff` mit einem übergebenen `HttpClient`. Aufruf `GET api/v1/rwi/by-url?url=<url-kodiert>`; Auswertung: `200` → `Gefunden` mit der `guid` aus dem `RwiDto`; `404` → `NichtGefunden`; `400` → `UnbrauchbareUrl`; jeder andere Status (z. B. `409`, `429`, `500`) oder eine Ausnahme (kein Netz, Zeitüberschreitung, unlesbare Antwort) → `Ausfall`. Bei Fehlerantworten keine internen Angaben weiterreichen.
- `src/Mys.Web/AssemblyInfo.cs` — **neu, nur wenn nötig** für `[assembly: InternalsVisibleTo("Mys.Tests")]`, damit der Test den Klienten erreicht.
- `src/Mys.Web/DependencyInjection.cs` — in `AddMysWeb` die Naht registrieren: ist `MeetYourStreet:RwiAdresse` gesetzt und eine absolute http/https-Adresse, `IRwiZugriff` auf einen `HttpRwiZugriff` mit dieser Basisadresse verdrahten; fehlt oder taugt die Angabe, bleibt `IRwiZugriff` unregistriert und mys startet trotzdem (erst WP-05 braucht die Naht).
- `.env.example` — eine Zeile `MeetYourStreet__RwiAdresse=` ergänzen (Beispielwert leer, keine echte Adresse, keine Zugangsdaten).
- `tests/Mys.Tests/RwiZugriffTests.cs` — **neu**. Prüfläufe siehe Abnahme.
- `docs/entscheidungen.md` — **nicht** ändern; E-MYS-09 und E-MYS-10 sind dort bereits eingetragen.

**Ausgeschlossen:** kein `PUT` / `DELETE` und kein Widerruf (WP-05); kein Endpunkt, keine Route, keine Oberfläche; keine Änderung an `datastructure.md`, `db/mys-schema.sql`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`; keine echte RWI-Adresse und keine Zugangsdaten; keine Änderung am RWI-Projekt; kein Start eines laufenden `Rwi.Api` und keine fremde Datenbank im Test (V1).

**Fachliche Vorgabe (entschieden, E-MYS-09 und E-MYS-10):**
- Die Naht liegt in `Mys.Core` (Rang „Zugriffsnaht", README § 3.3), die HTTP-Umsetzung in `Mys.Web` (die Schicht, die nach außen spricht, README § 3.2). Kein fünftes Projekt — README § 3.3 nennt vier Pakete.
- Der Verbindungsweg zum RWI ist Konfiguration (`MeetYourStreet:RwiAdresse`), nie im Browser und nie fest im Code (§ 3.2 Regel 2, § 3.3).
- **ZM1 offline belegen:** mys baut die Kennung nicht nach. Der Test prüft, dass `Kennungsrechner.Versuche` für eine feste URL dieselbe Kennung liefert wie `Kennung.Aus(Kanonisierer.Kanonisieren(url))` (dasselbe Paket wie der RWI-Dienst), und dass der Klient die vom Prüf-Doppel gelieferte Kennung übernimmt. Ein echter Prüflauf gegen ein **laufendes** `Rwi.Api` ist **nicht** Teil dieses Pakets und wird, falls überhaupt vorhanden, getrennt gemeldet — **nicht** als bestanden behauptet.

**Schritte:**
1. Voraussetzungen lesen: README § 3.2–3.6, § 9 (WP-04), § 11 ZM1; `abbildung-rwi.md` § 4; `~/webprojects/rwi/docs/02-api-vertrag.md` § 0 (Kennung), § 2 (`RwiDto`), § 3 (`by-url`: `200`/`404`/`400`).
2. Zuerst gezielt fehlschlagende Tests zeigen (die neuen Typen fehlen → der Test baut nicht), dann minimal umsetzen, erneut prüfen.
3. Tests gegen ein **Prüf-Doppel** (eigener `HttpMessageHandler`, der den `by-url`-Vertrag nachbildet): `200` mit `guid` → `Gefunden` und dieselbe Kennung wie `Kennungsrechner`; `404` → `NichtGefunden`; `400` → `UnbrauchbareUrl`; `500` und ein Wurf im Handler → `Ausfall`; eine unbrauchbare URL liefert in `Kennungsrechner.Versuche` `false`.
4. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Alle bisherigen 55 Tests bleiben grün; neue Tests grün (`Gefunden` mit gleicher Kennung wie `Kennungsrechner`; je ein Fall `404`, `400`, `Ausfall`; unbrauchbare URL im `Kennungsrechner` = `false`); mys bildet die Kennung über `ItKuemmerer.Rwi.Core` (keine eigene UUIDv5); `IRwiZugriff` liegt in `Mys.Core`, die HTTP-Umsetzung in `Mys.Web`, Registrierung nur bei gesetzter `MeetYourStreet:RwiAdresse`; keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
