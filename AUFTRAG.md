# Auftrag an Zoo Code

Kennung: MYS-06-25
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 25: A10 „Initiative“ (Teil 2) — die Leitungswerkzeuge: Ergebnis veröffentlichen, abschließen, weiterführen

Rolle: Oberfläche (A10) und Prüfungen. Der **Dienst ist fertig** — die Endpunkte
`POST /api/mys/v1/initiativen/{initiative_id}/ergebnis`, `…/abschliessen` und `…/weiterfuehren` stehen
(`InitiativeEndpunkte.cs`, `InitiativeAblaeufe.cs`, `InitiativeErgebnisAblaeufe.cs`); dieser Auftrag baut
**nur** die Oberfläche und die Prüfungen dazu. Es wird **kein** Dienstcode geändert.

Teil 24 (MYS-06-24) ist geprüft und übernommen: die dokumentierte Schreibweise der Anfragefelder gilt,
**338 Prüffälle grün** (von Hermes selbst reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler;
`dotnet test --solution Mys.slnx` 338 gesamt, 338 erfolgreich, 0 übersprungen).

**Ziel:** Die Leitung einer Initiative kann auf der A10-Seite das öffentliche **Ergebnis veröffentlichen**
(mit Vorschau-Bestätigung, E29), die Initiative **abschließen** und eine abgeschlossene Initiative
**weiterführen**. Die Entscheidungen stehen in **E-MYS-85, E-MYS-86, E-MYS-87** in `docs/entscheidungen.md`
— dort bereits protokolliert, **nicht** ändern.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/wwwroot/initiative.html` und `src/Mys.Web/wwwroot/initiative.js` — ein **Leitungsbereich**,
   der **nur** bei `initiative.leitung === true` erscheint:
   - **Ergebnis veröffentlichen (zweistufig, E-MYS-85):** Textfeld + Knopf „Vorschau anzeigen“; die Vorschau
     zeigt den Text so, wie er öffentlich erscheint, mit dem Hinweis „Öffentlich sichtbar ist nur dieser Text;
     die Gruppe bleibt intern.“ und dem Knopf „Ergebnis veröffentlichen“, der
     `POST /api/mys/v1/initiativen/{initiative_id}/ergebnis` mit `{ text, vorschau_bestaetigt_am,
     idempotenz_schluessel }` sendet. `vorschau_bestaetigt_am` = Zeitpunkt der Bestätigung als ISO-Zeichenkette;
     `idempotenz_schluessel` per `crypto.randomUUID()` je Formularsitzung (Muster aus `beitrag.js` Zeile 543 /
     `schreiben.js` Zeile 79, mit Rückfall wie dort). `201`/`200` → Meldung „Das Ergebnis ist veröffentlicht.“,
     Seite neu lesen, „Zum Ergebnis“ erscheint.
   - **Abschließen (E-MYS-86):** Knopf „Initiative abschließen“ sendet `POST …/abschliessen`; ist bereits ein
     Ergebnisbeitrag vorhanden (`ergebnis_beitrag_id` aus der Leseantwort), mit `{ ergebnis_beitrag_id }`, sonst
     ohne Inhalt; `200` → Seite neu lesen (`zustand = abgeschlossen`).
   - **Weiterführen (E-MYS-86):** Knopf „Weiterführen“ **nur** bei `zustand === 'abgeschlossen'`, sendet
     `POST …/weiterfuehren` ohne Inhalt; `200` → Seite neu lesen (`zustand = aktiv`).
   - Fehler wie gehabt in einfacher Sprache mit technischem Code klein darunter (M16); `401` → `/anmelden.html`;
     `403` → der passende Leitungssatz; `409` → „Das ist im aktuellen Zustand nicht möglich.“
   - **Unverändert:** der bestehende Lese-, Beitritts- und Austrittsbereich; **kein** `localStorage`, kein
     `innerHTML`, kein `window.confirm`, keine absolute Adresse; Helfer aus `app.js` (`window.Mys`).
2. `uistructure.md` — Kopf **Fassung 0.20**, **Stand 27.12.2026**:
   - neuer Abschnitt **§ 17.9 „Leitungswerkzeuge“** im Aufbau von § 17.1–17.8 (Zweck/Zugriff nur Leitung;
     Skizze; Reihenfolge; Datenbindungen mit `text`, `vorschau_bestaetigt_am`, `idempotenz_schluessel` bzw.
     `ergebnis_beitrag_id`; Rechte/Sichtbarkeit mit dem Hinweis „Öffentlich sichtbar ist nur der freigegebene
     Ergebnistext; die Gruppe bleibt intern.“; Zustände `201`/`200` Ergebnis, `200` abgeschlossen, `200`
     weitergeführt, `403`/`409`; Tastatur/Fokus).
   - § 17.4: die Zeile „Nicht zu diesem Abschnitt gehörig …“ anpassen — Ergebnis-Formular, `abschliessen` und
     `weiterfuehren` gehören jetzt zu § 17.9.
   - § 17.6: die Leitung darf das Ergebnis verfassen und abschließen (Quelle: `docs/01` Zeilen 76–78).
   - § 11 und § 4–§ 16 inhaltlich unverändert.
3. `docs/01-mys-schnittstelle.md` — Kopf **Fassung 0.12**, **Stand 27.12.2026**: in den Zeilen „Ergebnis
   veröffentlichen“, „Initiative abschließen“ und „Initiative weiterführen“ (76–78) die Eingabefelder nennen
   (`text`, `vorschau_bestaetigt_am`, `idempotenz_schluessel` bzw. `ergebnis_beitrag_id`); Wege, Antwortcodes
   und Antwortfelder bleiben **unverändert**. Sonst nichts an dieser Datei.
4. `tests/Mys.Tests/OberflaecheTests.cs` — neue Prüffälle mit **echter Sitzung** und **genau** der Nutzlast der
   Seite (Feldnamen aus dem JavaScript; Regel aus `AGENTS.md`, Abschnitt „Abschluss je Paket“); je Beispiel und
   Gegenbeispiel:
   - `ErgebnisVeroeffentlichenNimmtDieNutzlastDerOberflaeche`: Leitung, `{ text, vorschau_bestaetigt_am,
     idempotenz_schluessel }` → `201` mit `beitrag_id`; **Gegenbeispiel:** ohne `vorschau_bestaetigt_am` →
     `400`; Nicht-Leitung → `403`; unbekannte Initiative → `404`.
   - `InitiativeAbschliessenUndWeiterfuehrenUeberDieOberflaeche`: Leitung, `POST …/abschliessen` → `200`,
     `zustand = abgeschlossen`; danach `POST …/weiterfuehren` → `200`, `zustand = aktiv`; **Gegenbeispiel:**
     `weiterfuehren` aus `aktiv` → `409`; Nicht-Leitung `abschliessen` → `403`.
   - `LeitungsbereichNurFuerDieLeitung`: die ausgelieferte A10-Seite enthält die Leitungsbereich-Bausteine nur
     hinter `leitung` (Quelltext-Prüfung wie `InitiativeOberflaeche_A10`); Gast/Mitglied sehen sie nicht.
   Muster: `InitiativeGruendenOberflaeche_A3`, `VeroeffentlichtenBeitragAnlegenAsync`,
   `RegistriereUeberEndpunktAsync`, `MeldeAnAsync(geraet:)`, `MitCookie`.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Ergebnis | Leitung, `{ text, vorschau_bestaetigt_am, idempotenz_schluessel }` → `201` mit `beitrag_id`; Wiederholung mit gleichem Schlüssel und Text → `200` | ohne `vorschau_bestaetigt_am` → `400`; Nicht-Leitung → `403`; unbekannte Initiative → `404` |
| Abschließen | Leitung, `POST …/abschliessen` → `200`, `zustand = abgeschlossen`; bei vorhandenem Ergebnisbeitrag sendet die Seite `ergebnis_beitrag_id` mit | Nicht-Leitung → `403`; unbekannte Kennung → `404` |
| Weiterführen | Leitung, `POST …/weiterfuehren` aus `abgeschlossen` → `200`, `zustand = aktiv` | aus `aktiv` → `409`; Nicht-Leitung → `403` |
| Oberfläche | Leitungsbereich nur bei `leitung: true`; kein `localStorage`/`innerHTML`/`window.confirm`/absolute Adresse | Gast und Mitglied sehen den Leitungsbereich nicht; Lese-, Beitritts- und Austrittsbereich unverändert |
| Unterlagen | `uistructure.md` Fassung 0.20 mit § 17.9; `docs/01` Fassung 0.12 mit den genannten Feldern | keine Datei außerhalb der Liste angefasst; Wege, Antwortcodes und Antwortfelder unverändert |
| Frühere Pakete bleiben | MYS-06-24 und alle früheren Pakete funktionieren unverändert | `datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, die übrigen `*.html`/`*.js` und `src/**` bleiben unverändert |

**Ausgeschlossen:** keine Änderung am Dienst (`src/Mys.Web/*.cs`, `src/Mys.Data/**`, `src/Mys.Core/**`), kein
neuer Endpunkt, keine neue Tabelle, keine Schema- oder Migrationsänderung; keine Änderung an
`datastructure.md`, `README.md`, `abbildung-rwi.md`, `db/mys-schema.sql`, `docs/entscheidungen.md`,
`docs/wp-06-pruefprotokoll.md`; kein SignalR, kein RWI-Aufruf; keine Git-Befehle, keine fremden Server; kein
Eintrag unter `scripts/`. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf selbst
setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 338 Prüffälle grün; die neuen kommen hinzu.
Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-25**, danach Stopp.
