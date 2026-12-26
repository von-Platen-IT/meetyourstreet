# Rückmeldung von Zoo Code

Kennung: MYS-03-01
Status: FERTIG

Geänderte Dateien: `db/mys-schema.sql`; `src/Mys.Core/Mys.Core.csproj`, `EmailNormalisierer.cs`, `PasswortHasher.cs`, `TokenHasher.cs`, `KontoRegeln.cs`, `SitzungRegeln.cs`; `src/Mys.Data/KontoEintrag.cs`, `KontoRepository.cs`, `SitzungEintrag.cs`, `SitzungRepository.cs`, `BestaetigungEintrag.cs`, `BestaetigungRepository.cs`, `RolleEintrag.cs`, `RolleRepository.cs`, `KontoExternEintrag.cs`, `KontoExternRepository.cs`, `DependencyInjection.cs`; `tests/Mys.Tests/KontoTests.cs`, `OrtKatalogTests.cs`, `OrtsImportTests.cs`; `docs/konto-teil1-protokoll.md`.
Prüfung und Ergebnis: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` auf `mys_test` 30/30 erfolgreich (14 neue Konto-Tests); Schema-Gegenprobe § 14–18 ↔ SQL: 50 Spalten, 0 Abweichungen; Nebenbeobachtung Ortsimport in `mys_pruef` nachgestellt: alle Anti-Join-Abfragen 0,3–1,0 s, kein Hänger reproduzierbar, keine Import-Änderung; Container `mys-db` gestoppt.
Noch nicht geprüft: Endpunkte, Oberfläche, E-Mail-Versand, Sperre/Löschung/Wohnortwechsel (nicht Teil 1); Hänger über 25 Minuten nicht reproduziert; 352,5 s nicht sekundengenau nachgemessen.
Blockierende Frage: keine. Hinweis: Für `PasswordHasher` wurde in `Mys.Core.csproj` eine `FrameworkReference` auf `Microsoft.AspNetCore.App` ergänzt (kein neues Paket); V6 nennt Projektdateien bei der Rolle Gerüst – bitte bei der Abnahme prüfen.
