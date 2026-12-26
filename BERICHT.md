# Rückmeldung von Zoo Code

Kennung: MYS-05C-03
Status: FERTIG

Geänderte Dateien:
- `db/mys-schema.sql` — Tabelle `termin` nach §29 samt `ix_termin_ort` vor `COMMIT;`
- `datastructure.md` — §29 um den Umsetzungs-Einzeiler ergänzt (E-MYS-41)
- `docs/entscheidungen.md` — E-MYS-41 · Öffentlicher Ortskalender (M35)
- `src/Mys.Core/TerminRegeln.cs` — neu (Sichtbarkeit, Zustand, Titel, Zeitraum, Zeitzone)
- `src/Mys.Data/TerminRepository.cs` — neu (`TerminEintrag`, Anlegen, Lesen, ListeOeffentlicher, ZustandSetzen, Bearbeiten)
- `tests/Mys.Tests/TerminDatenhaltungTests.cs` — neu (7 Tests, alle Fälle der Abnahmetabelle)
- `tests/Mys.Tests/*.cs` (24 bestehende Testdateien) — Aufräum-Block um `termin` ergänzt; ohne diese Folgeänderung schlägt `CREATE TABLE termin` in jedem bestehenden Test fehl, weil das eingebettete Schema die neue Tabelle enthält

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-mys-db-1`, Port 5435): **234 gesamt, 234 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (1m 55s). Davon 7 neue Tests in `TerminDatenhaltungTests.cs`; die bisherigen 227 Tests bleiben grün.
- Für den Testlauf wurde das Passwort der lokalen Testrolle `mys` im Container temporär gesetzt; kein Wert protokolliert.

Noch nicht geprüft:
- Kein HTTP-Endpunkt, kein RWI-Aufruf, kein SignalR, keine Oberfläche (auftragsgemäß nicht Teil dieses Pakets).

Blockierende Frage:
- Keine.
