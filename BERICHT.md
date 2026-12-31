# Rückmeldung von Zoo Code

Kennung: MYS-10-02
Status: FERTIG

## Auftrag

WP-10b: Datenmodell und Schnittstelle — Art-Standard „nicht bestimmt", optionaler Ort, optionale Zeit
(E-MYS-139). Einzelheiten in `AUFTRAG.md` (Kennung MYS-10-02).

## Ergebnis

Umgesetzt: `art` optional mit Standard `nicht_bestimmt`; `ort` optional als `{name, lat, lon}`;
`zeitpunktAm` optional (ISO 8601, auf UTC normalisiert, Antwort mit `Z`); `PATCH` kann `art`, `ort`
und `zeitpunktAm` setzen/leeren (Feld fehlt = unverändert, `null`/leer = leeren); Antwortfelder in
Einzelbeitrag, Pinnwand und Suche.

Geänderte Dateien:
- `datastructure.md` (§ 26: `art`-Standard, `ort_nennung`, `geo_lat`, `geo_lon`, `zeitpunkt_am`)
- `db/mys-schema.sql` (Spalten, `DEFAULT 'nicht_bestimmt'`, CHECK-Regeln)
- `docs/01-mys-schnittstelle.md` (Feldnamen, Regeln, Beispiele)
- `README.md` (A4, M06, M07)
- `src/Mys.Core/BeitragRegeln.cs` (Art-Normalisierung, Prüfungen)
- `src/Mys.Data/BeitragEintrag.cs`, `BeitragRepository.cs`, `BeitragAblaeufe.cs`,
  `PinnwandAblaeufe.cs`, `BeitragVerlaufAblaeufe.cs`, `Zeitpunkt.cs`
- `src/Mys.Web/BeitragEndpunkte.cs`
- `tests/Mys.Tests/BeitragAngabenTests.cs` (neu, 8 Prüffälle)
- `tests/Mys.Tests/BeitragEndpunktTests.cs` (Prüffall „Art leer → 400" entfernt)
- `tests/Mys.Tests/BeitragTests.cs` (Spaltenliste um die vier neuen Spalten erweitert)
- `BERICHT.md`

Nachweise:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (Prüfdatenbank `mys_test`): **404 gesamt, 404 erfolgreich,
  0 fehlgeschlagen, 0 übersprungen** (6m 31s).
- Testinstanz `mys_demo`: `ALTER TABLE beitrag ...` nachgezogen; Spalten `art` (Default
  `'nicht_bestimmt'`), `ort_nennung`, `geo_lat`, `geo_lon`, `zeitpunkt_am` und CHECK-Regeln belegt.
- Gegenprobe am laufenden Dienst (Release neu gebaut, Testinstanz neu gestartet):
  `POST /beitraege` nur mit `text` → `201`, `art: "nicht_bestimmt"`; mit `ort` und
  `zeitpunktAm: "2026-12-31T18:00:00+01:00"` → `201`, Antwort `zeitpunktAm: "2026-12-31T17:00:00Z"`;
  `lat` ohne `lon` → `400` `eingabe`.
- `src/Mys.Web/wwwroot/sw.js`: `FASSUNG` weiterhin `'v5'`, keine Oberflächendatei geändert.

Blockierende Frage: keine.
