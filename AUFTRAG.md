# Auftrag an Zoo Code

Kennung: MYS-12-14
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-14 · Reichweite wird echt: `beitrag.kreis` statt bloßem Etikett

Rolle: **Datenstruktur zuerst, Dienst, Oberfläche, Prüffälle, Doku-Buchhaltung.**
Grundlage: `datastructure.md` (neuer § 53), `uistructure.md` (A6, A4), `docs/entscheidungen.md`
**E-MYS-158** — diese Datei ist **nicht** Teil des Pakets und bleibt unberührt.
Datenstruktur zuerst: zuerst `db/mys-schema.sql` und `datastructure.md`, dann Code, dann Oberfläche.

### Ausgangslage (im Bericht mit Zeilen belegen)
1. `konto_voreinstellung.empfaengerkreis` (`db/mys-schema.sql` Z. 682) ist heute **nur ein Etikett**:
   die Tabelle `beitrag` hat keine Spalte dafür, und keine Abfrage filtert danach.
2. Ein Beitrag ist über seine Adresse für jeden lesbar, auch für Gäste (`by-url`). Das bleibt so —
   dieses Paket baut **keinen Zugriffsschutz** und darf keinen behaupten.
3. `src/Mys.Data/BeitragRepository.cs` (Liste ab Z. 450) filtert nur nach `ort_id`, Zustand,
   Art und Zeit; `src/Mys.Web/BeitragEndpunkte.cs` Z. 89–91 trägt die Suche `/suche`.

### Entscheidung (E-MYS-158, genau so umsetzen)
1. **Spalte:** `beitrag` bekommt
   `kreis text NOT NULL DEFAULT 'nachbarschaft' CHECK (kreis IN ('heimatort', 'nachbarschaft'))`.
   Nur `db/mys-schema.sql` (die Prüfdateien binden die Datei als eingebettete Ressource ein).
   **Keine neue Tabelle** — also kein neuer Aufräum-Block in `tests/Mys.Tests/*.cs`.
2. **Herkunft:** Beim Anlegen eines Beitrags wird `kreis` aus `konto_voreinstellung.empfaengerkreis`
   des Verfassers übernommen; fehlt die Voreinstellung, gilt `'nachbarschaft'`.
   **Kein neues Formularfeld in A4** (Leitbild `README.md` § 1.8: „Nutzer schreibt nur Text und sendet").
3. **Antwort:** `kreis` wird in den Beitragsantworten mitgeliefert (`src/Mys.Data/BeitragEintrag.cs`
   plus `docs/01-mys-schnittstelle.md`). Kein Pflichtfeld in der Anfrage.
4. **Filter im Dienst (nicht in der Oberfläche):** Liste und Suche filtern serverseitig nach dieser
   Regel: liest ein **angemeldetes** Konto Beiträge eines Ortes, der **nicht** sein Heimatort
   (`konto.ort_id`) ist, werden nur Beiträge mit `kreis = 'nachbarschaft'` geliefert.
   Der eigene Heimatort zeigt beide Werte. **Gäste** (keine Sitzung) und Konten ohne `ort_id`
   bleiben ungefiltert — sie könnten ohnehin über die Adresse lesen; das ist gewollt und im Kommentar
   an der Abfrage zu vermerken. Kein neuer Pflichtparameter, kein neuer Endpunkt.
5. **Ehrliche Anzeige vor dem Senden:** `src/Mys.Web/wwwroot/schreiben.html` zeigt über dem
   Absende-Knopf den festen Satz „Öffentlich — mit der Adresse auch außerhalb lesbar." (kein
   Formularfeld, keine Auswahl, keine Zusage eines Zugriffsschutzes).
6. **Wortwahl:** in `konto.html`/`konto.js` und `schreiben.html`/`schreiben.js` heißt
   „Empfängerkreis" künftig **„Reichweite"**, mit dem erklärenden Zusatz „bestimmt, wem der Beitrag
   in Liste und Suche angeboten wird — nicht, wer ihn mit der Adresse lesen kann".
   Die Werte `heimatort`/`nachbarschaft` und die Schnittstelle bleiben unverändert.
7. **`src/Mys.Web/wwwroot/sw.js`:** `var FASSUNG = 'v14';` → `'v15';` (Z. 9). Die Prüfungen auf die
   Fassung in `tests/Mys.Tests/OberflaecheTests.cs`, `VerlaufOberflaecheTests.cs`,
   `KontoVoreinstellungenOberflaecheTests.cs` mitziehen (Methodennamen `…V14` → `…V15`).
8. **Prüffälle** in einer neuen Datei `tests/Mys.Tests/ReichweiteTests.cs` (mindestens vier):
   a) Spalte vorhanden und Vorgabewert `nachbarschaft` (Schema-Probe wie in
      `tests/Mys.Tests/VoreinstellungEndpunkteTests.cs` Z. 97);
   b) Beitrag übernimmt `empfaengerkreis = 'heimatort'` aus der Voreinstellung;
   c) **Gegenprobe Filter:** ein `heimatort`-Beitrag aus Ort B erscheint einem angemeldeten Konto
      mit Heimatort A **nicht** in Liste und Suche, ein `nachbarschaft`-Beitrag aus Ort B **doch**;
   d) **Gegenprobe Offenheit:** derselbe `heimatort`-Beitrag ist als Gast über `by-url` weiterhin
      mit 200 lesbar (keine behauptete Grenze).
9. **Doku:** `datastructure.md` neuer § 53 „Reichweite eines Beitrags" (Spalte, Herkunft, Default,
   Filterregel, ausdrückliche Grenze: kein Zugriffsschutz, Adresse bleibt offen) und Fassung hoch;
   `uistructure.md` A6 + A4 mit „gebaut mit `MYS-12-14`", Prüfsummen in UI-02 ergänzen, Fassung hoch;
   `README.md` § 1.8 Paketliste um `12-14` „Reichweite" (gebaut) und Fassung hoch;
   `docs/01-mys-schnittstelle.md` um das Feld `kreis`.

### Erlaubte Dateien (nur diese)
`db/mys-schema.sql`, `src/Mys.Data/BeitragEintrag.cs`, `src/Mys.Data/BeitragRepository.cs`,
`src/Mys.Data/VoreinstellungRepository.cs`, `src/Mys.Web/BeitragEndpunkte.cs`,
`src/Mys.Web/wwwroot/schreiben.html`, `src/Mys.Web/wwwroot/schreiben.js`,
`src/Mys.Web/wwwroot/konto.html`, `src/Mys.Web/wwwroot/konto.js`, `src/Mys.Web/wwwroot/sw.js`,
`tests/Mys.Tests/ReichweiteTests.cs` (neu), `tests/Mys.Tests/OberflaecheTests.cs`,
`tests/Mys.Tests/VerlaufOberflaecheTests.cs`, `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`,
`datastructure.md`, `uistructure.md`, `README.md`, `docs/01-mys-schnittstelle.md`, `BERICHT.md`.
**Nicht anfassen:** `docs/entscheidungen.md`, `AUFTRAG.md`, alles unter `src/Mys.Core/Rwi/`,
`scripts/`, `db/` außer `mys-schema.sql`.

### Prüfungen (im Bericht mit Zahlen)
- `dotnet build Mys.slnx` (0 Warnungen, 0 Fehler).
- Voller Lauf mit **eigener frischer** Prüfdatenbank (`CREATE DATABASE mys_test_… OWNER mys`,
  `ALTER USER mys PASSWORD` vorher, `MYS_TEST_CONNECTION=…` Port 5435) — Ausgangslage **454**,
  danach 454 + neue Fälle, 0 fehlgeschlagen.
- `grep`-Belege: Spalte, Übernahme, Filterstelle, Wortwahl, `FASSUNG = 'v15'`,
  Gegenprobe `grep -rn "v14" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer,
  Gegenprobe `grep -rn "Empfängerkreis" src/Mys.Web/wwwroot/` → kein Treffer.
