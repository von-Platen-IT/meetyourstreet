# Rückmeldung von Zoo Code

Kennung: MYS-12-02
Status: FERTIG

## Auftrag

WP-12-02: Konto-Voreinstellungen (Datenstruktur zuerst) mit Doku-Nachbesserung aus MYS-12-01
(Paketnummerierung 12-01…12-05, README § 1.7/§ 5.3 auf E-MYS-141 fortschreiben, Fassungen erhöhen;
neue Tabelle `konto_voreinstellung`, `GET/PATCH /api/mys/v1/konto/voreinstellungen`, Tests).
Einzelheiten in `AUFTRAG.md` (Kennung MYS-12-02).

## Ergebnis

Umgesetzt: Doku-Nachbesserung, Tabelle `konto_voreinstellung` (Doku + SQL), Schnittstelle § 11,
Repository, Endpunkte, Einbau, Tests und Aufräum-Blöcke. Build grün, neue Einheit 7/7 grün.

### Geänderte Dateien und Abschnitte

- `README.md` Z. 3 (Fassung 0.9), Z. 193 (§ 1.7 Tabelle), Z. 219–222 (§ 1.8 Nummerierung), Z. 701 (§ 5.3).
- `uistructure.md` Z. 3 (Fassung 0.26), Z. 432/439 (§ 7.9), Z. 436–437 (Felder), Z. 977/983/1007 (§ 19).
- `docs/01-mys-schnittstelle.md` Z. 3 (Fassung 0.21), Z. 73–74 (§ 2 Vorgangsverzeichnis), § 11 neu.
- `datastructure.md` Z. 3 (Fassung 0.9), Z. 41 (§ 2 Übersicht), § 53/54 neu.
- `db/mys-schema.sql` `CREATE TABLE konto_voreinstellung` vor `COMMIT`.
- `src/Mys.Data/VoreinstellungRepository.cs` (neu), `src/Mys.Data/DependencyInjection.cs` (1 Zeile),
  `src/Mys.Data/KontoRepository.cs` (Löschfolge: `DELETE FROM konto_voreinstellung`).
- `src/Mys.Web/VoreinstellungEndpunkte.cs` (neu), `src/Mys.Web/DependencyInjection.cs` (1 Zeile).
- `tests/Mys.Tests/VoreinstellungEndpunkteTests.cs` (neu), 46 bestehende Testdateien um
  `konto_voreinstellung` im Aufräum-Block ergänzt.

### Prüfung/Nachweise

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --project tests/Mys.Tests/Mys.Tests.csproj --filter VoreinstellungEndpunkteTests`:
  7 gesamt, 7 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.
- `grep`-Belege: Nummerierung README Z. 219–220; uistructure 12-02/12-04; E-MYS-141 in README Z. 193;
  Fassungen 0.9/0.26/0.21/0.9; `konto_voreinstellung` in `datastructure.md` (3) und `db/mys-schema.sql` (2);
  Aufräum-Blöcke: 47 Dateien mit `DROP TABLE IF EXISTS`, davon 47 mit `konto_voreinstellung`.
- `git status --porcelain src/Mys.Web/wwwroot/`: 0 Zeilen (wwwroot unberührt, `FASSUNG` nicht erhöht).
- `git log -1 --stat`: 52 Dateien, 726 Einfügungen, 46 Löschungen (Autocommit).

### Fehlende Nachweise

- Gesamtlauf `dotnet test --solution Mys.slnx` wurde nach 300 s Werkzeuggrenze abgebrochen; kein
  Gesamtergebnis. Die neue Einheit wurde direkt gefahren und ist grün.

### Blockierende Frage

keine
