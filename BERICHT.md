# Rückmeldung von Zoo Code

Kennung: MYS-10-01
Status: FERTIG

## Auftrag

WP-10a: Thema (M14) aus Stufe 1 entfernen — Vertrag, Schema, Code, Oberfläche und Tests bereinigen
(E-MYS-139). Einzelheiten in `AUFTRAG.md` (Kennung MYS-10-01).

## Ergebnis

Thema (M14) ist ersatzlos aus Stufe 1 entfernt. Vertrag zuerst, dann Schema, Code, Oberfläche, Tests.

**Geänderte/gelöschte Pfade**
- Vertrag: `README.md`, `datastructure.md`, `uistructure.md`, `docs/01-mys-schnittstelle.md`
- Schema: `db/mys-schema.sql` (`thema`-Tabelle, `beitrag.thema_id` entfernt)
- Code gelöscht: `src/Mys.Core/ThemaRegeln.cs`, `src/Mys.Data/ThemaRepository.cs`, `src/Mys.Data/ThemaAblaeufe.cs`, `src/Mys.Web/ThemaEndpunkte.cs`
- Code geändert: `src/Mys.Data/DependencyInjection.cs`, `src/Mys.Web/DependencyInjection.cs`, `src/Mys.Data/BeitragEintrag.cs`, `src/Mys.Data/BeitragRepository.cs`, `src/Mys.Data/BeitragAblaeufe.cs`, `src/Mys.Data/BeitragVerlaufAblaeufe.cs`, `src/Mys.Web/BeitragEndpunkte.cs`
- Oberfläche gelöscht: `src/Mys.Web/wwwroot/thema.html`, `src/Mys.Web/wwwroot/thema.js`
- Oberfläche geändert: `src/Mys.Web/wwwroot/sw.js` (`FASSUNG = 'v5'`, `thema.js` aus Positivliste), `schreiben.html`, `schreiben.js`, `beitrag.html`, `beitrag.js`
- Tests gelöscht: `tests/Mys.Tests/ThemaEndpunktTests.cs`; geändert: `OberflaecheTests.cs` (ThemaOberflaeche_A4_A3_A7 entfernt, Pfade bereinigt), `PwaTests.cs`, `PwaOfflineTests.cs`, `BeitragTests.cs` (Spaltenliste), alle `DROP`-Blöcke (`thema` entfernt)
- Doku: `docs/08-abnahmeprotokoll.md` (M14 als entfällt), `docs/wp-06-pruefprotokoll.md` (Hinweis am datierten Stand)

**Verhalten bei `thema` in der Anfrage:** Das Feld wird **ignoriert** (nicht gespeichert, nicht
weiterverarbeitet); die Antwortfelder `thema_id`/`thema_name` entfallen. Vermerkt in `docs/01` § 1.

**Nachweise**
- `dotnet build -c Release Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (Prüfdatenbank `mys_test`): **396 gesamt, 396 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (7m 04s).
- `grep -rn -i "thema" src db tests | grep -vi "bericht\|entscheidung"`: übrig bleiben nur (a) die
  Erscheinungsbild-Funktionen (M15: `leseThema`/`setzeThema`/`speichereThema`/`themaWechseln`/`themaSetzen`,
  `THEMA_SCHLUESSEL`, `data-bs-theme`) und (b) veraltete `bin/`/`obj/`-Artefakte. Kein M14-Rest.
- Testinstanz `mys_demo`: `ALTER TABLE beitrag DROP COLUMN thema_id; DROP TABLE thema;` ausgeführt;
  Gegenprobe `to_regclass('public.thema')` leer, `thema_id`-Spalte 0. Ortskatalog unberührt.
- Testinstanz mit neuem Stand gebaut und neu gestartet: `GET /api/mys/v1/meta` → `{"mys":true,"rwi":true}`;
  `/thema.html` → `404`; `GET /api/mys/v1/themen/<id>` → `404`; `/sw.js` `FASSUNG = 'v5'`;
  `/`, `/beitrag.html`, `/schreiben.html` → `200`, keine M14-Thema-Verweise mehr.

**Fehlende Nachweise:** keine blockierende Frage. Keine Folgeaufträge geschrieben.
