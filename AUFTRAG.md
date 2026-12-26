# Auftrag an Zoo Code

Kennung: MYS-03-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-03 · Konto, Teil 3: HTTP-Endpunkte und Anmeldung (Mys.Web; ohne Oberfläche, ohne echten E-Mail-Versand)

Rolle: Schnittstellen. Teil 1 (`MYS-03-01`) und Teil 2 (`MYS-03-02`) sind abgenommen. Teil 3 legt die HTTP-Endpunkte für die in Teil 2 gebauten Abläufe offen und führt die Sitzung als httpOnly-Cookie. Weiterhin **ohne** Oberfläche, **ohne** echten E-Mail-Versand und **ohne** Schemaänderung.

**Erlaubte Änderungen:** `src/Mys.Web/**`, `src/Mys.Api/Program.cs` (nur Verdrahtung), `tests/Mys.Tests/**` einschließlich `tests/Mys.Tests/Mys.Tests.csproj` (nur testweise Pakete/Verweise, siehe Schritt 1), `docs/konto-teil3-protokoll.md` (neu), `datastructure.md` (nur: in § 24 den Schlusssatz „Offene Punkte sind als KONTO-01 bis KONTO-06 geführt und mit `[OFF]` markiert" auf den aktuellen Stand ziehen — KONTO-02/03/04/06 stehen in § 23 auf `[ENT]`, KONTO-01/05 auf `[OFF]`). **Nicht:** Oberfläche/Vorlagen (`uistructure.md`, statische Inhalte), echter E-Mail-Versand oder SMTP-Zugang, `db/mys-schema.sql` (keine Schemaänderung, keine Migration beim Start), Rollenliste (KONTO-01), `IKontoQuelle` (KONTO-05), SignalR, RWI, `Mys.Core` (eine fehlende reine Naht vorher melden, statt sie zu erfinden).

**Bindende Entscheidungen (`docs/entscheidungen.md`):** E-MYS-06 Sitzung als httpOnly-Cookie mit dem Sitzungsschlüssel · E-MYS-07 Drosselung netzseitig über das ASP.NET-Core-Rate-Limiting je Konto. Die Kernregeln aus Teil 2 (`IKontoAblaeufe`) werden aufgerufen, nicht im Web nachgebaut (V2).

**Schritte:**
1. **Endpunkte** (Minimal-API, Basis `/api/mys/v1/konto`) für die Teil-2-Abläufe: Registrierung abschließen (`POST /registrierung`), E-Mail bestätigen (`POST /bestaetigung`), Anmelden (`POST /anmeldung`), Abmelden (`POST /abmeldung`), alle Sitzungen abmelden (`POST /abmeldung/alle`), Sitzungsliste (`GET /sitzungen`), Passwort-Reset anfordern (`POST /passwort-reset`), Passwort-Reset abschließen (`POST /passwort-reset/bestaetigen`), Wohnortwechsel (`POST /wohnort`), Ortszugehörigkeit bestätigen (`POST /ortsbestaetigung`), Konto löschen (`DELETE /konto`). Fehler mit passendem Statuscode (400 Eingabe, 401 fehlende/ungültige Sitzung, 409 doppelte E-Mail, 429 gedrosselt). Für die HTTP-Integrationstests `Microsoft.AspNetCore.Mvc.Testing` sowie einen Projektverweis auf `Mys.Api` **nur im Testprojekt** ergänzen; keine Produktionspakete.
2. **Sitzung (E-MYS-06):** Nach erfolgreicher Anmeldung setzt der Dienst ein Cookie `mys_sitzung` (`HttpOnly`, `SameSite=Lax`, `Secure` nur in Produktion) mit dem Sitzungsschlüssel. Angemeldete Endpunkte lesen den Schlüssel aus dem Cookie und prüfen ihn gegen `sitzung.schluessel_hash` (vorhanden, nicht widerrufen, nicht abgelaufen). Abmelden löscht das Cookie. „Angemeldet bleiben" über die Gültigkeitsdauer der Sitzung (M04). Private Antworten mit `Cache-Control: no-store` (README § 3.9). Keine Sitzungsdaten in dauerhaftem Browserspeicher.
3. **Drosselung (E-MYS-07):** ASP.NET-Core-Rate-Limiting über `AddRateLimiter`/`UseRateLimiter` registrieren; Fenster je normalisierter E-Mail und je Absender; Vorgabewerte aus der Konfiguration (Anmeldung 10 je 5 Min., Registrierung 5 je Stunde, Passwort-Reset-Anforderung 5 je Stunde); Überschreitung → 429. Kein Sperrzähler und keine neue Tabelle im Kern (KONTO-03, V1).
4. **Zugriffsprüfung (V4):** Jeder angemeldete Endpunkt prüft die Sitzung selbst; allein die Existenz eines Cookies ist kein Recht. Gesperrtes oder gelöschtes Konto wird bei Anmeldung und an geschützten Endpunkten abgewiesen.
5. **Tests und Gegenproben (eigene Prüfdatenbank, Container `mys-db`, Port 5435; Integrationstests über den echten Webstapel, `IVersandNaht` durch eine Test-Naht ersetzt, die den Klartext-Token auffängt):** falsches Passwort → 401 und kein Cookie; ohne Cookie → 401; gesperrtes/gelöschtes Konto → abgewiesen; Abmelden einer Sitzung lässt die andere gültig; nach `POST /abmeldung/alle` sind alle Sitzungen widerrufen; Drosselung greift nach den Vorgabewerten → 429; vollständige Registrierung/Kontoanlage über den Endpunkt; Löschung entfernt die Sitzung; der Klartext-Token erscheint in keiner Antwort.
6. **Nachweis:** `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank erfolgreich; Container danach stoppen; `docs/konto-teil3-protokoll.md` mit Datum, Vorgehen je Endpunkt, Beispiel und Gegenbeispiel sowie Testergebnis, ohne Zugangsdaten. Keine Migration beim Dienststart.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
