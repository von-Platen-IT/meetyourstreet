# Auftrag an Zoo Code

Kennung: MYS-05-09
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 9: Eigenen Beitrag löschen (M09) — HTTP-Endpunkt `DELETE /api/mys/v1/beitraege/{beitrag_id}`

Rolle: Oberfläche/Endpunkt (Web). WP-05 Teil 1–8 sind abgenommen (sichern, indexieren, veröffentlichen,
widerrufen, Abgleichlauf, Aushang anlegen, Antworten, Löschfolge in der Datenhaltung). Dieses Paket
schließt den Vorgang „Eigenen Beitrag löschen“ **nach außen** ab: den HTTP-Endpunkt
`DELETE /api/mys/v1/beitraege/{beitrag_id}` (meldet `204`, nur der Verfasser; wiederholtes Löschen ist
idempotent; Fehler `401`, `403`, `404`). **Kein** neuer Baustein in der Datenhaltung — der Ablauf
`BeitragAblaeufe.LoeschenAsync` aus Teil 8 wird unverändert aufgerufen. Keine Oberfläche, kein SignalR,
keine Änderung am RWI-Vertrag, keine Migration beim Start.

**Vorab — Schritt 0:** `docs/01-mys-schnittstelle.md` § 2, Zeile „Löschen/Widerrufen“ (bestätigt,
E-MYS-38): `DELETE /api/mys/v1/beitraege/{beitrag_id}`, Aufrufer **Verfasser**, Erfolg **`204`**,
Fehler **`401`, `403`, `404`**, wiederholtes Löschen idempotent, „bei RWI-Ausfall lokal sofort
ausgeblendet, Widerruf nachgeholt“, sofort aus der Pinnwand; `README.md` M09 und ZM5; `datastructure.md`
§ 26 (Löschfolge); `docs/entscheidungen.md` E-MYS-38 (Teil 8, Löschfolge/`anlege_schutz`) und
**E-MYS-39** (dieses Paket: Recht und Ausfallverhalten des Endpunkts). Bestehende Bausteine bleiben
unverändert: `BeitragAblaeufe.LoeschenAsync(Guid, Guid, CancellationToken)` (Teil 8), `SitzungFilter`,
`ProblemHelfer.Fehler`, `FuehreAus`, `SitzungKontextAus`, `BeitragRepository.LesenAsync`. Es wird
**kein** neuer Ablauf, kein neues Feld und kein zweiter Löschweg erfunden.

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Web/BeitragEndpunkte.cs` — **erweitern** (sonst unverändert): in `Map` zusätzlich
  `gruppe.MapDelete("/beitraege/{beitragId:guid}", LoeschenAsync).AddEndpointFilter<SitzungFilter>();`
  und der Handler `LoeschenAsync(Guid beitragId, HttpContext http, BeitragAblaeufe ablaeufe,
  CancellationToken cancellationToken)` innerhalb `FuehreAus`:
  - Sitzung lesen (`SitzungKontextAus`); **keine** Prüfung von `KontoRegeln.DarfSchreiben`
    (E-MYS-39: der Verfasser darf seinen Beitrag entfernen, auch wenn die Ortszugehörigkeit
    entzogen wurde).
  - `BeitragAblaeufe.LoeschenAsync(beitragId, kontext.Konto.KontoId, cancellationToken)` aufrufen.
  - `Fehler == BeitragAnlegenFehler.Keiner` (gleich ob `Geloescht` oder `BereitsGeloescht`) →
    `Results.NoContent()` (`204`).
  - `BeitragAnlegenFehler.NichtErlaubt` → `ProblemHelfer.Fehler(http, 403, "nicht_erlaubt",
    "Nicht erlaubt", "Nur der Verfasser darf seinen Beitrag löschen.")`;
    `BeitragAnlegenFehler.NichtGefunden` → `404` (`"nicht_gefunden"`, `"Nicht gefunden"`);
    `BeitragAnlegenFehler.Eingabe` → `400` (`"eingabe"`, `"Ungueltige Eingabe"`).
  - **RWI-Ausfall:** `LoeschenAsync` liefert weiterhin `Keiner`; der Rückgabewert des inneren
    `WiderrufenAsync` wird **nicht** zur Fehlerantwort. Die Antwort bleibt `204`; der Widerruf bleibt
    `widerruf_status = ausstehend` und wird vom Abgleichlauf nachgeholt (E-MYS-38/E-MYS-17).
- `tests/Mys.Tests/BeitragLoeschenEndpunktTests.cs` — **neu**, echter Prüfdatenbank-Lauf mit
  `WebApplicationFactory<Program>` wie `BeitragEndpunktTests.cs` (Konto anlegen, Sitzung setzen,
  Ort bestätigen); die RWI-Naht über das Test-Doppel (`IRwiZugriff`, Vorlage `RwiDoppel` aus
  `BeitragVeroeffentlichungTests.cs`). Vorlage `BeitragEndpunktTests.cs` nur lesen.
- `docs/beitrag-teil9-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit
  Zahlen, Fundstellen (Datei, Methode), keine Zugangsdaten.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Erfolg | eigener veröffentlichter Beitrag → `204`; danach `zustand = widerrufen`, Text/Verfasser leer, nicht mehr auf der Pinnwand | fremder Beitrag → `403`, unverändert |
| Wiederholung | zweiter `DELETE` → `204`, keine weitere Änderung (`widerrufen_am` gleich) | — |
| Unbekannt | zufällige Kennung → `404` | eigener Beitrag → kein `404` |
| Ohne Sitzung | kein Sitzungsnachweis → `401` | mit Sitzung → kein `401` |
| RWI-Ausfall | Doppel liefert `Ausfall` → weiterhin `204`, `widerruf_status = ausstehend` | Doppel bestätigt → `204`, `widerruf_status = bestaetigt` |
| Kein Ort nötig | Konto ohne (oder entzogene) bestätigte Ortszugehörigkeit löscht eigenen Beitrag → `204` | Anlegen im selben Zustand → `403` (`DarfSchreiben`) |

**Ausgeschlossen:** keine Änderung an `src/Mys.Data` (`LoeschenAsync`, `anlege_schutz`, Schema bleiben
wie Teil 8), `src/Mys.Core` (nur lesen), `src/Mys.Api`, `db/mys-schema.sql`, `README.md`,
`datastructure.md`, `uistructure.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`,
`docs/entscheidungen.md`, `docs/beitrag-teil1..8-protokoll.md` (die alten); kein Bearbeiten-Endpunkt;
kein SignalR; kein Hintergrunddienst/Timer; keine Migration beim Start; keine Löschfristen erfinden
(BEITRAG-02 bleibt `[OFF]`); keine Änderung am RWI-Vertrag.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank. Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-05-09**,
danach Stopp.
