# Rückmeldung von Zoo Code

Kennung: MYS-05C-08
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Core/TerminwahlRegeln.cs` (`KannFreigeben`)
- `src/Mys.Data/TerminwahlAblaeufe.cs` (Enum `TerminwahlAblaufFehler` um `Ausfall` erweitert)
- `src/Mys.Data/TerminwahlRepository.cs` (`FreigabeAnlegenAsync`, `FreigabeZurWahlAsync`, `FreigabeZurTerminAsync`)
- `src/Mys.Data/TerminwahlFreigabeAblaeufe.cs` (neu)
- `docs/entscheidungen.md` (E-MYS-48)
- `tests/Mys.Tests/TerminwahlFreigabeTests.cs` (neu)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-mys-db-1`, Port 5435): **277 gesamt, 277 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (2m 51s).
- Neue Tests (4): Freigabe mit Termin und `termin_freigabe`; offene Wahl/Nicht-Leitung/unbekannte Wahl/fehlende Vorschau; idempotente zweite Freigabe ohne zweite Zeile; RWI-Ausfall ohne Freigabezeile.

Noch nicht geprüft:
- Abweichung vom Auftragstext im Testaufbau: `BeitragAblaeufe` erhält `"https://mys.test"` statt `null` als Heimatadresse, weil der Terminweg sonst schon beim Permalink mit `Ausfall` abbricht. Der Erfolgsfall nutzt einen RWI-Stub, der Ausfall-Gegenfall `null`-RWI.

Blockierende Frage:
- keine
