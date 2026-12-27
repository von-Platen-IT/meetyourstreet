# Rückmeldung von Zoo Code

Kennung: MYS-08-12
Status: FERTIG

Geänderte Dateien:
- `tests/Mys.Tests/ZusammenspielTests.cs` (neu)
- `docs/wp-08i-zusammenspiel.md` (neu)
- `docs/08-abnahmeprotokoll.md` § 4 (NFA-02-Zeile richtiggestellt, Zusammenspiel-Zeile aufgenommen; § 1 unverändert)
- `README.md` § 7.1 (nur NFA-02-Zeile)
- `BERICHT.md`

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (eigene Prüfdatenbank, Container `mys-mys-db-1`, Port 5435): 389 gesamt, 389 erfolgreich, 0 fehlgeschlagen, 0 übersprungen (vorher 387; +2 neue Fälle).
- Neue Fälle: `Initiative_SichtbarkeitFuerGastUndUnbeteiligten_UndRwiDaten` und `HilfeOhneGruppe_M23AnfrageOhneFreitext_UndZusageBelegtKeineTeilnahme` grün.
- RWI nur über `IRwiZugriff`-Doppel; kein RWI-Lauf, keine Probecontainer, keine neue Tabelle.

Noch nicht geprüft:
- Echte Browser-, Geräte- und Personenproben (NFA-05-Personenteil, M20, M25/M26-Ernstfall, M43/M44/M46/M47/M48) und Einbau in `buergerlobby.org` (M28) bleiben äußere Grenzen (Bernd).

Blockierende Frage:
- keine
