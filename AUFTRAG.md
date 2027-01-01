# Auftrag an Zoo Code

Kennung: MYS-12-15
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-15 · Reichweite sichtbar machen: `kreis` in Liste, Suche und Verlauf

Rolle: **Antwortfelder zuerst, Oberfläche, Prüffälle, Doku-Buchhaltung.** Kein Schema, kein neuer
Endpunkt, keine Migration.
Grundlage: `datastructure.md` § 55; `docs/01-mys-schnittstelle.md`; `uistructure.md` A4/A8;
`docs/entscheidungen.md` **E-MYS-159** — diese Datei und `AUFTRAG.md` sind **nicht** Teil des Pakets.

### Ausgangslage (im Bericht mit Zeilen belegen)
1. `beitrag.kreis` ist seit `MYS-12-14` gebaut (`db/mys-schema.sql` Z. 261) und wird beim Anlegen
   gesetzt (`src/Mys.Data/BeitragRepository.cs` Z. 96, Hilfsmethode Z. 168). Die Leseabfragen
   liefern die Spalte bereits mit (`SELECT b.*` in `PinnwandAsync`, `SELECT *` in `LesenAsync`) —
   `BeitragEintrag.Kreis` (`src/Mys.Data/BeitragEintrag.cs` Z. 11) ist also gefüllt.
2. Die **Antwortdatensätze** tragen das Feld aber nicht: `PinnwandZeile`
   (`src/Mys.Data/PinnwandAblaeufe.cs` Z. 9–19) und `BeitragVerlaufKopf`
   (`src/Mys.Data/BeitragVerlaufAblaeufe.cs` Z. 10–27). Nur die POST-Antworten in
   `src/Mys.Web/BeitragEndpunkte.cs` kennen `kreis`.
3. `src/Mys.Web/wwwroot/beitrag.html` Z. 157 behauptet statisch
   „Empfängerkreis: **Öffentlich für alle**" — ein Stufe-1-Rest, der nach dem neuen Wort „Reichweite"
   und nach dem neuen Feld falsch klingt: er sagt weder, welche Reichweite der Beitrag hat, noch dass
   die Adresse offen bleibt.
4. `src/Mys.Web/wwwroot/gespraeche.html` Z. 176 sagt „Empfängerkreis" für die Teilnehmer eines
   **Gesprächs**. Das ist kein Beitrag; das Wort gehört dort nicht mehr hin, wenn es für Beiträge
   „Reichweite" heißt.

### Entscheidung (E-MYS-159, genau so umsetzen)
1. **Antwortfelder:** `PinnwandZeile` und `BeitragVerlaufKopf` bekommen je ein Feld
   `[property: JsonPropertyName("kreis")] string Kreis` — gefüllt aus `BeitragEintrag.Kreis` an
   **allen** zwei Konstruktionsstellen (`PinnwandAblaeufe.cs` Z. 86 und
   `BeitragEndpunkte.cs` Z. 702 für die Suche; `BeitragVerlaufAblaeufe.cs` für den Kopf). Kein neuer
   Endpunkt, kein Pflichtparameter, kein Schema.
2. **Beitragsseite:** `beitrag.html` Z. 157 wird „Reichweite: **…**" mit gebundenem Text und dem
   festen Zusatz „Mit der Adresse auch außerhalb lesbar."; `beitrag.js` bekommt eine Methode
   `kreisText()` (`heimatort` → „Mein Ort", `nachbarschaft` → „Mein Ort und Nachbarorte", sonst
   „Mein Ort und Nachbarorte"). Die Zeile bleibt eine Anzeige, keine Auswahl, kein `disabled`.
3. **Gespräche:** `gespraeche.html` Z. 176 „Empfängerkreis" → **„Teilnehmerkreis"**. Inhalt und
   Bindung (`empfaengerkreisText()`) bleiben unverändert.
4. **`sw.js`:** `var FASSUNG = 'v15';` → `'v16';` (Z. 9); Fassungsprüfungen in
   `tests/Mys.Tests/OberflaecheTests.cs`, `VerlaufOberflaecheTests.cs`,
   `KontoVoreinstellungenOberflaecheTests.cs` mitziehen (Methodennamen `…V15` → `…V16`).
5. **Prüffälle** in einer neuen Datei `tests/Mys.Tests/ReichweiteAnzeigeTests.cs` (mindestens drei):
   a) `GET /api/mys/v1/beitraege?ort_id=…` liefert je Zeile das Feld `kreis` mit dem gespeicherten
      Wert (ein `heimatort`- und ein `nachbarschaft`-Beitrag in derselben Antwort);
   b) `GET /api/mys/v1/beitraege/{id}` (Verlaufskopf) liefert `kreis`;
   c) die Suche (`GET /api/mys/v1/suche?…`) liefert `kreis` ebenfalls.
   Aufbau wie `tests/Mys.Tests/ReichweiteTests.cs` (Testanwendung, Testkonten, `SchemaAnwendenAsync`);
   **keine neue Tabelle** — also kein neuer Aufräum-Block.
6. **Doku:** `docs/01-mys-schnittstelle.md` — Antwortfelder `kreis` bei Pinnwand, Suche und
   Einzelbeitrag/Verlauf nachtragen (Fassung hoch). `datastructure.md` § 55/56 — Satz, dass `kreis`
   in Liste, Suche und Verlauf mitgeliefert wird (Fassung hoch). `uistructure.md` — A4 (Beitragsseite
   zeigt die Reichweite) und A8 („Teilnehmerkreis") mit „gebaut mit `MYS-12-15`", Prüfsummen in UI-02
   ergänzen (`beitrag.html`, `beitrag.js`, `gespraeche.html`, `sw.js` Fassung `v16`), Fassung hoch.
   `README.md` § 1.8 Paketliste um `12-15` „Reichweite sichtbar" (gebaut), Fassung hoch.

### Erlaubte Dateien (nur diese)
`src/Mys.Data/PinnwandAblaeufe.cs`, `src/Mys.Data/BeitragVerlaufAblaeufe.cs`,
`src/Mys.Web/BeitragEndpunkte.cs`, `src/Mys.Web/wwwroot/beitrag.html`,
`src/Mys.Web/wwwroot/beitrag.js`, `src/Mys.Web/wwwroot/gespraeche.html`,
`src/Mys.Web/wwwroot/sw.js`, `tests/Mys.Tests/ReichweiteAnzeigeTests.cs` (neu),
`tests/Mys.Tests/OberflaecheTests.cs`, `tests/Mys.Tests/VerlaufOberflaecheTests.cs`,
`tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`, `datastructure.md`, `uistructure.md`,
`README.md`, `docs/01-mys-schnittstelle.md`, `BERICHT.md`.
**Nicht anfassen:** `docs/entscheidungen.md`, `AUFTRAG.md`, `db/mys-schema.sql`, alles unter
`src/Mys.Core/Rwi/`, `scripts/`.

### Prüfungen (im Bericht mit Zahlen)
- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler).
- Voller Lauf mit **eigener frischer** Prüfdatenbank (`CREATE DATABASE mys_test_… OWNER mys`,
  `ALTER USER mys PASSWORD` vorher, `MYS_TEST_CONNECTION=…` Port 5435) — Ausgangslage **458**,
  danach 458 + neue Fälle, 0 fehlgeschlagen.
- `grep`-Belege: `kreis` in `PinnwandZeile`, in `BeitragVerlaufKopf`, an den zwei
  Konstruktionsstellen; `FASSUNG = 'v16'`; Gegenproben
  `grep -rn "v15" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer,
  `grep -rn "Empfängerkreis" src/Mys.Web/wwwroot/` → kein Treffer,
  `grep -n "kreisText" src/Mys.Web/wwwroot/beitrag.js` → Treffer.
- Prüfsummen in UI-02 selbst nachrechnen (`sha256sum`) und im Bericht nennen.
