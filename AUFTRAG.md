# Auftrag an Zoo Code

Kennung: MYS-10-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-10a · Thema (M14) aus Stufe 1 entfernen — Vertrag, Schema, Code, Oberfläche, Tests

Rolle: **Bereinigung, querschnittlich, aber rein entfernend.** Grundlage ist die Betreiberentscheidung
von Bernd (31.12.2026, Chat): „In Thema sehe ich keinen Sinn. Lösche das erst einmal bitte." Die
Entscheidung steht vollständig in `docs/entscheidungen.md` **E-MYS-139** (führt Hermes, nicht ändern).

**Kurz:** Das freie „Thema" am Aushang (M14, Ansicht A7, Tabelle `thema`, `beitrag.thema_id`, Endpunkt
`/api/mys/v1/themen/{id}`, Seite `thema.html`/`thema.js`) wird ersatzlos aus Stufe 1 entfernt. Es kommt
nichts Neues dazu — „Art", „Ort", „Zeit" kommen in `MYS-10-02`/`MYS-10-03`.

### Ziel (in dieser Reihenfolge: Vertrag zuerst, dann Schema, Code, Oberfläche, Tests)

1. **README.md (Umfang/Pflichtenheft):** M14 in der Zuordnungstabelle als **„entfällt (Betreiberentscheidung 31.12.2026, E-MYS-139)"** kennzeichnen (nicht spurlos streichen — die Entscheidung bleibt nachlesbar); § 1.4 „Drei Achsen: Ort, Zeit, Thema" auf **zwei Achsen Ort und Zeit** umschreiben (Thema/„Bündel" als spätere Möglichkeit nennen, nicht als Stufe-1-Umfang); alle übrigen Stellen, die ein Thema/eine Themenseite in Stufe 1 versprechen (z. B. E19, WP-06, Oberflächen-Übersicht), als entfallen kennzeichnen.
2. **datastructure.md:** Tabelle `thema` (§ 27) entfernen; in `beitrag` die Spalte `thema_id` und die Regel dazu entfernen; Bezüge auf `thema` in Schlüsseln/Indizes/Löschfolge (Thema ohne Beiträge), in den Beispielen und im offenen Punkt BEITRAG-06 bereinigen („erledigt durch E-MYS-139" genügt).
3. **uistructure.md:** Ansicht **A7 Thema** (§ 16) und ihren Eintrag in der Übersicht entfernen; in A4 das Feld „Thema" und die Stelle in der Tastatur-Reihenfolge; in A3 den Themenverweis; in den Kartenbeschreibungen (A2) den Themen-Verweis; in UI-Listen/Abnahmepunkten A7/M14 nennen, wo sie Stufe-1-Zusage sind.
4. **docs/01-mys-schnittstelle.md:** Endpunkt `GET /api/mys/v1/themen/{thema_id}` und die Antwortfelder `thema_id`/`thema_name` (Einzelbeitrag, Liste, Suche) entfernen; M14 aus der Zuordnungstabelle.
5. **db/mys-schema.sql:** `thema`-Tabelle, `beitrag.thema_id` (samt Fremdverweis) und ein themenbezogener Index entfernen. **Testinstanz `mys_demo`:** die Änderung per `ALTER TABLE beitrag DROP COLUMN thema_id; DROP TABLE thema;` (o. ä.) nachziehen und im Bericht belegen; Ortskatalog bleibt unberührt.
6. **Code:** `src/Mys.Data/ThemaRepository.cs`, `ThemaAblaeufe.cs`, `src/Mys.Core/ThemaRegeln.cs`, `src/Mys.Web/ThemaEndpunkte.cs` löschen; Registrierungen in `DependencyInjection.cs` (Data/Web) entfernen; in `BeitragRepository`, `BeitragAblaeufe`, `BeitragVerlaufAblaeufe`, `BeitragEintrag`, `BeitragEndpunkte` alle `thema`-Spalten/-Felder/-Parameter (INSERT, SELECT, Mapping, Antwortfelder) entfernen. Werden `thema`-Werte in der Anfrage noch angenommen, ist das ein `400` oder wird ignoriert — **nicht** still weiterverarbeitet; im Bericht nennen, was gilt, und in `docs/01` vermerken.
7. **Oberfläche (`wwwroot`):** `thema.html` und `thema.js` löschen; `sw.js` Positivliste (die beiden Dateien) bereinigen **und `FASSUNG` auf `'v5'` erhöhen** (Regel E-MYS-127); alle Verweise auf Themen aus `app.js`, `beitrag.js`, `schreiben.js`, `konto.js`, `moderation.js`, `gespraeche.js`, `termine.js`, `initiative.js`, `terminwahl.js`, `anmelden.js` sowie aus den HTML-Seiten entfernen (Karten-Link, Formularfeld, Filter).
8. **Tests:** `tests/Mys.Tests/ThemaEndpunktTests.cs` und alle themenbezogenen Prüffälle in anderen Dateien entfernen; Prüffälle, die beim Anlegen noch `thema` mitsenden oder `thema_id`/`thema_name` erwarten, anpassen. Es dürfen **keine** Tests „übrig bleiben, die etwas nicht mehr Vorhandenes prüfen"; die Gesamtzahl sinkt entsprechend und steht im Bericht.
9. **Sonstige Doku:** in `docs/06-betrieb-fuer-fremde.md`, `docs/08-abnahmeprotokoll.md`, `docs/wp-09-pruefprotokoll.md` u. a. Stellen, die A7/M14/Thema als Bestandteil beschreiben, entfernen oder mit einem Halbsatz als entfallen kennzeichnen (keine Geschichtsklitterung: die Protokolle dürfen als datierte Stände stehen bleiben, wenn ein Hinweis genügt).

### Erlaubt / Ausgeschlossen

- Erlaubt: alle oben genannten Dateien, `BERICHT.md`, `db/mys-schema.sql`, Testinstanz-Änderung (nur Schema/Daten der Testinstanz `mys_demo`), `testpersonen_anlegen.py` ist unberührt.
- **Ausgeschlossen:** neue Felder oder Funktionen (Art-Standard/Ort/Zeit = `MYS-10-02`/`MYS-10-03`), Änderungen an `docs/entscheidungen.md` (führt Hermes), RWI, Bürgerlobby, `~/mys-demo/demo.env`, Zugangsdaten.
- Bestehende Daten in `mys_demo` (Testkonten, Beiträge): Schema-Teil entfernen ist erlaubt; Beiträge/Testkonten nicht löschen.

### Abnahme (Nachweise im Bericht)

- `dotnet build -c Release Mys.slnx` ohne Fehler/Warnungen; `dotnet test --solution Mys.slnx` **alle grün** (neue Zahl nennen).
- Nachweis „nichts mehr da": `grep -rn -i "thema" src db tests | grep -vi "bericht\|entscheidung"` ist leer (was übrig bleibt, begründen). `curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:5088/thema.html` → `404`; `GET /api/mys/v1/themen/<id>` → `404`.
- Testinstanz mit dem neuen Stand gebaut und neu gestartet; `curl -s http://127.0.0.1:5088/api/mys/v1/meta` → `{"mys":true,"rwi":true}`; `sw.js` `FASSUNG = 'v5'`; Startseite und `/beitrag.html` laden ohne Konsolenfehler (Stichprobe).
- Kurzbericht mit Testzahl, Fassung, geänderten Dateien. Keine Folgeaufträge schreiben — Hermes stellt `MYS-10-02` aus der Warteschlange.
