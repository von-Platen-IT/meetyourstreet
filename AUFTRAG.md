# Auftrag an Zoo Code

Kennung: MYS-02-02
Freigabe: BEREIT

## WP-02 · Ortskatalog, Teil 2: Importwerkzeug mit echten Daten

Nur nach Bernds „Weiter“ gemäß AGENTS.md. Rolle: Datenhaltung. Teil 1 ist abgenommen.

**Erlaubte Änderungen:** `tools/Mys.Ortskatalog/**` (neu), `Mys.slnx` (Projekt aufnehmen), `src/Mys.Core/**`, `src/Mys.Data/**` (nur was der Import braucht), `tests/Mys.Tests/**`, `docs/ortsimport-protokoll.md` (neu), `.gitignore` (`.geodaten/`), `datastructure.md` (nur Korrekturen unten und belegte Zahlen), `BERICHT.md`. **Nicht:** Endpunkte, Oberfläche, Konto, RWI-Änderungen, Import beim Dienststart.

**Kleine Korrekturen zuerst:**
- `Rasterzelle.Berechne` soll wie das RWI runden (`MidpointRounding.AwayFromZero`), Zellbits 12 wie im RWI.
- `datastructure.md` § 3 Zeile `raster_zelle`: Hinweis „Zellgröße offen (ORT-05)“ ist veraltet; auf entschieden verweisen.

**Schritte:**
1. **Verwaltungscode-Datendatei (ORT-09):** versionierte, länderspezifische Datei (z. B. `src/Mys.Data/Ortskatalog/verwaltungscodes/DE.json` mit Fassung/Stand) mit dem Deutschland-Mapping aus `datastructure.md` § 7. Keine programmierten Zuordnungen. Unbekannter Code = Kriterium nicht erfüllt, Zuordnung bleibt offen.
2. **Werkzeug** `tools/Mys.Ortskatalog` (Konsolenprojekt): Parameter für Land, Pfad zur `dump`-ZIP, Pfad zur `zip`-ZIP, Verbindungszeichenfolge aus Umgebungsvariable; optionales `--schema`, das `db/mys-schema.sql` ausdrücklich anwendet (nie automatisch beim Dienststart). Verständliche Ausgabe und Exitcode.
3. **Quelldateien:** einmalig `DE.zip` aus `download.geonames.org/export/dump/` und aus `/export/zip/` nach `.geodaten/` laden (nicht ins Repo). SHA-256 festhalten und als `quell_fassung` verwenden. Daten nicht ins Repository aufnehmen.
4. **Ablauf nach `datastructure.md` § 7 und § 9:** erst `dump` (Orte über `ort_quelle` finden oder anlegen, Felder aktualisieren), dann `zip` (PLZ-Zeilen: Land, normalisierter Name bzw. Ortsteil über `hauptort_id`, Verwaltung über die Datendatei, 2.000 m, nur `feature_class = P`); genau ein Treffer → `automatisch`, mehrere oder keiner → `offen` mit Hinweis; die PLZ-Quelle legt **nie** einen Ort an; Wiederaktivierung bestehender historischer Zeilen; Deaktivierung (`gueltig_bis`) nur für das importierte Land und die importierte Quelle; **zuletzt** `ort_nachbar` je Ort vollständig ersetzen (Vorfilter `raster_zelle`, exakte Entfernung in Metern, innerhalb `umkreis_m`, nächste 20, Rang stabil nach Entfernung dann `nachbar_ort_id`).
5. **Atomar und wiederholbar:** ein Vorgang in einer Transaktion; bei Fehler bleibt der alte Stand. Zweiter Lauf mit denselben Dateien: keine neuen `ort`- oder `ort_plz`-Zeilen, keine Nachbardubletten, stabile `ort_id`.
6. **Protokoll:** nach echtem Lauf `docs/ortsimport-protokoll.md` mit Datum, Quelle, SHA-256, Zeilenzahlen, Dauer, Ergebnissen und Stichproben. Keine Zugangsdaten.
7. **Abnahme (echter Lauf gegen die eigene Prüfdatenbank, Container `mys-db`, Port 5435):**
   - DE-Import: mindestens 8.000 PLZ-Zeilen; Stichprobe `41849` → Ort Wassenberg `2813786` (`automatisch`); Orsbeck `2857049` als eigener Ort vorhanden und **nicht** der PLZ `41849` zugeordnet; die Objekte `6557548` und `13657485` nicht als PLZ-Ort verwendet.
   - Zweiter Lauf: Zahlen unverändert, 0 neue Zeilen.
   - Zweites Land (z. B. `AT`) ohne Codeänderung importierbar; die Stichprobe belegt es.
   - Kleine Tests im Testprojekt für die Regeln (Normalisierung, Offen bei Mehrdeutigkeit, keine Ortsanlage aus der PLZ-Quelle).
   - `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` erfolgreich; Container danach stoppen. Keine echten Daten im Repository.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
