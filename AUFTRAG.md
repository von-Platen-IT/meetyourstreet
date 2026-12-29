# Auftrag an Zoo Code

Kennung: MYS-09-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09i · Weg vom frischen Konto zum Nachbarn: offene Ortsbestätigung ausliefern, kein 500 beim Wohnortwechsel

Rolle: **Nachbesserung** (Mangel aus Bernds Oberflächentest vom 29.12.2026, E-MYS-131). Der Weg
„Konto anlegen → Nachbar werden → schreiben“ ist in der Oberfläche versperrt. Drei Ursachen, alle belegt:

1. `src/Mys.Web/wwwroot/konto.js` (Zeile ~253) sendet beim Wohnortwechsel `weg: 'ortssuche'`.
   `konto_bestaetigung.weg` erlaubt per CHECK nur `buergschaft|postkarte|muendlich|email` oder leer
   (`db/mys-schema.sql` Zeile 179) → der Dienst antwortet **500**
   (`23514 … violates check constraint "konto_bestaetigung_weg_check"`, `~/mys-demo/app.log`).
2. Der Knopf „Ortszugehörigkeit bestätigen" (`konto.html` Zeile 87) ist `disabled`, weil
   `bestaetigungId` **nur** aus der Antwort des Wohnortwechsels gesetzt wird (`konto.js` Zeile 258).
   Nach einem Neuladen ist die offene Bestätigung unbekannt, obwohl sie in der Datenbank liegt.
3. Die Registrierung legt nur eine `email_bestaetigung` an (`src/Mys.Data/KontoAblaeufe.cs` Zeile ~122);
   für den in der Registrierung gewählten Ort entsteht **keine** offene `ortszugehoerigkeit`-Bestätigung.
   `KontoRegeln.DarfSchreiben` verlangt aber `ortszugehoerigkeit_status = bestaetigt`.

### Entscheidungen (Hermes, E-MYS-131)

1. Der Wohnortwechsel ist eine **Selbsterklärung ohne Nachweis**; `weg` bleibt leer (`null`) — kein neuer
   Wert in der Datenbank, keine Schemaänderung.
2. Der Dienst prüft den Weg: ein Wert, der weder leer noch einer der vier erlaubten ist, ergibt
   **400 `eingabe`**. Ein 500 aus einem Datenbank-CHECK ist kein zulässiger Umgang mit Fehleingaben.
3. `GET /api/mys/v1/konto` liefert **`ortsbestaetigungId`** (offene Ortsbestätigung des Kontos, sonst `null`).
   Die Konto-Seite ist damit nach jedem Neuladen bedienbar.
4. Die Registrierung legt zusätzlich eine offene `ortszugehoerigkeit`-Bestätigung für den gewählten Ort an
   (`weg` leer, gleiche Gültigkeit wie beim Wohnortwechsel). Die Ortswahl im Formular ist die Erklärung;
   der Knopf bestätigt sie nur.

### Ziel (kleinste erlaubte Änderung je Datei)

- `src/Mys.Core/KontoRegeln.cs`: ergänze `public static bool IstWeg(string? weg)` — `true` für `null`/leer
  und die vier vorhandenen Weg-Konstanten, sonst `false`. Sonst nichts.
- `src/Mys.Core/KontoAblaeufe.cs`:
  - `KontoLesenErgebnis` um `Guid? OrtsbestaetigungId` am **Ende** erweitern.
  - `KontoLesenAsync`: offene Ortsbestätigung des Kontos nachschlagen und mitgeben.
  - `RegistrierungAbschliessenAsync`: nach der `email_bestaetigung` **eine** weitere Bestätigung anlegen —
    `zweck = ortszugehoerigkeit`, `ortId = auftrag.OrtId`, `weg = null`, Token und Kennzeichen leer,
    Gültigkeit wie beim Wohnortwechsel (vorhandene Konstante). Rückgabewert `RegistrierungErgebnis`
    bleibt unverändert (weiter die E-Mail-Bestätigung).
- `src/Mys.Data/KontoAblaeufe.cs`: Umsetzung; in `WohnortWechselnAsync` den Weg mit `KontoRegeln.IstWeg`
  prüfen, unbekannter Weg → `ArgumentException` (der Endpunkt macht daraus 400 `eingabe`).
- `src/Mys.Data/BestaetigungRepository.cs`: **eine** neue Lesemethode
  `OffeneFuerKontoUndZweckAsync(Guid kontoId, string zweck, DateTimeOffset jetzt, CancellationToken)` —
  jüngste unverbrauchte, nicht abgelaufene Bestätigung oder `null`. Bestehende Methoden unverändert.
- `src/Mys.Web/KontoEndpunkte.cs`: `EigenesKontoAntwort` um `Guid? OrtsbestaetigungId` am Ende erweitern
  (JSON-Name `ortsbestaetigungId`); `WohnortAsync` prüft `anfrage.Weg` mit `KontoRegeln.IstWeg` und
  antwortet 400 `eingabe`, Text „Unbekannter Bestaetigungsweg.". Sonst nichts.
- `src/Mys.Web/wwwroot/konto.js`:
  - `wohnortWechseln()`: `weg: 'ortssuche'` **entfernen** (Feld weglassen, Komma beachten).
  - `kontoLaden()`: nach `this.konto = daten;` die offene Bestätigung übernehmen, ohne einen laufenden
    Wechsel zu überschreiben:
    `if (!this.bestaetigungId && daten.ortsbestaetigungId) { this.bestaetigungId = daten.ortsbestaetigungId; this.bestaetigungOrtId = daten.ort_id || ''; }`
  - `ortsbestaetigungBestaetigen()`: nach 204 wie bisher leeren und `kontoLaden()`.
- `uistructure.md` (Ansicht Konto): ein Halbsatz — die offene Ortsbestätigung kommt aus `GET /konto`
  (`ortsbestaetigungId`), der Knopf ist damit auch nach einem Neuladen bedienbar.
- `docs/01-mys-schnittstelle.md`: `GET /konto` um `ortsbestaetigungId` (nullable) ergänzen; bei
  `POST /konto/wohnort` festhalten, dass `weg` entfällt/leer bleibt und unbekannte Werte 400 ergeben; bei
  `POST /konto/registrierung` die zusätzlich angelegte offene Ortsbestätigung vermerken.
- `datastructure.md` (Teil 2, `konto_bestaetigung`, Zeile `weg`): ein Halbsatz — Wohnortwechsel und
  Registrierung legen die Ortsbestätigung **ohne** Weg an; die vier Nachweiswege bleiben unverändert.

### Prüfungen im Bericht

- Neue Prüffälle in `tests/Mys.Tests/KontoEndpunkteTests.cs` (Muster dort: `RegistriereUeberEndpunktAsync`,
  `MeldeAnAsync(geraet:)`, `MitCookie`):
  1. Registrieren → `GET /konto` liefert `ortsbestaetigungId` ≠ `null` → `POST /konto/ortsbestaetigung` mit
    dieser Id und der `ort_id` → **204**; danach `GET /konto` → `ortszugehoerigkeit_status = "bestaetigt"`
     und `ortsbestaetigungId = null`.
  2. `POST /konto/wohnort` **ohne** `weg` → **200**; die neue `ortsbestaetigungId` ist in `GET /konto`
     sichtbar, die Bestätigung → **204**.
  3. Gegenprobe: `POST /konto/wohnort` mit `weg: "ortssuche"` → **400** mit Code `eingabe` (**nicht** 500).
- `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
  (Container `mys-mys-db-1`, Port 5435, Passwort vorher per `ALTER USER mys PASSWORD …` setzen).
  Alle Prüffälle grün; Anzahl gesamt/erfolgreich/fehlgeschlagen/übersprungen nennen (Stand vorher: 394).
- Keine neue Tabelle: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` bleibt 46.
- `grep -c "ortssuche" src/Mys.Web/wwwroot/konto.js` → 0.

### Grenzen

Kein Eingriff in `~/webprojects/rwi` oder `~/webprojects/buergerlobby`; `db/mys-schema.sql` unverändert;
keine neue Bibliothek, kein neues NuGet-Paket. Blockierende Frage höchstens eine; fachliche Fragen
entscheidet Hermes, nicht Bernd.
