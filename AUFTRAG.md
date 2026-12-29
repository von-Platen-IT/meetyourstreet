# Auftrag an Zoo Code

Kennung: MYS-09-09
Freigabe: ABGESCHLOSSEN (veröffentlicht am 29.12.2026; kein Folgeauftrag)
Auto-Weiter: NEIN

## WP-09m · Zwei Befunde aus dem Stufe-1-Durchlauf beheben: Zeitpunkte mit Offset, Hilfegesuch-Antwort

Rolle: **Programmänderung, klein und gezielt.** Grundlage ist `MYS-09-08` (`docs/wp-09l-durchlauf.md`),
von Hermes geprüft und **bestanden** (eigene Prüfung: Kopfzeilen deckungsgleich, nur die erlaubten
Dateien geändert, `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx`
**404/404 grün**, 46 Aufräum-Blöcke unverändert, `FASSUNG` in `sw.js` `'v4'` unverändert).

Aus dem Durchlauf bleiben zwei Programmfehler (B1, B3). **B2 ist entschieden und wird nicht geändert**
(siehe `docs/entscheidungen.md`, E-MYS-136): Nach einer Ablehnung bleibt eine erneute Kontaktanfrage an
dasselbe Konto gesperrt, auch zu einem anderen Beitrag — das ist gewollt (Schutz vor Bedrängen,
`datastructure.md` § 715/912), die Auftragserwartung von MYS-09-08 war falsch.

### Ziel

1. **B1 — Zeitpunkte mit Zeitzonen-Offset dürfen keinen 500 erzeugen.** `POST
   /api/mys/v1/initiativen/{id}/terminwahl/vorschlaege` mit `beginn_am`/`ende_am` als
   `2027-01-10T09:00:00+01:00` antwortet heute **500** (`System.InvalidCastException`, Npgsql schreibt
   nur UTC in `timestamp with time zone`). Derselbe Fehler steckt in den Schreibwegen des Ortskalenders
   (`POST /api/mys/v1/termine`, `PATCH /api/mys/v1/termine/{id}`), weil dort dieselben
   `DateTimeOffset`-Werte aus der Anfrage unverändert in `beginn_am`/`ende_am`/`abgesagt_am` gehen.
   Erwartet: **derselbe Zeitpunkt, auf UTC normalisiert**, gespeichert und zurückgegeben (`Z`); kein
   500, kein stiller Versatz.
2. **B3 — die Antwort auf `POST /api/mys/v1/beitraege/{id}/hilfegesuch` trägt echte Zeitpunkte.**
   Heute liefert sie `eroeffnetAm` und `standGeaendertAm` als `0001-01-01T00:00:00+00:00`, obwohl das
   Hilfegesuch angelegt wurde (`src/Mys.Web/HilfeEndpunkte.cs`, `EroeffnenAsync`, zwei `default` im
   Antwortdatensatz).

### Erlaubte Änderungen

- `src/Mys.Data/Zeitpunkt.cs` (**neu**, klein): eine Stelle für die Umrechnung, z. B.
  `public static class Zeitpunkt { public static DateTimeOffset NachUtc(DateTimeOffset wert) => wert.ToUniversalTime(); public static DateTimeOffset? NachUtc(DateTimeOffset? wert) => wert?.ToUniversalTime(); }`
- `src/Mys.Data/TerminRepository.cs`: an **allen** Schreibstellen die Zeitpunkte aus dem Eintrag über
  `Zeitpunkt.NachUtc` führen — `AnlegenAsync`, `AnlegenMitTransaktionAsync` (`BeginnAm`, `EndeAm`,
  `AbgesagtAm`), `BearbeitenAsync` (`beginnAm`, `endeAm`), `ZustandSetzenAsync` (`abgesagtAm`).
  Lesezugriffe unverändert.
- `src/Mys.Data/TerminwahlRepository.cs`: in `VorschlagAnlegenAsync` `BeginnAm`/`EndeAm` über
  `Zeitpunkt.NachUtc` führen. Andere Schreibstellen (`erstellt_am`, `gestimmt_am`, `freigegeben_am`)
  nutzen bereits `DateTimeOffset.UtcNow` und bleiben.
- `src/Mys.Web/HilfeEndpunkte.cs`: in `EroeffnenAsync` den angelegten Datensatz per
  `HilfegesuchRepository.LesenAsync(ergebnis.HilfegesuchId!.Value)` lesen und über die vorhandene
  `Mappe(...)` zurückgeben; die Unterscheidung `201` neu / `200` schon vorhanden bleibt (`ergebnis.Neu`).
  Das Antwortformat (`HilfegesuchAntwort`) bleibt gleich.
- `tests/Mys.Tests/TerminwahlEndpunktTests.cs`, `tests/Mys.Tests/TerminEndpunktTests.cs`,
  `tests/Mys.Tests/HilfeEndpunktTests.cs`: **je ein bis zwei Prüffälle** (siehe Abnahme).
- `BERICHT.md`.

### Ausgeschlossen

`db/`, jede Schema- oder Migrationsänderung, neue Tabellen, `src/Mys.Web/wwwroot/` (keine Oberflächen-
datei, also **kein** `sw.js`/`FASSUNG`), `docs/` (außer `BERICHT.md`), `scripts/`, `demo.env`, RWI,
Bürgerlobby, `docs/entscheidungen.md` (führt Hermes), Änderungen an bestehenden Prüffällen außer der
notwendigen Anpassung, falls ein Fall die alten Default-Zeitpunkte festgeschrieben hat (dann im Bericht
nennen).

### Schritte

1. `Zeitpunkt.cs` anlegen; die genannten Schreibwege umstellen. **Keine** zweite Umrechnungsstelle,
   keine Prüfung im Endpunkt duplizieren.
2. `HilfegesuchAntwort` aus dem gelesenen Datensatz bauen (nicht aus `default`).
3. Prüffälle schreiben (nächster Abschnitt), dann bauen und testen.

### Abnahme (Prüffälle, je Beispiel und Gegenbeispiel)

- **Terminwahl mit Offset:** `POST /api/mys/v1/initiativen/{id}/terminwahl/vorschlaege` mit zwei
  Vorschlägen in `+01:00` → **200** (nicht 500), und der anschließende `GET
  /api/mys/v1/terminwahl/{id}` nennt denselben Zeitpunkt in UTC (`09:00+01:00` = `08:00Z`).
  Gegenbeispiel: Vorschlag mit `Z` → 200, unveränderter Zeitpunkt.
- **Termin mit Offset:** `POST /api/mys/v1/termine` mit `beginn_am`/`ende_am` in `+01:00` → **201**,
  `GET` desselben Termins (Tagesliste oder `LesenAsync`) zeigt denselben Zeitpunkt als UTC.
  Gegenbeispiel: `PATCH /api/mys/v1/termine/{id}` mit Offset → **200**, gleicher Zeitpunkt.
- **Hilfegesuch:** `POST .../hilfegesuch` → **201**, `eroeffnetAm` und `standGeaendertAm` sind **nicht**
  `0001-01-01` und stimmen mit der Zeile in `hilfegesuch` überein; zweiter Aufruf → **200** mit
  demselben `hilfegesuchId` und denselben Zeitpunkten. Gegenbeispiel: fremder Beitrag → **403**
  `kein_recht` (unverändert).
- **Bestand:** `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` mit
  eigener Prüfdatenbank (`mys-mys-db-1`, Port 5435, Passwort vorher per
  `docker exec … psql -U mys -d postgres -c "ALTER USER mys PASSWORD …"` setzen). Stand vorher:
  **404 gesamt, alle grün**; die Zahl muss um die neuen Fälle steigen und darf nicht fallen.
- Neue Tabellen: keine. `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l`
  muss **46** bleiben.
- `FASSUNG` in `src/Mys.Web/wwwroot/sw.js` unverändert `'v4'`, keine Positivlisten-Datei geändert —
  ausdrücklich im Bericht feststellen.

### Bericht

Kurzbericht mit Testzahl, den geänderten Dateien, je Befund die Fundstelle alt/neu und je Prüffall
Beispiel/Gegenbeispiel mit Status; Abweichungen einzeln; keine Passwörter, Token oder Cookie-Werte.
Bericht in `BERICHT.md`, danach Stopp.
