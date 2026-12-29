# Rückmeldung von Zoo Code

Kennung: MYS-09-05
Status: IN_ARBEIT

## Auftrag

WP-09i: Weg vom frischen Konto zum Nachbarn — offene Ortsbestätigung aus `GET /konto` liefern,
Wohnortwechsel ohne `weg` (unbekannter Weg → 400 statt 500), Registrierung legt offene
Ortsbestätigung an. Einzelheiten in `AUFTRAG.md` (Kennung MYS-09-05).

## Erwartete Nachweise

- Geänderte Dateien je Auftrag (nur die dort genannten); `db/mys-schema.sql` unverändert.
- Neue Prüffälle: Registrierung → `ortsbestaetigungId` in `GET /konto` → Bestätigung 204 → Status
  `bestaetigt`, `ortsbestaetigungId` danach `null`; Wohnortwechsel ohne `weg` → 200 und Bestätigung
  204; Wohnortwechsel mit `weg: "ortssuche"` → 400 `eingabe`.
- `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
  (Container `mys-mys-db-1`, Port 5435): Zahlen gesamt/erfolgreich/fehlgeschlagen/übersprungen.
- Tabellenzahl unverändert: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = 46.
- `grep -c "ortssuche" src/Mys.Web/wwwroot/konto.js` → 0.

Bitte am Ende ausfüllen: geänderte Dateien, Prüfzahlen, Abweichungen, offene Punkte.
