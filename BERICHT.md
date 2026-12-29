# Rückmeldung von Zoo Code

Kennung: MYS-09-05
Status: FERTIG

## Auftrag

WP-09i: Weg vom frischen Konto zum Nachbarn — offene Ortsbestätigung aus `GET /konto` liefern,
Wohnortwechsel ohne `weg` (unbekannter Weg → 400 statt 500), Registrierung legt offene
Ortsbestätigung an. Einzelheiten in `AUFTRAG.md` (Kennung MYS-09-05).

## Ergebnis

### Geänderte Dateien

- `src/Mys.Core/KontoRegeln.cs`: `IstWeg(string? weg)` ergänzt (leer oder vier Nachweiswege).
- `src/Mys.Core/KontoAblaeufe.cs`: `KontoLesenErgebnis` um `Guid? OrtsbestaetigungId` am Ende erweitert.
- `src/Mys.Data/KontoAblaeufe.cs`: `KontoLesenAsync` liefert die offene Ortsbestätigung mit;
  `RegistrierungAbschliessenAsync` legt zusätzlich eine offene `ortszugehoerigkeit`-Bestätigung an
  (`weg` leer, Gültigkeit wie beim Wohnortwechsel); `WohnortWechselnAsync` prüft den Weg mit
  `KontoRegeln.IstWeg` und wirft bei unbekanntem Weg `ArgumentException`.
- `src/Mys.Data/BestaetigungRepository.cs`: neue Lesemethode
  `OffeneFuerKontoUndZweckAsync(Guid kontoId, string zweck, DateTimeOffset jetzt, CancellationToken)`.
- `src/Mys.Web/KontoEndpunkte.cs`: `EigenesKontoAntwort` um `ortsbestaetigungId` (nullable) erweitert;
  `WohnortAsync` antwortet bei unbekanntem Weg mit 400 `eingabe` („Unbekannter Bestaetigungsweg.").
- `src/Mys.Web/wwwroot/konto.js`: `weg: 'ortssuche'` entfernt; `kontoLaden()` übernimmt
  `ortsbestaetigungId` aus `GET /konto`, ohne einen laufenden Wechsel zu überschreiben.
- `uistructure.md`: Halbsatz zur offenen Ortsbestätigung aus `GET /konto`.
- `docs/01-mys-schnittstelle.md`: `GET /konto` um `ortsbestaetigungId` ergänzt; Zeile
  `POST /konto/wohnort` (ohne `weg`, unbekannter Weg → 400) und Hinweis bei `POST /konto/registrierung`
  (zusätzliche offene Ortsbestätigung) ergänzt.
- `datastructure.md`: Halbsatz bei `konto_bestaetigung.weg` (Wohnortwechsel und Registrierung ohne Weg).
- `tests/Mys.Tests/KontoEndpunkteTests.cs`: drei neue Prüffälle
  (`RegistrierungLiefertOffeneOrtsbestaetigungUndBestaetigungSetztStatus`,
  `WohnortwechselOhneWegLiefert200UndOffeneOrtsbestaetigung`,
  `WohnortwechselMitUnbekanntemWegLiefert400Eingabe`).
- `db/mys-schema.sql`: unverändert.

### Prüfungen

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (`mys_test`, Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt): **397 gesamt, 397 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (7m 47s). Stand vorher 394, +3 neue Prüffälle.
- `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` → **46** (unverändert).
- `grep -c "ortssuche" src/Mys.Web/wwwroot/konto.js` → **0**.

### Abweichungen

- Keine. `docs/01-mys-schnittstelle.md` enthielt keine eigene Zeile für `POST /konto/wohnort`; sie wurde
  als neue Tabellenzeile direkt nach „Ort bestätigen" ergänzt.

### Offene Punkte

- Keine.
