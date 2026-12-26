# WP-05 Teil 10 · Eigenen Beitrag bearbeiten (Text) — Protokoll

Kennung: MYS-05-10 · `PATCH /api/mys/v1/beitraege/{beitrag_id}`

## Umfang

- Nur der Text eines eigenen Beitrags wird geändert; `bearbeitet_am` und `zuletzt_geaendert_am` werden gesetzt.
- `beitrag_id`, `rwi_kennung`, `rwi_adresse` und `zustand` bleiben unverändert.
- Kein RWI-Aufruf (die Indexkarte trägt keinen Text), keine Schemaänderung, kein SignalR.
- Keine Prüfung von `KontoRegeln.DarfSchreiben` (E-MYS-40).

## Fundstellen

- [`BeitragRepository.BearbeitenAsync`](../src/Mys.Data/BeitragRepository.cs) — `UPDATE beitrag SET text, bearbeitet_am, zuletzt_geaendert_am WHERE beitrag_id AND verfasser_konto_id AND zustand NOT IN ('widerrufen','geloescht')`.
- [`BeitragAblaeufe.BearbeitenAsync`](../src/Mys.Data/BeitragAblaeufe.cs) — Eingabe, NichtGefunden (unbekannt/widerrufen/geloescht), NichtErlaubt (fremder Verfasser), idempotenter gleicher Text, Schreiben.
- [`BeitragEndpunkte.BearbeitenAsync`](../src/Mys.Web/BeitragEndpunkte.cs) — `MapPatch`, Sitzung, Statusabbildung 200/400/403/404, kein RWI-Aufruf.
- [`BeitragBearbeitenEndpunktTests`](../tests/Mys.Tests/BeitragBearbeitenEndpunktTests.cs) — 7 Tests mit echter Prüfdatenbank und zählendem RWI-Doppel.

## Abnahme (Beispiel / Gegenbeispiel)

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Erfolg | eigener veröffentlichter Beitrag, PATCH neuer Text → `200`; `text` geändert, `bearbeitet_am`/`zuletzt_geaendert_am` gesetzt, `zustand = veroeffentlicht`, `beitrag_id`/`rwi_kennung`/`rwi_adresse` unverändert | fremder Beitrag → `403`, Text unverändert |
| Wiederholung | zweiter PATCH mit gleichem Text → `200`, `bearbeitet_am` unverändert | PATCH mit anderem Text → `bearbeitet_am` neu |
| Kein RWI-Aufruf | Bearbeitung → `200`, 0 Kartenanlagen und 0 Widerrufe | Anlegen → Kartenanlage genau 1 |
| Eingabe | leerer Text und 9 Zeichen → `400` | gültiger Text (10–2.000 Zeichen) → `200` |
| Unbekannt/widerrufen | zufällige Kennung → `404`; eigener widerrufener Beitrag → `404` | eigener veröffentlichter Beitrag → `200` |
| Ohne Sitzung | kein Sitzungsnachweis → `401` | mit Sitzung → kein `401` |
| Kein Ort nötig | Konto mit entzogener Ortszugehörigkeit (`abgelehnt`) bearbeitet eigenen Beitrag → `200` | Anlegen im selben Zustand → `403` (`DarfSchreiben`) |

## Nachweis

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank: 227 gesamt, 227 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.
- Neue Tests: 7 gesamt, 7 erfolgreich.
