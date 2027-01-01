# Auftrag an Zoo Code

Kennung: MYS-12-26
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-26 · Blockierte Personen sehen und wieder freigeben — eigene Seite

Rolle: **eine Abfrage, eine Seite, ein Skript, ein Link im Konto, Prüffälle, Doku.** Keine neue Spalte, keine Tabelle, keine Migration, kein RWI-Aufruf, kein `scripts/`-Eingriff.
Grundlage: `src/Mys.Web/MeldeEndpunkte.cs` Z. 54–57 (nur `POST /sperren`, `DELETE /sperren/{sperreId}` — **kein** Leseweg), `AufhebenAsync` Z. 173–190 (verlangt **keine** bestätigte Ortszugehörigkeit, nur eine Sitzung); `src/Mys.Data/SperreRepository.cs` (`AnlegenAsync`, `LesenAsync`, `AktiveSperreAsync`, `IstBlockiertAsync`, `AufhebenAsync` — keine Listenabfrage); `datastructure.md` § 43 (`sperre`: `sperre_id`, `sperrer_konto_id`, `gesperrtes_konto_id`, `erstellt_am`, `gueltig_bis`, `aufgehoben_am`); `uistructure.md` § 15/A9 und § 19.10; `docs/entscheidungen.md` **E-MYS-170**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. Blockieren ist bedienbar (`beitrag.js` Z. 1140 `POST /sperren`, Z. 1199 `DELETE /sperren/<sperreId>`), aber **nur im Arbeitsspeicher derselben Seite**: die `sperreId` steht in einer Alpine-Variablen (Z. 92) und ist nach dem Neuladen weg. `grep -rin "sperr" src/Mys.Web/wwwroot/konto.html` findet nichts.
2. Es gibt **keinen** Leseweg: `grep -n "MapGet" src/Mys.Web/MeldeEndpunkte.cs` zeigt nur die drei Meldeeingang-Wege. Wer jemanden blockiert hat, kann die Blockierung nach dem Schließen der Beitragsseite nie wieder aufheben. Das ist ein Mangel an der Zusage aus M25 („Blockieren wirkt sofort …“) — eine Wirkung ohne Rückweg.
3. Muster für Seite und Skript: `kontaktanfragen.html`/`kontaktanfragen.js` (Alpine `x-data`, `fetch` mit `credentials`-Standard, Zustände lädt/leer/fehler/gefüllt, Rückweg `./`, `Mys.fehlerAus`, `Mys.zeitText`).

### Umsetzung
1. **Leseweg (Dienst):** `GET /api/mys/v1/sperren` in `src/Mys.Web/MeldeEndpunkte.cs` (Gruppe wie die übrigen Wege, `SitzungFilter`), Antwort `200` mit einer Liste `{ sperreId, anzeigename, erstelltAm }` — **nur eigene aktive** Sperren (`sperrer_konto_id = eigenes Konto` **und** `aufgehoben_am IS NULL` **und** (`gueltig_bis IS NULL` **oder** `gueltig_bis > jetzt`)), absteigend nach `erstellt_am`; `anzeigename` aus `konto` (leer, wenn nicht ermittelbar → `null`). **Keine** Konto-Kennung in der Antwort (Muster: Zusageliste), kein fremder Eintrag. **Keine** Prüfung von `KontoRegeln.DarfSchreiben` — genau wie `AufhebenAsync`: wer seinen Ort noch nicht bestätigt hat, muss seine Blockierung trotzdem sehen und lösen können. `401` ohne Sitzung. Die Abfrage liegt in `src/Mys.Data/SperreRepository.cs` (`EigeneAktiveAsync(Guid sperrerKontoId, DateTimeOffset? jetzt = null)`), der Ablauf in `src/Mys.Data/MeldeAblaeufe.cs` (`SperreAblaeufe.EigeneAsync(...)`) — nicht im Web nachbauen (V2/V4).
2. **Neue Seite** `src/Mys.Web/wwwroot/blockierungen.html`: Aufbau wie `kontaktanfragen.html` (gleicher Kopf, Rückweg `./`, `h1` „Blockierte Personen“, Alpine-Bereich `blockierungen`), drei Zustände, je Zeile `anzeigename` (leer → „Unbekannt“), `erstelltAm` in Ortszeit, ein Knopf **„Freigeben“**. Darüber der feste Satz: „Blockierte Personen können dir keine Kontaktanfragen und keine Nachrichten schicken; ihre Beiträge werden dir nicht mehr angezeigt.“ Kein Eingabefeld, kein freier Text.
3. **Neues Skript** `src/Mys.Web/wwwroot/blockierungen.js`: `Alpine.data('blockierungen', …)`; lädt `/konto` (nur für „Angemeldet als“, `401` → `./anmelden.html`) und `/sperren`; `freigeben(a)` sendet `DELETE /api/mys/v1/sperren/<sperreId>`; bei `204` die Zeile entfernen und „Freigegeben.“ melden, sonst `Mys.fehlerAus`; Zustand `leer` mit dem Satz „Du hast niemanden blockiert.“, Fehlerzustand mit „Erneut versuchen“; Knopf während des Aufrufs `disabled`.
4. **Link im Konto:** `src/Mys.Web/wwwroot/konto.html` bekommt eine Karte **„Blockierte Personen“** mit einem Satz Erklärung und dem Knopf `./blockierungen.html` (zwischen „Meine Voreinstellungen“ und „Sitzungen“). Sonst keine Änderung an der Seite.
5. **Service Worker:** `src/Mys.Web/wwwroot/sw.js` — `FASSUNG = 'v22'`, `blockierungen.js` in die `POSITIVLISTE` (alphabetisch einsortiert); `blockierungen.html` **nicht** gelistet (Ansichtsseiten bleiben draußen, E-MYS-101/102).
6. **Prüffälle** (neue Tabellen gibt es nicht, also kein neuer Aufräum-Block):
   - `tests/Mys.Tests/MeldeTests.cs`: Ablauf/Repository — zwei eigene aktive Sperren, eine selbst aufgehobene, eine fremde Sperre → nur die zwei eigenen aktiven, absteigend nach `erstellt_am`, `anzeigename` der Gegenseite; `jetzt` in der Zukunft lässt eine abgelaufene `gueltig_bis`-Sperre verschwinden.
   - `tests/Mys.Tests/MeldeEndpunktTests.cs`: `GET /api/mys/v1/sperren` mit Sitzung → `200` und nur eigene Einträge ohne Konto-Kennung; ohne Sitzung → `401`; ein Konto **ohne** bestätigte Ortszugehörigkeit → weiterhin `200` (Gegenprobe zur fehlenden `DarfSchreiben`-Prüfung); `DELETE` der gelisteten `sperreId` → `204`, danach ist die Liste leer.
   - `tests/Mys.Tests/OberflaecheTests.cs`: `blockierungen.html` wird ausgeliefert (`200`, `h1` „Blockierte Personen“), `blockierungen.js` steht in der `POSITIVLISTE` und `sw.js` trägt `v22`, `konto.html` enthält den Verweis `./blockierungen.html`.
7. **Doku:** `uistructure.md` — neuer Abschnitt § 19.11 „Blockierte Personen“ (Zweck, Zugriff, Zeilen, Zustände, Rückweg) und A6-Zeile in der Ansichtentabelle; UI-02 mit den neuen Prüfsummen und Fassung hochziehen. `docs/01-mys-schnittstelle.md` — neue Zeile „Eigene Blockierungen“ (`GET /api/mys/v1/sperren`, Antwortfelder, `401`, kein Ort-Zwang) und der Oberflächenweg `blockierungen.html` bei „Blockieren“/„Blockierung aufheben“. `datastructure.md` — § 43 um die Leseabfrage ergänzen (**keine** Schemaänderung). `README.md` § 1.8 — Paket **12-26** als gebaut eintragen.

### Abnahme
- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in einer eigenen, frischen Prüfdatenbank; die Zusammenfassung („gesamt / fehlgeschlagen“) in den Bericht.
- Im Bericht: Zeilenangaben für Endpunkt, Abfrage, Seite, Skript, Konto-Verweis, `sw.js`-Fassung; `sha256sum` der geänderten bzw. neuen Oberflächendateien; die Zahl der neuen Prüffälle und die Rechnung von der alten auf die neue Gesamtzahl.
- Nicht im Paket: Änderungen unter `src/Mys.Core/Rwi/`, an `db/mys-schema.sql`, an `scripts/`, an `docs/entscheidungen.md`, an `AUFTRAG.md`/`BERICHT.md`.
