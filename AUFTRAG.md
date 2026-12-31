# Auftrag an Zoo Code

Kennung: MYS-12-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-04 · Start „Für dich" mit Lesestand (Datenstruktur zuerst, dann Endpunkt, dann Startseite)

Rolle: **Datenstruktur, Dienst, Oberfläche, Oberflächentests, Doku.** Grundlage: **E-MYS-144** (drei
Grundsätze der Stufe 2), **E-MYS-146** (Paketnummerierung), **E-MYS-148** (Zuschnitt dieses Pakets,
Lesestand als Spalte, eigener Schreibweg), **E-MYS-141** (RWI führt Beziehungen, keine Inhalte).
**Kein Eingriff in den RWI, kein neuer Vorgang im RWI, kein neues Paket, keine Änderung an
`tests/Mys.Tests`-Aufräum-Blöcken (keine neue Tabelle).** Keine Rückfrage an den Betreiber;
fachliche Zweifel selbst entscheiden und im Bericht mit `[ENT]` begründen.

**Nicht in diesem Paket:** die Wortwahl der Oberfläche („Aushang" → „Beitrag", Paket 12-05), der
Verlauf mit inline-Antworten und Tagestrennern (Paket 12-07), jede RWI-Anbindung (12-06). Neue Texte,
die du in diesem Paket schreibst, benutzen trotzdem schon „Beitrag"/„Nachricht"/„Unterhaltung"
(README § 1.8).

### 0. Doku zuerst (vor dem Code, in dieser Reihenfolge)

1. **`datastructure.md` § 38** (Tabellen `gespraech`/`gespraech_teilnehmer`, Z. 702 ff.): neue Spalte
   **`zuletzt_gelesen_am`** in `gespraech_teilnehmer` — Zeitpunkt, **leer erlaubt** („leer = noch
   nichts gelesen"), Bedeutung „Zeitpunkt, bis zu dem der Teilnehmer die Nachrichten dieses Gesprächs
   gelesen hat; gesetzt beim Öffnen des Gesprächs, nie zurückgesetzt". Zeile in die Spaltenliste
   (Z. 715 ff.) aufnehmen, den Zweck-Satz ergänzen. In **§ 45** (Suchwege) eine Zeile **„Ungelesene
   Nachrichten je Gespräch"** mit dem neuen Index `ix_nachricht_gespraech_gesendet`. Fassung
   **0.9 → 0.10**, Stand `31.12.2026`.
2. **`docs/01-mys-schnittstelle.md` § 2** (Vorgangstabelle): die Zeile **Eigene Gespräche**
   (`GET /api/mys/v1/gespraeche`) fortschreiben — die Antwort trägt zusätzlich `ungelesen` (Ganzzahl),
   `letzteNachricht` (Text, auf 140 Zeichen gekürzt, `null` wenn die letzte Nachricht gelöscht ist oder
   es keine gibt), `letzteNachrichtAm` (Zeitpunkt, `null` möglich) und `titel` (bei Einzelgespräch
   Anzeigename der Gegenseite, bei Gruppenraum Titel der Initiative). **Neue Zeile** direkt darunter:
   **Lesestand setzen** | `POST /api/mys/v1/gespraeche/{id}/gelesen` | Teilnehmer | aktiver Teilnehmer |
   — | `204`, kein Inhalt | wiederholtes Setzen idempotent | `401`, `403`, `404` | nur aktive
   Teilnehmer; bekannter Verweis öffnet kein fremdes Gespräch | `inbox`. Fassung **0.21 → 0.22**.
3. **`uistructure.md` § 19** (A12 „Für dich", Z. 975 ff.): Abschnitt bleibt in der Sache stehen; in
   **§ 19.5 Datenbindungen** die Bindung auf die vorhandenen Wege ziehen — Block 1 liest
   `GET /api/mys/v1/gespraeche` (Feld `ungelesen`), Zeilen nur mit `ungelesen > 0`, Klick öffnet
   `./gespraeche.html?gespraech=<id>` und setzt beim Öffnen `POST …/gelesen`; Block 2 nutzt die
   bestehenden Beitragswege. Überschrift bleibt `[VOR]`, solange nicht umgesetzt — **nach** der
   Umsetzung `[ENT]` mit dem Satz „Umgesetzt in `MYS-12-04`." Fassung **0.27 → 0.28**.
4. **`README.md` § 1.8** (Z. 218–222): Nummerierung fortschreiben auf **12-04** Start „Für dich" mit
   Benachrichtigungs-Reihenfolge, **12-05** Wortwahl der Oberfläche („Aushang" → „Beitrag"), **12-06**
   RWI-Anbindung Stufe 2, **12-07** Verlauf mit inline-Antworten und Tagestrennern. Fassung
   **0.9 → 0.10**.

Jede Änderung im Bericht mit Abschnitt und Zeile nennen; `[ENT]`/`[VOR]` setzen, wo es hingehört.

### 1. Datenstruktur `db/mys-schema.sql`

- `gespraech_teilnehmer`: Spalte **`zuletzt_gelesen_am timestamptz`** (ohne NOT NULL, ohne Vorgabe).
- Neuer Index mit Kommentarzeile „Suchweg: Ungelesen je Gespräch (datastructure.md § 45)":
  `CREATE INDEX ix_nachricht_gespraech_gesendet ON nachricht (gespraech_id, gesendet_am);`
- **Keine neue Tabelle.** Beleg im Bericht: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l`
  bleibt **47**. Das Schema wird als eingebettete Ressource aus `db/mys-schema.sql` gelesen
  (`Mys.Tests.csproj` Z. 36) — keine zweite Kopie anlegen.

### 2. Datenzugriff `src/Mys.Data/GespraechRepository.cs`

- `GespraechUebersichtEintrag` um vier Felder erweitern: `Ungelesen` (int), `LetzteNachricht`
  (string?), `LetzteNachrichtAm` (DateTimeOffset?), `Titel` (string?); `LetzteSequenz` und das
  vorhandene `gegenueber` bleiben unverändert.
- `EigeneAktiveAsync(Guid kontoId)` liefert die vier Felder mit:
  - Lesestand des Kontos aus der **aktiven** Teilnahmezeile (`gueltig_bis IS NULL`),
  - `Ungelesen`: Anzahl Nachrichten mit `zustand <> 'geloescht'` **und**
    `absender_konto_id <> kontoId` **und** `gesendet_am > coalesce(zuletzt_gelesen_am, '-infinity')`,
  - `LetzteNachricht`: Text der jüngsten Nachricht (`zustand <> 'geloescht'`), auf **140 Zeichen**
    gekürzt, Kürzung mit `…`; `null`, wenn es keine solche Nachricht gibt,
  - `LetzteNachrichtAm`: `gesendet_am` der jüngsten Nachricht überhaupt (auch einer gelöschten),
    `null`, wenn keine existiert,
  - `Titel`: Einzelgespräch → Anzeigename der Gegenseite (derselbe Wert wie `gegenueber`),
    Gruppenraum → Titel der Initiative; lässt sich der Name nicht ermitteln, `null`
    (die Oberfläche zeigt dann „Unbekannt").
- Neue Methode **`GelesenMarkierenAsync(Guid gespraechId, Guid kontoId, DateTimeOffset jetzt)`** →
  `bool`: setzt `zuletzt_gelesen_am = jetzt` auf der aktiven Teilnahmezeile; `false`, wenn das Konto
  keine aktive Teilnahme hat (unbekannte Kennung und fremdes Gespräch verhalten sich gleich — kein
  Leck). Eine schon gesetzte Zeit darf **nicht** zurückfallen (nur vorwärts schreiben).
- **Keine Fachlogik im Browser:** die Zählung entsteht ausschließlich hier. Alle Abfragen mit
  Parametern (kein zusammengebautes SQL), `CancellationToken` durchreichen.

### 3. Dienst `src/Mys.Web/KontaktEndpunkte.cs`

- Neue Route **`POST /api/mys/v1/gespraeche/{id:guid}/gelesen`** mit `SitzungFilter`: Antwort `204`
  ohne Inhalt; `403` wie bei den Nachbarwegen („nicht bestaetigt"), wenn
  `KontoRegeln.DarfSchreiben` nicht gilt; `404`, wenn `GelesenMarkierenAsync` `false` liefert.
  Kein SignalR-Hinweis (Lesen ist still).
- `GET /api/mys/v1/gespraeche` (`EigeneGespraecheAsync`) um die vier Felder erweitern. Die bestehende
  Schleife „je Gespräch Gegenseite laden" darf bleiben, aber **nicht** durch eine Abfrage je
  Nachricht wachsen (Zählung in einer Abfrage je Gespräch).
- Einzelgespräche weiter über `kontaktanfrage`, Gruppenräume über `initiative` auflösen; Rechte
  unverändert bei jedem Zugriff prüfen (V4).

### 4. Startseite `src/Mys.Web/wwwroot/index.html` und `app.js`

- **Kopf und Fuß:** „Meine Nachbarschaft" → **„Für dich"** (`<title>`, Überschrift, Fußzeile,
  `apple-mobile-web-app-title`). Das Reiterband bleibt, der aktive Eintrag heißt „Für dich".
- **Block 1 „Nachrichten" (nur mit Sitzung):** `GET /api/mys/v1/gespraeche` laden; **nur** Zeilen mit
  `ungelesen > 0` zeigen. Je Zeile: `titel || 'Unbekannt'`, Vorschau `letzteNachricht` (einzeilig,
  Rest per CSS abgeschnitten), Zähler als Abzeichen (`ungelesen`), Zeit aus `letzteNachrichtAm`
  (bestehender `zeitText`-Helfer). Klick führt auf
  `./gespraeche.html?gespraech=<gespraechId>`. Leer: „Noch keine Nachrichten".
- **Gäste (keine Sitzung):** Block 1 nicht anzeigen; stattdessen ein ruhiger Satz „Melde dich an, um
  Nachrichten zu sehen." mit Verweis auf `./anmelden.html`. **Kein** Aufruf von `/gespraeche` ohne
  Sitzung.
- **Block 2 „Regionale Neuigkeiten":** die heutige Beitragsliste samt Filter, Suche, „Ältere laden",
  Zuständen und Fehlerhinweisen **unverändert** übernehmen, nur die Block-Überschrift ergänzen.
- **Feste Reihenfolge:** Block 1 immer **über** Block 2, auch am Rechner (einspaltig, kein
  Grid-Umbau, kein Ranking, keine Empfehlungen, keine Auswahl „was zuerst").
- **Ausfalltrennung:** Scheitert `/gespraeche` (Netz, `401`, `500`), zeigt Block 1 „Nachrichten
  konnten nicht geladen werden." und Block 2 bleibt vollständig nutzbar; umgekehrt darf ein Fehler
  der Beiträge den Nachrichtenblock nicht leeren. Der RWI-Ausfallhinweis bleibt wie er ist.
- Die Logik gehört in `app.js` (`Alpine.data('nachbarschaft')`), **nicht** in eine neue Datei;
  `localStorage`, `innerHTML`, `window.confirm` und absolute Adressen sind verboten (Helfer aus
  `window.Mys` benutzen).

### 5. Gesprächsseite `gespraeche.html`/`gespraeche.js`

- Beim Laden `?gespraech=<id>` auswerten: Ist die Kennung in der geladenen Liste enthalten, dieses
  Gespräch direkt öffnen (`offenesGespraech`). Unbekannte, fremde oder fehlerhafte Kennung →
  gewöhnliche Liste, **keine** Fehlermeldung, kein Hinweis auf die Kennung (M27).
- Beim Öffnen eines Gesprächs `POST /api/mys/v1/gespraeche/{id}/gelesen` senden (Fehler still
  verschlucken, keine Meldung stören) und danach die Liste neu laden, damit der Zähler verschwindet;
  der Nachrichtenverlauf selbst wird wie bisher geladen.

### 6. Programmdateien für die Ablage

`src/Mys.Web/wwwroot/sw.js`: `FASSUNG` von `'v7'` auf **`'v8'`** erhöhen. Positivliste bleibt, weil
keine Datei neu entsteht; legst du doch eine an, muss sie in die Positivliste und in den Bericht.

### 7. Prüfungen `tests/Mys.Tests/`

- **Neu `GespraechLesestandTests.cs`** (bitte die vorhandenen Helfer aus `KontaktEndpunktTests.cs`
  wiederverwenden: Konten, Kontaktanfrage, Gespräch, `MitCookie`):
  1. Beispiel: zwei fremde Nachrichten, `GET /gespraeche` → `ungelesen = 2`, `letzteNachricht` =
     Text der jüngsten, `letzteNachrichtAm` gesetzt, `titel` = Anzeigename der Gegenseite;
  2. Gegenbeispiel: die **eigene** Nachricht zählt nicht mit;
  3. Gegenbeispiel: eine **gelöschte** Nachricht zählt nicht mit und wird nicht als
     `letzteNachricht` geliefert (`null`, `letzteNachrichtAm` bleibt gesetzt);
  4. `POST …/gelesen` → `204`; danach `ungelesen = 0`; erneuter Aufruf → wieder `204` (idempotent),
     `zuletzt_gelesen_am` fällt nicht zurück;
  5. `404` für ein fremdes Gespräch **und** für eine unbekannte Kennung (gleiche Antwort, kein Leck);
  6. `403` ohne bestätigte Ortszugehörigkeit; `401` ohne Sitzung;
  7. Gruppenraum: `titel` = Titel der Initiative.
- **`OberflaecheTests.cs`**: Startseite enthält „Für dich", „Nachrichten" und „Regionale
  Neuigkeiten"; Gäste-Auslieferung enthält den Satz „Melde dich an, um Nachrichten zu sehen." und
  **keinen** Aufruf von `/gespraeche` (Gegenprobe auf `index.html`/`app.js`); `SwFassungIstV7` →
  **`SwFassungIstV8`**; `gespraeche.js` wertet `?gespraech=` aus und ruft `/gelesen` (Textbeleg).
- **Keine neue Tabelle** → die Aufräum-Blöcke bleiben unberührt (47 = 47, Beleg im Bericht).
- Sollte ein Lauf mit „column zuletzt_gelesen_am does not exist" scheitern, ist die Prüfdatenbank
  alt: `mys_test` neu anlegen (`DROP DATABASE IF EXISTS mys_test` + `CREATE DATABASE mys_test OWNER mys`
  per `docker exec mys-mys-db-1 psql -U mys -d postgres`) und den Lauf wiederholen.

### 8. Nachweise im Bericht

`dotnet build Mys.slnx`; **voller** Lauf mit eigener Prüfdatenbank `mys_test` (Container
`mys-mys-db-1`, Port 5435, Passwort vorher selbst per `ALTER USER mys PASSWORD …` setzen):
`MYS_TEST_CONNECTION=… dotnet test --solution Mys.slnx` — rund sieben Minuten, im Hintergrund mit
Protokolldatei fahren, nicht nach 300 s abbrechen (Stand vor diesem Paket: **415 gesamt, 415 grün**).
Bei „Handshake failures / gesamt: 0" die Einheit direkt fahren
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll`). Dazu `grep`-Belege für
`FASSUNG = 'v8'`, die neue Spalte und den neuen Index im Schema, die neue Route in
`KontaktEndpunkte.cs`, die vier neuen Felder im Eintrag, die geänderten Doku-Zeilen (Abschnitt und
Zeile) und `git diff --stat` je Datei. `[ENT]`/`[VOR]` kennzeichnen. Status `FERTIG` oder
`BLOCKIERT`, höchstens acht Zeilen.
