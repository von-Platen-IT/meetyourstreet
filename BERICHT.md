# Rückmeldung von Zoo Code

Kennung: MYS-05C-04
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Data/TerminAblaeufe.cs` (neu)
- `src/Mys.Data/TerminRepository.cs` (`LesenJeBeitragAsync`, `AnlegenMitTransaktionAsync` ergänzt)
- `src/Mys.Web/TerminEndpunkte.cs` (neu)
- `src/Mys.Web/DependencyInjection.cs` (`TerminEndpunkte.Map`)
- `docs/01-mys-schnittstelle.md` (drei Termin-Zeilen)
- `docs/entscheidungen.md` (E-MYS-42 bis E-MYS-44)
- `tests/Mys.Tests/TerminEndpunktTests.cs` (neu)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-mys-db-1`, Port 5435): **239 gesamt, 239 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**. Davon 5 neue Tests in `TerminEndpunktTests.cs`.

Noch nicht geprüft:
- RWI-Ausfall (503) ist nicht als eigener Endpunkt-Test abgedeckt; die Abnahmetabelle nennt ihn nicht.
- Die Transaktion ist nicht als Abbruchtest (Terminanlage schlägt fehl) abgedeckt.

Blockierende Frage:
- Keine.
