# Auftrag an Zoo Code

Kennung: MYS-12-29
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-29 · Ungelesen am eigenen Ort, Teil 1: Datenstruktur und Dienst

Rolle: **eine Tabelle, ein Ablauf, zwei Endpunkte, Prüffälle, Doku.** Kein RWI-Aufruf, kein `scripts/`-Eingriff, **keine Oberflächendatei** (`sw.js` bleibt `v23`), keine Änderung an bestehenden Abfragen.
Grundlage: M24 (README § 7.3, „Ungelesen am Ort", Stufe 2, Prio S) und die eine benannte Ausnahme in P5 (README § 2, Zeile 264: Ungelesen-Zähler am eigenen Ort dient dem Wiederfinden, nicht dem Antreiben); `docs/entscheidungen.md` **E-MYS-173**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. Einen Lesestand gibt es heute **nur für Unterhaltungen**: `db/mys-schema.sql` Z. 435 (`gespraech_teilnehmer.zuletzt_gelesen_am timestamptz`), Zählung `src/Mys.Data/GespraechRepository.cs` Z. 193–197 (`n.gesendet_am > COALESCE(t.zuletzt_gelesen_am, '-infinity'::timestamptz)`), Fortschreibung Z. 240–245 (`GREATEST(COALESCE(zuletzt_gelesen_am, @Jetzt), @Jetzt)`), Endpunkt `src/Mys.Web/KontaktEndpunkte.cs` Z. 90–91 (`MapPost("/gespraeche/{id:guid}/gelesen", …).AddEndpointFilter<SitzungFilter>()`).
2. Für **Beiträge eines Ortes** gibt es keinen Lesestand; `BeitragRepository.PinnwandAsync` (Z. 452–459) liefert nur die Beiträge.
3. Die Sichtbarkeitsregel aus E-MYS-158 steht dreimal im SQL von `src/Mys.Data/BeitragRepository.cs`: Ausblendung Z. 481, Sperre Z. 489, Reichweite Z. 498 (Pinnwand erste Seite), Z. 527/535/544 (Keyset), Z. 605/613/622 (Suche). Ein Ungelesen-Zähler ohne diese drei Filter würde ausgeblendete und blockierte Beiträge mitzählen — das wäre eine Falschauskunft.
4. Die Ortsendpunkte hängen in `src/Mys.Web/OrteEndpunkte.cs` Z. 46–56 in einer Gruppe mit `Cache-Control: no-store`, aber **ohne** `SitzungFilter` (sie sind öffentlich).

### Umsetzung
1. **Schema** in `db/mys-schema.sql`, direkt nach `konto_voreinstellung` (Z. 680–694 als Muster), mit einem Kommentarkopf in der Form der Nachbartabellen:
   ```sql
   -- ---------------------------------------------------------------------------
   -- ort_lesestand: eigener Lesestand je Konto und Ort (M24, Stufe 2, E-MYS-173)
   -- ---------------------------------------------------------------------------
   CREATE TABLE ort_lesestand (
       konto_id            uuid NOT NULL REFERENCES konto (konto_id) ON DELETE CASCADE,
       ort_id              uuid NOT NULL REFERENCES ort (ort_id),
       zuletzt_gelesen_am  timestamptz NOT NULL,
       PRIMARY KEY (konto_id, ort_id)
   );
   ```
   Keine Spalte in `beitrag`, `konto` oder `ort`.
2. **Ablauf** als neue Datei `src/Mys.Data/OrtLesestandRepository.cs` (Muster: `GespraechRepository`, Konstruktor `MysDb db`):
   - `Task<(int Anzahl, DateTimeOffset? Seit)> UngelesenAsync(Guid kontoId, Guid ortId, CancellationToken cancellationToken = default)`:
     `Seit` = `SELECT zuletzt_gelesen_am FROM ort_lesestand WHERE konto_id = @KontoId AND ort_id = @OrtId` (kein Treffer → `null`); `Anzahl` = `SELECT count(*) FROM beitrag b WHERE b.ort_id = @OrtId AND b.zustand = 'veroeffentlicht' AND b.veroeffentlicht_am > COALESCE(@Seit, '-infinity'::timestamptz)` **zuzüglich der drei Filter** aus Z. 481/489/498 mit `@LeserKontoId = kontoId` (Ausblendung über `moderationsentscheidung`/`meldung`, Sperre, Reichweite `b.kreis = 'nachbarschaft' OR konto.ort_id IS NULL OR konto.ort_id = b.ort_id`). Kommentarzeile mit Verweis auf E-MYS-158.
   - `Task<bool> AlsGelesenAsync(Guid kontoId, Guid ortId, DateTimeOffset jetzt, CancellationToken cancellationToken = default)`: `INSERT INTO ort_lesestand (konto_id, ort_id, zuletzt_gelesen_am) VALUES (@KontoId, @OrtId, @Jetzt) ON CONFLICT (konto_id, ort_id) DO UPDATE SET zuletzt_gelesen_am = GREATEST(ort_lesestand.zuletzt_gelesen_am, EXCLUDED.zuletzt_gelesen_am)`; Rückgabe `true`, wenn der Ort existiert (vorher `SELECT 1 FROM ort WHERE ort_id = @OrtId`), sonst `false`.
3. **Endpunkte** in `src/Mys.Web/OrteEndpunkte.cs`, beide **mit** `.AddEndpointFilter<SitzungFilter>()` (Muster Z. 90–91 der `KontaktEndpunkte`):
   - `GET /api/mys/v1/orte/{ortId:guid}/ungelesen` → `200` `{ "anzahl": <int>, "seit": "<Zeitpunkt>" | null }`; `401` ohne Sitzung (Filter); `404` (`ProblemHelfer.Fehler(http, 404, "nicht_gefunden", "Nicht gefunden", "Der Ort ist unbekannt.")`), wenn der Ort fehlt. **Keine** fremde Konto- oder Verfasserkennung in der Antwort (M24: keine Lesebestätigung für andere).
   - `POST /api/mys/v1/orte/{ortId:guid}/gelesen` → `204`; `401` ohne Sitzung; `404` unbekannter Ort; wiederholter Aufruf idempotent (204) und setzt den Stand **nie zurück**.
   Der bestehende `no-store`-Filter der Gruppe bleibt unverändert; die beiden öffentlichen Endpunkte (Z. 55–56) bleiben ohne Sitzungspflicht.
4. **Prüffälle** in neuer Datei `tests/Mys.Tests/UngelesenOrtEndpunktTests.cs` (Muster für Sitzung und Registrierung: `tests/Mys.Tests/PinnwandEndpunktTests.cs`):
   - (a) Konto mit Heimatort A, zwei veröffentlichte Beiträge in A → `GET …/ungelesen` = 2; `POST …/gelesen` → 204; erneut `GET` = 0.
   - (b) danach ein neuer Beitrag in A → `GET` = 1.
   - (c) Gast (keine Sitzung) → `401` auf beiden Wegen.
   - (d) fremder Ort B mit einem `heimatort`- und einem `nachbarschaft`-Beitrag, Konto aus A → `GET …/ungelesen?ort=B` = 1 (nur `nachbarschaft`, E-MYS-158); Konto aus B sieht 2.
   - (e) ein ausgeblendeter Beitrag (Moderation) und ein Beitrag eines blockierten Verfassers werden **nicht** gezählt.
   - (f) `POST …/gelesen` zweimal hintereinander → beide `204`, `zuletzt_gelesen_am` bleibt der größere Wert (GREATEST).
   - (g) `GET …/ungelesen` mit unbekannter `ortId` → `404`.
5. **Aufräum-Blöcke:** `ort_lesestand` in **jede** der 55 Prüfdateien mit `DROP TABLE IF EXISTS`-Liste aufnehmen (`grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` muss 55 ergeben). Einfügen im ersten Abschnitt neben `konto_voreinstellung` (also **vor** `konto` und `ort`, sonst scheitert das `DROP … CASCADE` an den Fremdverweisen). Danach mit `grep -l "ort_lesestand" tests/Mys.Tests/*.cs | wc -l` gegenprüfen.
6. **Doku:**
   - `docs/01-mys-schnittstelle.md`: zwei neue Zeilen im Ortsabschnitt (bei `GET /api/mys/v1/orte` und `…/{ort_id}/nachbarn`): `GET /api/mys/v1/orte/{ort_id}/ungelesen` (Sitzung Pflicht, `200 {anzahl, seit}`, `401`, `404`, `no-store`, kein RWI) und `POST /api/mys/v1/orte/{ort_id}/gelesen` (`204`, idempotent, `401`, `404`).
   - `datastructure.md`: neuer Abschnitt **§ 56 „ort_lesestand — eigener Lesestand je Ort"** mit Spalten, Schlüssel, Herkunft (`POST …/gelesen` setzt `GREATEST`), Zählregel (veröffentlichte Beiträge nach `zuletzt_gelesen_am` **mit** Ausblendung, Sperre und Reichweite E-MYS-158), und dem Satz, dass der Lesestand nur dem lesenden Konto dient und nie einem anderen gezeigt wird.
   - `uistructure.md`: bei A12 (§ 19) ein Absatz „Ungelesen am Ort": Quelle ist `GET /api/mys/v1/orte/{ort_id}/ungelesen`, Anzeige folgt in `MYS-12-30`; kein Zähler für andere, kein „zuletzt online".
   - `README.md` § 1.8 (Paketliste): **12-29** als gebaut eintragen, „Anzeige folgt mit 12-30".
   - `docs/01-mys-schnittstelle.md` Z. 29 (Zeile **Bearbeiten**) trägt aus 12-27/12-28 einen doppelten Klammerzusatz: „(Feld fehlt = unverändert, `null`/ungültig → `400`; bei einer Antwort ist `kreis` nicht änderbar → `400`) (Feld fehlt = unverändert, `null`/leer = leeren; `art` leer → `nicht_bestimmt`)" — die beiden Zusätze einmalig zu **einem** zusammenführen (Inhalt beider bleibt erhalten), reine Redaktion.
   - `UI-02` bleibt unverändert.

### Abnahme
- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in einer eigenen, frischen Prüfdatenbank; Zusammenfassung („gesamt / fehlgeschlagen") in den Bericht, mit Rechnung von 531 auf die neue Gesamtzahl.
- Im Bericht: Zeilenangaben für Tabelle, beide Ablaufmethoden, beide Endpunkte, jeden Prüffall, die Zahl der Prüfdateien mit `ort_lesestand` (55) und die vier Doku-Stellen.
- Nicht im Paket: `src/Mys.Web/wwwroot/**` (`sw.js` bleibt `v23`), `src/Mys.Core/Rwi/**`, `scripts/`, `docs/entscheidungen.md`, `AUFTRAG.md`/`BERICHT.md`, Änderungen an den vorhandenen Abfragen in `BeitragRepository`/`TerminRepository`.
