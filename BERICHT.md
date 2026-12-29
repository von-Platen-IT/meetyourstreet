# Rückmeldung von Zoo Code

Kennung: MYS-09-03
Status: FERTIG

Geänderte Dateien:
- `tests/Mys.Tests/PwaOfflineTests.cs` (zwei neue Prüffälle `PositivlisteIstVollstaendig`, `PositivlisteHatKeineTotenEintraege`; bestehende unverändert)
- `AGENTS.md` (Satz zu `FASSUNG` unter „Abschluss je Paket“)
- `uistructure.md` (UI-12 um den Prüffall gegen den Dateibestand ergänzt)
- `BERICHT.md`
- Keine Änderung an `src/`, `sw.js` unverändert.

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-mys-db-1`, Port 5435): **394 gesamt, 393 erfolgreich, 1 fehlgeschlagen, 0 übersprungen** (7m 57s).
- Fehlschlag: `PositivlisteIstVollstaendig` — „In sw.js fehlen: icons/icon.svg“.
- Nachweis vor der Umsetzung: der neue Prüffall wurde zuerst gegen die bestehende Liste laufen gelassen und schlug mit derselben Meldung fehl (er erkennt eine unvollständige Liste).
- `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **46** (unverändert).
- Hinweis: `POSTGRES_PASSWORD` im Prüfcontainer war leer; für den Testlauf wurde das Passwort des Benutzers `mys` in der lokalen Prüf-DB `mys_test` gesetzt.

Noch nicht geprüft:
- Der Prüffall `PositivlisteIstVollstaendig` bleibt rot, bis über `icons/icon.svg` entschieden ist; die Liste wurde auftragsgemäß nicht geändert.

Blockierende Frage:
- Soll `icons/icon.svg` in die Positivliste in `src/Mys.Web/wwwroot/sw.js` aufgenommen werden (dann `FASSUNG` erhöhen, E-MYS-127)?
