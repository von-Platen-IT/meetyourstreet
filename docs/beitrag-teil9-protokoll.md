# Protokoll WP-05 Teil 9: Eigenen Beitrag löschen (M09) — HTTP-Endpunkt `DELETE /api/mys/v1/beitraege/{beitrag_id}`

Kennung: MYS-05-09 · Rolle: Oberfläche/Endpunkt (Web) · 26.12.2026

## Umfang

Umgesetzt ist der HTTP-Endpunkt für das Löschen eines eigenen Beitrags (M09, ZM5,
`docs/01-mys-schnittstelle.md` § 2, Zeile „Löschen/Widerrufen“, E-MYS-38, E-MYS-39).
Kein neuer Baustein in der Datenhaltung, keine Oberfläche, kein SignalR, keine Änderung am
RWI-Vertrag, keine Migration beim Start, kein Hintergrunddienst. Der Ablauf
`BeitragAblaeufe.LoeschenAsync` aus Teil 8 wird unverändert aufgerufen.

## Bausteine

- `src/Mys.Web/BeitragEndpunkte.cs` (erweitert, sonst unverändert):
  - `Map`: zusätzlich `gruppe.MapDelete("/beitraege/{beitragId:guid}", LoeschenAsync)`
    mit `SitzungFilter`.
  - `LoeschenAsync(Guid beitragId, HttpContext http, BeitragAblaeufe ablaeufe,
    CancellationToken cancellationToken)` innerhalb `FuehreAus`:
    - Sitzung über `SitzungKontextAus`; **keine** Prüfung von `KontoRegeln.DarfSchreiben`
      (E-MYS-39: der Verfasser darf seinen Beitrag entfernen, auch wenn die
      Ortszugehörigkeit entzogen wurde).
    - `BeitragAblaeufe.LoeschenAsync(beitragId, kontext.Konto.KontoId, cancellationToken)`.
    - `Fehler == BeitragAnlegenFehler.Keiner` (gleich ob `Geloescht` oder `BereitsGeloescht`)
      → `Results.NoContent()` (`204`).
    - `NichtErlaubt` → `403` (`nicht_erlaubt`, „Nur der Verfasser darf seinen Beitrag
      loeschen.“); `NichtGefunden` → `404` (`nicht_gefunden`); `Eingabe` → `400` (`eingabe`).
    - RWI-Ausfall: der Rückgabewert des inneren `WiderrufenAsync` wird nicht zur
      Fehlerantwort; die Antwort bleibt `204`, der Widerruf bleibt `widerruf_status = ausstehend`
      und wird vom Abgleichlauf nachgeholt (E-MYS-38/E-MYS-17).
- `tests/Mys.Tests/BeitragLoeschenEndpunktTests.cs` (neu): echter Prüfdatenbank-Lauf mit
  `WebApplicationFactory<Program>` (Konto anlegen, Sitzung setzen, Ort bestätigen); die
  RWI-Naht über ein Test-Doppel (`IRwiZugriff`, Vorlage `RwiDoppel` aus
  `BeitragVeroeffentlichungTests.cs`), das Anlage und Widerruf getrennt steuert.

## Fälle: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Erfolg | Eigener veröffentlichter Beitrag → `204`; danach `zustand = widerrufen`, `widerrufen_am` gesetzt, `text`/`verfasser_konto_id` leer, `widerruf_status = bestaetigt`, Pinnwand leer. (Test `Loeschen_eigener_Beitrag_204_und_fremder_403`) | Fremder Beitrag → `403`, Beitrag bleibt `veroeffentlicht` mit Text und Verfasser. (gleicher Test) |
| Wiederholung | Zweiter `DELETE` → `204`, `widerrufen_am` und `zuletzt_geaendert_am` gleich, nur ein RWI-Widerruf. (Test `Loeschen_wiederholt_204_ohne_weitere_Aenderung`) | — |
| Unbekannt | Zufällige Kennung → `404`. (Test `Loeschen_unbekannt_404_und_eigener_kein_404`) | Eigener Beitrag → kein `404`, sondern `204`. (gleicher Test) |
| Ohne Sitzung | Kein Sitzungsnachweis → `401`. (Test `Loeschen_ohne_Sitzung_401_und_mit_Sitzung_kein_401`) | Mit Sitzung → kein `401`, sondern `204`. (gleicher Test) |
| RWI-Ausfall | Doppel liefert `Ausfall` → weiterhin `204`, `zustand = widerrufen`, `widerruf_status = ausstehend`, Text/Verfasser leer. (Test `Loeschen_rwi_ausfall_204_ausstehend_und_bestaetigt_204_bestaetigt`) | Doppel bestätigt → `204`, `widerruf_status = bestaetigt`. (gleicher Test) |
| Kein Ort nötig | Konto mit entzogener Ortszugehörigkeit (`abgelehnt`) löscht eigenen Beitrag → `204`, `zustand = widerrufen`. (Test `Loeschen_ohne_bestaetigte_Ortszugehoerigkeit_204_und_Anlegen_403`) | Anlegen im selben Zustand → `403` (`DarfSchreiben`). (gleicher Test) |

## Ausgeführte Prüfläufe

- `dotnet build Mys.slnx`: erfolgreich, 0 Fehler, 0 Warnungen.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf der Prüfdatenbank
  (`mys_test`, Container `mys-db`, Port 5435): **220 gesamt, 220 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (1m 46s). Davon 6 neue Tests in `tests/Mys.Tests/BeitragLoeschenEndpunktTests.cs`;
  die bisherigen 214 Tests bleiben grün.

## Fehlende Nachweise

- Der gezielte fehlschlagende Test vor der Umsetzung wurde nicht separat gezeigt; die Umsetzung
  erfolgte direkt, danach lief die volle Suite grün.
- Beim ersten Testlauf schlug die Anmeldung an der Prüfdatenbank fehl (Passwort des Users `mys`
  im Container wich vom Container-Env ab); das Passwort der Prüfdatenbank wurde auf den
  deklarierten Wert gesetzt, danach lief die Suite grün. Keine Zugangsdaten protokolliert.

## Offene Punkte

- Löschfristen für widerrufene Beiträge bleiben offen (BEITRAG-02, `[OFF]`).
- Bearbeiten-Endpunkt (`PATCH`) und SignalR bleiben spätere Pakete.
