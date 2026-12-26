# Rückmeldung von Zoo Code

Kennung: MYS-06-01
Status: FERTIG

Geänderte Dateien:
- `src/Mys.Data/PinnwandAblaeufe.cs` (neu)
- `src/Mys.Data/DependencyInjection.cs`
- `src/Mys.Web/BeitragEndpunkte.cs`
- `docs/entscheidungen.md` (E-MYS-51)
- `docs/01-mys-schnittstelle.md` (§ 2, Zeile „Pinnwand lesen“)
- `tests/Mys.Tests/PinnwandEndpunktTests.cs` (neu)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` (Container `mys-mys-db-1`, Port 5435, Passwort vorher gesetzt): 286 gesamt, 286 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.
- Neue Tests `PinnwandEndpunktTests`: Beispiel (Gast, neueste zuerst, Anzeigename, `vor`), Ältere laden ohne Dublette/Lücke, keine Vorschau (unveröffentlicht/widerrufen), Moderation `ausblenden`, Sperre (Sitzung vs. Gast), Gegenbeispiele (`ort_id` fehlt/unparsebar, `limit=0/51`, halbes Keyset, fremder Ort leer mit `vor=null`), Abgrenzung kein SignalR/kein RWI-Aufruf.

Noch nicht geprüft:
- Keine.

Blockierende Frage:
- Keine.
