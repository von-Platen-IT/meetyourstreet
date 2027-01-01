# Auftrag an Zoo Code

Kennung: MYS-12-31
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-31 · Fähigkeiten und Leihangebote, Teil 1: Datenstruktur und Dienst

Rolle: **eine Tabelle, ein Ablauf, ein Abfrageweg, drei Endpunkte, Aufräum-Listen, Doku, Prüfungen.** Keine Oberflächendatei (kein `sw.js`, kein HTML/JS), kein RWI-Aufruf, kein `scripts/`-Eingriff, keine Änderung an bestehenden Abfragen in `BeitragRepository`/`TerminRepository`.
Grundlage: M40 (README § 7.3, „Fähigkeiten und Leihangebote", Stufe 2, Prio S), `docs/entscheidungen.md` **E-MYS-175**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `db/mys-schema.sql` Z. 535–566: `hilfegesuch` (mit `beitrag_id uuid NOT NULL UNIQUE`) und `zusage` sind das Muster für eine strukturierte Ergänzung an einem Beitrag — der öffentliche Knoten bleibt der Beitrag (E-MYS-153).
2. `src/Mys.Web/HilfeEndpunkte.cs` Z. 46–53: Gruppe `MapGroup(Basis)` mit `no-store`-Filter und je Route `.AddEndpointFilter<SitzungFilter>()`; Z. 55–65 die Routen; Z. 75 ff. `EroeffnenAsync` mit `KontoRegeln.DarfSchreiben` → `403 nicht_bestaetigt`, danach `switch` auf den Ablaufstatus (`201` neu / `200` bestehend / `404` / `403`). Dieses Muster ist wörtlich zu übernehmen.
3. `GET /api/mys/v1/hilfegesuche` (Z. 57) ist eine Liste **mit** Sitzungspflicht — die neue Liste folgt demselben Muster.
4. `tests/Mys.Tests/HilfeEndpunktTests.cs` ist das Muster für die Prüfungen (Anlegen über den Beitragsendpunkt, Sitzungscookie, Gast `401`).

### Umsetzung
1. **`db/mys-schema.sql`** — neue Tabelle `leihangebot` direkt **nach** der Tabelle `zusage` (also nach Z. 566) und vor dem Abschnitt `termin`, im Stil der Nachbartabellen mit Kopfkommentar (`-- leihangebot: Faehigkeiten und Leihangebote (datastructure.md § 58; M40, E-MYS-175)`):
   - `leihangebot_id uuid PRIMARY KEY DEFAULT uuidv7()`
   - `beitrag_id uuid NOT NULL UNIQUE REFERENCES beitrag (beitrag_id)`
   - `anbietende_konto_id uuid NOT NULL REFERENCES konto (konto_id)`
   - `art text NOT NULL CHECK (art IN ('faehigkeit', 'leihe'))`
   - `gegenstand text NOT NULL CHECK (char_length(gegenstand) BETWEEN 3 AND 80)`
   - `stand text NOT NULL CHECK (stand IN ('angeboten', 'zurueckgezogen'))`
   - `angeboten_am timestamptz NOT NULL`
   - `zurueckgezogen_am timestamptz`
   - `CHECK (stand <> 'zurueckgezogen' OR zurueckgezogen_am IS NOT NULL)`
   - Index `ix_leihangebot_offen ON leihangebot (stand, angeboten_am DESC, leihangebot_id)`.
   **Keine** Spalte in `beitrag`, `konto` oder `ort`.
2. **`src/Mys.Data/LeihangebotRepository.cs`** (neu) — `AnlegenAsync` (INSERT, `ON CONFLICT (beitrag_id) DO NOTHING` → bestehende Zeile zurückgeben), `LesenAsync(leihangebotId)`, `ZurueckziehenAsync(leihangebotId, kontoId)` (nur eigenes, `stand='angeboten'` → `zurueckgezogen`, idempotent), `OffeneListeAsync(string? art, Guid? ortId, string? suche)`:
   - nur `stand = 'angeboten'`,
   - `art` optional (genau `faehigkeit`/`leihe`),
   - `ortId` optional: `beitrag.ort_id = @ortId` **und** `beitrag.zustand = 'veroeffentlicht'`,
   - `suche` optional (1–80 Zeichen, `gegenstand ILIKE '%' || @suche || '%'`, Parameter, kein Zeichenkettenaufbau),
   - **Ausblendung** (aktive `moderationsentscheidung` `ausblenden`) und **Sperre** (blockierter Verfasser, Sicht des aufrufenden Kontos) wie in der Pinnwand (`BeitragRepository` Z. 481/489) — ohne diese beiden Filter wäre die Liste eine Falschauskunft (Regel aus der Sichtbarkeits-Notiz, E-MYS-158),
   - Antwortzeile ohne fremde Konto-Kennung: `{ leihangebotId, beitragId, art, gegenstand, angebotenAm, anzeigename }` (Anzeigename aus `konto`, Rückfall „Unbekannt" wie bei `blockierungen`).
3. **`src/Mys.Data/LeihangebotAblaeufe.cs`** (neu) — Regeln getrennt von SQL (Muster `HilfeAblaeufe`):
   - `AnlegenAsync(beitragId, kontoId, art, gegenstand)`: Beitrag muss bestehen (`NichtGefunden`), `verfasser_konto_id = kontoId` und `zustand = 'veroeffentlicht'` (`KeinRecht`), `art` unbekannt oder `gegenstand` nach `Trim()` kürzer als 3 / länger als 80 Zeichen (`Ungueltig`) → `Erfolg` mit `Neu` (201) oder bestehender Zeile (200). Keine eigene Rechte-Erfindung: `DarfSchreiben` prüft der Endpunkt.
   - `ZurueckziehenAsync(leihangebotId, kontoId)`: `NichtGefunden` / `KeinRecht` / `Erfolg` (`BereitsZurueckgezogen` gilt als Erfolg, idempotent).
4. **`src/Mys.Web/LeihangeboteEndpunkte.cs`** (neu) — `public static class LeihangeboteEndpunkte` mit `Basis = "/api/mys/v1"` und `Map`, Muster wörtlich wie `HilfeEndpunkte` (Gruppe mit `no-store`, jede Route `SitzungFilter`):
   - `POST /beitraege/{beitragId:guid}/leihangebot` (Anfrage `{ art, gegenstand }`) → `201` / `200` mit `{ leihangebotId, beitragId, art, gegenstand, angebotenAm, anzeigename }`; `400 eingabe` („Die Art ist unbekannt." / „Der Gegenstand muss 3 bis 80 Zeichen haben."), `403 nicht_bestaetigt` bzw. `kein_recht`, `404 beitrag_nicht_gefunden`.
   - `DELETE /leihangebote/{leihangebotId:guid}` → `204` (auch wenn schon zurückgezogen), `403 kein_recht`, `404`.
   - `GET /leihangebote?art=&ort=&suche=` → `200` Liste der offenen Angebote (Felder wie oben); unbekannter `art`-Wert → `400 eingabe`; `ort` kein gültiges UUID-Format → `400` (Modellbindung genügt).
   - In `src/Mys.Web/Program.cs` neben `HilfeEndpunkte.Map(...)` eintragen (die Registrierungsstelle der übrigen `*Endpunkte.Map`-Aufrufe).
5. **Aufräum-Listen:** `leihangebot` in **alle** Aufräum-Blöcke der Prüfdateien eintragen, vor `beitrag`/`konto` (Fremdverweise zuerst). Vorher und nachher belegen: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **56** und `grep -l "leihangebot" tests/Mys.Tests/*.cs | wc -l` = **56**.
6. **`tests/Mys.Tests/LeihangebotEndpunktTests.cs`** (neu) — mindestens acht Fälle:
   (a) eigenes, veröffentlichtes Beitrag → `POST` `201`, Antwort ohne `anbietende_konto_id`;
   (b) zweiter `POST` auf denselben Beitrag → `200`, weiterhin genau eine Zeile;
   (c) Gast ohne Sitzung → `401` auf allen drei Wegen;
   (d) fremder Beitrag → `403`; unbekannter Beitrag → `404`;
   (e) `art` `"werkzeug"` → `400`; `gegenstand` `"ab"` → `400`; `gegenstand` mit 81 Zeichen → `400`;
   (f) `DELETE` durch den Anbieter → `204`, danach nicht mehr in `GET /leihangebote`; zweites `DELETE` → `204`;
   (g) `DELETE` durch ein fremdes Konto → `403`, Angebot bleibt in der Liste;
   (h) `GET /leihangebote` mit `suche=` findet nach `gegenstand`, mit `ort=` nur Angebote dieses Ortes, mit `art=leihe` nur Leihen; ein **ausgeblendeter** Beitrag und ein Beitrag eines **blockierten** Verfassers erscheinen **nicht**.
7. **Doku:**
   - `datastructure.md`: neuer Abschnitt **`## 58. Tabelle `leihangebot` — Fähigkeiten und Leihangebote (Stufe 2, E-MYS-175)`** in der Form von § 57 (Zweck, Spaltentabelle, Schlüssel/Eindeutigkeit, Herkunft, Rechte, Abgrenzung: keine Verfügbarkeitsliste, keine Anschrift, kein RWI, keine Spalte in `beitrag`).
   - `docs/01-mys-schnittstelle.md`: drei Zeilen in der Endpunkttabelle (Muster der Zeilen 92/93) — `POST /beitraege/{beitrag_id}/leihangebot`, `DELETE /leihangebote/{leihangebot_id}`, `GET /leihangebote`; je Spalte wie in den Nachbarzeilen (Recht: gültige Sitzung, `403` bei fehlender Bestätigung; `no-store`; kein RWI).
   - `uistructure.md`: an der Stelle, an der die Startseite „Regionale Neuigkeiten" beschrieben ist (A12, Umgebung Z. 1021), **eine** Zeile: „Fähigkeiten und Leihangebote (M40): Dienst gebaut mit `MYS-12-31`; Liste und Kontaktweg folgen mit `MYS-12-32`."
   - `README.md` § 1.8 (Paketliste, Zeile 237): `**12-31** Fähigkeiten und Leihangebote, Teil 1: Datenstruktur und Dienst (gebaut)` anhängen. Den Klammerzusatz bei `12-30` **nicht** anfassen (steht schon auf „(gebaut)").

### Abnahme
- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in einer eigenen, frischen Prüfdatenbank; Zusammenfassung („gesamt / fehlgeschlagen") in den Bericht, mit Rechnung von **537** auf die neue Gesamtzahl.
- Im Bericht: Zeilenangaben für Tabelle + Index, die drei Methoden des Ablaufs, die drei Routen samt Registrierung in `Program.cs`, die acht Prüffälle, die Aufräum-Zahlen (56/56) und die vier Doku-Stellen.
- Gegenproben im Bericht nennen: ohne Sitzung `401`; fremder Anbieter `403` und Angebot unverändert; zurückgezogenes Angebot nicht in der Liste; ausgeblendeter und blockierter Verfasser nicht in der Liste; `suche` ohne Treffer → leere Liste `200`; kein Feld mit fremder Konto-Kennung in irgendeiner Antwort.
- Nicht im Paket: `src/Mys.Web/wwwroot/**` (auch `sw.js` bleibt **`v24`**), bestehende Abfragen in `BeitragRepository`/`TerminRepository`, `src/Mys.Core/Rwi/**`, `scripts/`, `datastructure.md` außer § 58, `docs/entscheidungen.md`, `AUFTRAG.md`/`BERICHT.md`.
