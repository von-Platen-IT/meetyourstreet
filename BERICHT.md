# Rückmeldung von Zoo Code

Kennung: MYS-05A-02
Status: FERTIG

Geänderte Dateien: `db/mys-schema.sql`, `src/Mys.Core/MeldeRegeln.cs` (neu), `src/Mys.Data/MeldungRepository.cs` (neu), `src/Mys.Data/SperreRepository.cs` (neu), `src/Mys.Data/MeldeAblaeufe.cs` (neu), `src/Mys.Data/PrivatAblaeufe.cs` (Sperrprüfung in `KontaktAblaeufe.StellenAsync`, durch E-MYS-24 gedeckt), `tests/Mys.Tests/MeldeTests.cs` (neu), `tests/Mys.Tests/*.cs` (`DROP TABLE`-Listen um `meldung`/`sperre`), `docs/melde-teil2-protokoll.md` (neu).
Prüfung und Ergebnis: `dotnet build Mys.slnx` erfolgreich (0 Warnungen, 0 Fehler); `dotnet test --solution Mys.slnx` auf `mys_test` (Container `mys-db`, Port 5435): 134 gesamt, 134 erfolgreich, 0 fehlgeschlagen, 0 übersprungen (42,3 s). Zuerst fehlschlagender Test `MeldeTests.EntscheidenSetztFelderUndVerbietetRueckweg` gezeigt, dann `MeldeRegeln` korrigiert.
Noch nicht geprüft: Endpunkt, Route, Oberfläche, SignalR, RWI-Aufruf (nicht Teil dieses Pakets); Löschfristen und Moderationsrechte bleiben offen.
Blockierende Frage: –
