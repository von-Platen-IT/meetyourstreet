# Rückmeldung von Zoo Code

Kennung: MYS-03-05
Status: FERTIG

Geänderte Dateien: `src/Mys.Data/KontoRepository.cs`, `src/Mys.Web/KontoEndpunkte.cs`, `tests/Mys.Tests/KontoEndpunkteTests.cs`, `uistructure.md`
Prüfung und Ergebnis: Fehlschlagender Test zuerst gezeigt (3 neue Tests, 3 fehlgeschlagen mit 404). Danach umgesetzt. `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler. `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test`: 55 gesamt, 55 erfolgreich, 0 fehlgeschlagen, 0 übersprungen. Neue Tests: Erfolg `204` mit getrimmtem Wert in der DB, leerer Name `400` mit unverändertem Wert, ohne Sitzung `401`.
Noch nicht geprüft: keine Geräteproben (nicht Teil dieses Pakets).
Blockierende Frage: keine.
