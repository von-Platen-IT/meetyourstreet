# Rückmeldung von Zoo Code

Kennung: MYS-08-07
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Data/Umzug/WeiterleitungRepository.cs` (lesender Zugriff `FindeNachAlterAdresseAsync`)
- `src/Mys.Web/WeiterleitungAuslieferung.cs` (neu, 301-Auslieferung nur GET/HEAD, öffentlich, Pfadbasis-beachtet)
- `src/Mys.Web/Einbau.cs` (Einhängen vor `MysOberflaeche.Verdrahte`)
- `tests/Mys.Tests/WeiterleitungAuslieferungTests.cs` (neu, 6 Prüffälle)
- `README.md` (§ 5.6 Abhilfe-Zeile auf `[ENT]`, Auslieferung durch den Dienst benannt)
- `docs/wp-09-pruefprotokoll.md` (Abschnitt WP-09c ergänzt)
- `BERICHT.md`

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test`: 387 gesamt, 387 erfolgreich, 0 fehlgeschlagen, 0 übersprungen (5m 55s).
- Neue Prüffälle: alte Adresse mit Host der alten Heimatadresse → 301, `Location` = neue Adresse; unbekannte Adresse, neue Adresse, `POST` und privates Objekt ohne Zeile → keine Umleitung; mit Pfadbasis nur innerhalb der mys-Pfadbasis.
- `docs/entscheidungen.md`: E-MYS-115 vorhanden, nicht doppelt angelegt.
- Aufräum-Blöcke: 45 Dateien mit `DROP TABLE IF EXISTS`, davon 45 mit `weiterleitung` (44 vorhandene + neue Testdatei; keine neue Tabelle).
- Umzugslauf und `--probelauf` unverändert.

Noch nicht geprüft:
- Keine offenen Punkte; die vorgewiesenen Werte wurden selbst nachgefahren.

Blockierende Frage:
- Keine.
