# MeetYourStreet · Konto Teil 3 – Protokoll

**Datum:** 26.12.2026 · **Paket:** MYS-03-03 (WP-03, Teil 3) · **Rolle:** Schnittstellen · **Datenbank:** eigene Prüfdatenbank `mys_test` (Container `mys-db`, Port 5435)

Keine Zugangsdaten in diesem Protokoll. Keine Schemaänderung, keine Migration beim Dienststart.

## 1. Umfang und geänderte Pfade

Teil 3 legt die HTTP-Endpunkte für die in Teil 2 gebauten Abläufe offen und führt die Sitzung als httpOnly-Cookie. Weiterhin ohne Oberfläche, ohne echten E-Mail-Versand und ohne Schemaänderung.

- **Web (`src/Mys.Web`):**
  - `KontoEndpunkte.cs` (neu): Minimal-API unter `/api/mys/v1/konto`, Anfrage-/Antworttypen, Fehlerabbildung auf Problem Details, `Cache-Control: no-store` für alle Antworten der Gruppe.
  - `Sitzung.cs` (neu): Cookie `mys_sitzung` (`HttpOnly`, `SameSite=Lax`, `Secure` nur in Produktion), `SitzungFilter` als Zugriffsprüfung (V4).
  - `Drosselung.cs` (neu): ASP.NET-Core-Rate-Limiting (`AddRateLimiter`/`UseRateLimiter`) mit Fenstern je normalisierter E-Mail und je Absender (E-MYS-07).
  - `ProblemHelfer.cs` (neu): einheitliche Problem-Details-Antworten mit domainunabhängiger `type`-Kennung (`urn:mys:problem:…`).
  - `DependencyInjection.cs`: `AddMysWeb` registriert `SitzungFilter` und die Drosselung; `MapMysApi` mappt die Kontoendpunkte.
- **Verdrahtung (`src/Mys.Api/Program.cs`):** `app.UseRateLimiter()` vor `app.MapMysApi()`; `public partial class Program { }` für die HTTP-Integrationstests. Keine weitere Logik.
- **Tests (`tests/Mys.Tests`):**
  - `Mys.Tests.csproj`: `Microsoft.AspNetCore.Mvc.Testing` 10.0.12, `FrameworkReference Microsoft.AspNetCore.App`, Projektverweis auf `Mys.Api` (nur Testprojekt).
  - `KontoEndpunkteTests.cs` (neu, 10 Tests) über den echten Webstapel; `IVersandNaht` durch eine Test-Naht ersetzt, die den Klartext-Token auffängt.
- **Dokumentation:** `datastructure.md` § 24: Schlusssatz zu den offenen Punkten auf den aktuellen Stand gezogen (KONTO-02/03/04/06 `[ENT]`, KONTO-01/05 `[OFF]`).

## 2. Endpunkte

Basis `/api/mys/v1/konto`. Die Kernregeln werden über `IKontoAblaeufe` aufgerufen, nicht im Web nachgebaut (V2). Fehler als Problem Details (`application/problem+json`).

| Methode | Pfad | Zugriff | Drosselung | Erfolg | Fehler |
|---|---|---|---|---|---|
| `POST` | `/registrierung` | Gast | 5 je Stunde | `201` mit `kontoId`, `bestaetigungId` | `400` Eingabe/Ort fehlt, `409` doppelte E-Mail, `429` |
| `POST` | `/bestaetigung` | Gast (Token) | — | `204` | `400` Token fehlt/ungültig |
| `POST` | `/anmeldung` | Gast | 10 je 5 Min. | `200` mit `kontoId`, `sitzungId`, `gueltigBis`; Cookie `mys_sitzung` | `400` Eingabe, `401` falsches Passwort/gesperrt/gelöscht, `429` |
| `POST` | `/abmeldung` | Sitzung | — | `204`; Cookie gelöscht | `401` |
| `POST` | `/abmeldung/alle` | Sitzung | — | `204`; Cookie gelöscht | `401` |
| `GET` | `/sitzungen` | Sitzung | — | `200` Liste ohne `schluessel_hash` | `401` |
| `POST` | `/passwort-reset` | Gast | 5 je Stunde | `202` ohne Token | `400` Eingabe, `429` |
| `POST` | `/passwort-reset/bestaetigen` | Gast (Token) | — | `204`; Cookie gelöscht | `400` Token/Passwort ungültig |
| `POST` | `/wohnort` | Sitzung | — | `200` mit `kontoId`, `bestaetigungId` | `400` Ort fehlt, `401` |
| `POST` | `/ortsbestaetigung` | Sitzung | — | `204` | `400` Bestätigung passt nicht zu Konto/Ort, `401` |
| `DELETE` | `/konto` | Sitzung | — | `204`; Cookie gelöscht | `401`, `404` |

**Passwort-Reset-Anforderung:** Die Antwort verrät nicht, ob die E-Mail zu einem Konto gehört; bei unbekannter, gesperrter oder gelöschter E-Mail bleibt es bei `202` ohne Versand. Der Klartext-Token wird nur an die Versandnaht gegeben und erscheint in keiner Antwort.

## 3. Sitzung (E-MYS-06)

- Nach erfolgreicher Anmeldung setzt der Dienst das Cookie `mys_sitzung` mit dem Sitzungsschlüssel: `HttpOnly`, `SameSite=Lax`, `Secure` nur in Produktion (`IHostEnvironment.IsProduction()`), `Path=/`, Ablauf = `gueltig_bis` der Sitzung („angemeldet bleiben“, M04).
- Geschützte Endpunkte lesen den Schlüssel aus dem Cookie und prüfen ihn gegen `sitzung.schluessel_hash`: Sitzung vorhanden, nicht widerrufen, nicht abgelaufen (`SitzungRegeln.IstGueltig`), Konto vorhanden und `zustand = aktiv` (`KontoRegeln.DarfAnmelden`). Sonst `401`.
- Abmelden und Abmelden aller Sitzungen löschen das Cookie; die Sitzung wird über `IKontoAblaeufe` widerrufen.
- Alle Antworten der Gruppe tragen `Cache-Control: no-store` (README § 3.9). Keine Sitzungsdaten in dauerhaftem Browserspeicher; der Klartext-Schlüssel steht nur im Cookie, nie im Antwort-Body und nie in der Datenbank.

## 4. Drosselung (E-MYS-07)

- Registriert über `AddRateLimiter`/`UseRateLimiter`; Überschreitung liefert `429` mit Problem Details und `Retry-After`.
- Policies und Vorgabewerte aus der Konfiguration (`MeetYourStreet:Drosselung:<Name>:Anzahl` und `:FensterSekunden`):
  - `anmeldung`: 10 je 5 Minuten (300 s)
  - `registrierung`: 5 je Stunde (3600 s)
  - `passwort-reset`: 5 je Stunde (3600 s)
- Partitionsschlüssel: Policy + normalisierte E-Mail aus dem JSON-Body + Absender (`RemoteIpAddress`, sonst `unbekannt`). Der Body wird dafür gepuffert und die Position zurückgesetzt, damit das Model Binding ihn danach liest.
- Kein Sperrzähler und keine neue Tabelle im Kern (KONTO-03, V1).

## 5. Zugriffsprüfung (V4)

- Jeder geschützte Endpunkt trägt den `SitzungFilter`; allein die Existenz eines Cookies ist kein Recht.
- Gesperrte oder gelöschte Konten werden bei der Anmeldung (`401`) und an geschützten Endpunkten (`401`) abgewiesen.
- Die Ortsbestätigung prüft zusätzlich, dass die Bestätigung zum angemeldeten Konto gehört, bevor der Kernablauf sie verbraucht.

## 6. Beispiele und Gegenbeispiele

- **Beispiel Registrierung/Anmeldung:** `POST /registrierung` legt Konto und E-Mail-Bestätigung an (`201`, kein Token in der Antwort); `POST /bestaetigung` verbraucht den Token (`204`); `POST /anmeldung` setzt das httpOnly-Cookie und liefert `kontoId`, `sitzungId`, `gueltigBis` ohne Schlüssel im Body.
- **Gegenbeispiel falsches Passwort:** `POST /anmeldung` mit falschem Passwort liefert `401` und kein `Set-Cookie`; es entsteht keine Sitzung.
- **Gegenbeispiel ohne Cookie:** `GET /sitzungen`, `POST /abmeldung`, `DELETE /konto` ohne Cookie liefern `401`.
- **Gegenbeispiel gesperrtes Konto:** Nach `SperrenAsync` liefert `GET /sitzungen` mit dem alten Cookie `401`; eine neue Anmeldung liefert `401`.
- **Gegenbeispiel Abmelden einer Sitzung:** Nach `POST /abmeldung` mit Cookie 1 ist Cookie 1 ungültig (`401`), Cookie 2 bleibt gültig (`200`); in der Datenbank ist genau eine Sitzung widerrufen.
- **Gegenbeispiel Abmelden aller Sitzungen:** Nach `POST /abmeldung/alle` liefern beide Cookies `401`; keine Sitzung des Kontos ist mehr offen.
- **Gegenbeispiel Drosselung:** Nach 10 Anmeldeversuchen mit derselben E-Mail liefert der 11. Versuch `429`.
- **Gegenbeispiel Löschung:** `DELETE /konto` liefert `204`; danach ist das Cookie ungültig (`401`), die Sitzungen des Kontos sind gelöscht, `konto.zustand = geloescht`, eine Anmeldung liefert `401`.
- **Gegenbeispiel Passwort-Reset:** `POST /passwort-reset` liefert `202` ohne Token; nach `POST /passwort-reset/bestaetigen` ist die alte Sitzung ungültig (`401`), das alte Passwort wird abgewiesen (`401`), das neue Passwort führt zur Anmeldung (`200`).
- **Gegenbeispiel Ortsbestätigung (Gegenbeispiel 9):** Nach Wohnortwechsel auf Ort B liefert die Bestätigung für Ort A `400`; die Bestätigung für Ort B liefert `204` und setzt `ortszugehoerigkeit_status = bestaetigt`.

## 7. Tests und Ergebnis

- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test`: **52 gesamt, 52 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (15,9 s).
- Neue Tests in `tests/Mys.Tests/KontoEndpunkteTests.cs` (10):
  - `RegistrierungUeberEndpunktUndAnmeldungSetztHttpOnlyCookie`
  - `FalschesPasswortLiefert401UndKeinCookie`
  - `OhneCookieLiefert401`
  - `GesperrtesKontoWirdAbgewiesen`
  - `AbmeldenEinerSitzungLaesstAndereGueltig`
  - `AbmeldenAlleWiderruftAlleSitzungen`
  - `DrosselungGreiftNachVorgabewerten`
  - `LoeschungEntferntSitzungUndWeistAb`
  - `PasswortResetUeberEndpunkteOhneTokenInAntwort`
  - `WohnortwechselUndOrtsbestaetigungUeberEndpunkte`
- Bestehende 42 Tests (Ortskatalog, Ortsimport, Konto Teil 1 und Teil 2) weiterhin erfolgreich.

## 8. Hinweise

- Die Prüfdatenbank `mys_test` wurde für die Tests neu aufgebaut (Tabellen gedroppt, Schema angewendet). `mys_pruef` blieb unverändert.
- Für den Testlauf wurde das Passwort der lokalen Testrolle `mys` im Container temporär gesetzt; kein Wert protokolliert.
- Der Container `mys-db` wurde nach Abschluss gestoppt.
- Keine Schemaänderung, keine Migration beim Dienststart.
- Nicht in diesem Paket: Oberfläche/Vorlagen (`uistructure.md`, statische Inhalte), echter E-Mail-Versand oder SMTP-Zugang, SignalR, RWI, Rollenliste (KONTO-01), `IKontoQuelle` (KONTO-05).
