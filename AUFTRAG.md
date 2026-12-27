# Auftrag an Zoo Code

Kennung: MYS-07-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-07 · Paketierung und echte Verbraucherprobe (M28)

Rolle: Gerüst/Paket. WP-06e ist abgenommen (`MYS-06-37`). Dieser Auftrag hat **zwei Teile**; beides gehört zum selben Paket.

**Freigabe für die Kopie erteilt (Federführung Hermes, E-MYS-105):** Die Verbraucherprobe läuft in einer **Kopie** von `~/webprojects/buergerlobby` unter `~/mys-verbraucherprobe/buergerlobby`. Das **Original** `~/webprojects/buergerlobby` einschließlich seiner Datenbank (`buergerlobby-db-1`), Container und Dateien wird **nicht** angefasst und nicht konfiguriert. Keine Produktionsdaten kopieren.

### Teil A – Pakete erzeugen

1. `dotnet pack Mys.slnx -c Release` (Version aus `Directory.Build.props`, `PackageLicenseExpression=MIT` prüfen). Erwartet: `artifacts/ItKuemmerer.MeetYourStreet.{Core,Data,Web}.0.1.0.nupkg` (plus `.snupkg`).
2. Paketinhalt stichprobenartig prüfen: `Mys.Web` enthält die statischen Inhalte (`wwwroot/` mit Seiten, Skripten, `lib/`), `Mys.Data` keine Testdateien, keine Zugangsdaten, keine Betreiber-Domain, kein `bin/obj`-Ballast, keine `appsettings` mit Geheimnissen.
3. Falls für den Einbau nötig: kleine Lücken in `src/Mys.Web` (z. B. `AddMeetYourStreet`/`MapMeetYourStreet`-Fassade oder Doku der Konfigurationsschlüssel in `docs/01-mys-schnittstelle.md`) ergänzen — nur was der Wirt wirklich braucht, kein Umbau.

### Teil B – Verbraucherprobe in der Kopie

4. Kopie anlegen (`cp -a`, ohne `bin/obj`), in der Kopie `nuget.config` mit lokaler Quelle auf `~/webprojects/mys/artifacts` ergänzen und das Paket `ItKuemmerer.MeetYourStreet.Web` 0.1.0 referenzieren (zieht Data und Core transitiv).
5. In der Kopie verdrahten: `AddMeetYourStreet(configuration)` und `MapMeetYourStreet(...)` gemäß der von mys vorgesehenen Fassade; Konfiguration im Abschnitt `MeetYourStreet:` (Heimatadresse z. B. `https://mys.test`, `Pfadbasis` = `/verein/mys`, eigene mys-Datenbank, **keine** `RwiAdresse` — RWI-Ausfall ist der erwartete Zustand). Die mys-Datenbank ist eine **eigene** frische Datenbank (z. B. `mys_probe` im mys-Container), Schema aus `db/mys-schema.sql`.
6. Die Kopie braucht eine eigene Bürgerlobby-Datenbank: **neuer** Container `mys-probe-bl-db` (postgres:17, eigener Port, eigener Name), Migrationen der Kopie laufen beim Start (`MigrateAsync`). Eigene Ports (z. B. 5080) und eigene Container-Namen mit Präfix `mys-probe-`; Original-Container bleiben unberührt. Eigene Container danach stoppen.
7. Nachweis mit echtem HTTP gegen die laufende Kopie: Startseite der Bürgerlobby unter `/` = 200 und unverändert; mys-Oberfläche unter `/verein/mys/` = 200; `/api/mys/v1/meta` = 200; mys-Manifest und mys-Service-Worker liegen **unter** `/verein/mys/`; die Wirts-Registrierung/Anmeldung funktioniert weiter (Seite 200, kein Route-Konflikt); kein mys-Pfad auf `/`. Prüfen, dass die Kopie auch **ohne** mys-Konfiguration weiter startet (Rückbaubarkeit) — oder dies als Befund dokumentieren.
8. **Original unberührt nachweisen:** `git -C ~/webprojects/buergerlobby status --short` ist leer, `git -C ~/webprojects/buergerlobby log -1` unverändert.

### Abnahme

- `docs/wp-07-verbraucherprobe.md`: was genau in der Kopie geändert wurde (Dateien, Zeilen), Paketfassung, HTTP-Proben mit Statuscodes, Container/Ports, wie der Wirt später in Produktion einbaut (Kurzrezept), offene Punkte.
- `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` bleiben grün (eigene Prüf-DB).
- Keine Geheimnisse, keine echten Daten im Repo; `artifacts/` bleibt gitignored.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
