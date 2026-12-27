# Auftrag an Zoo Code

Kennung: MYS-06-26
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 26: A10 „Initiative“ (Teil 3) — die interne Terminwahl (M36)

Teil 25 (MYS-06-25) ist geprüft und übernommen: **341 Prüffälle grün** (von Hermes selbst reproduziert:
`dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 341 gesamt, 341 erfolgreich,
0 übersprungen). Der Dienst der Terminwahl ist **fertig** — die Endpunkte stehen in `TerminwahlEndpunkte.cs`
(`POST …/initiativen/{initiative_id}/terminwahl/vorschlaege`, `PUT …/terminwahl/{terminwahl_id}/stimmen/{vorschlag_id}`,
`POST …/terminwahl/{terminwahl_id}/bestaetigen`, `…/verwerfen`, `…/freigeben`, `GET …/terminwahl/{terminwahl_id}`)
und sind durch `TerminwahlEndpunktTests.cs`/`TerminwahlFreigabeEndpunktTests.cs` belegt. Dieser Auftrag baut
**die Oberfläche, einen kleinen Dienstnachtrag und die Prüfungen** dazu.

**Ziel (M36):** Die **Leitung schlägt mindestens zwei Zeiten vor**; **Mitglieder markieren passende Zeiten**
(Ja/Nein, änderbar; je Person und Vorschlag eine Stimme); **nur die Gruppe sieht die Summen**; die **Leitung
bestätigt** einen Vorschlag; die **Veröffentlichung erfordert eine gesonderte Vorschau und Bestätigung ohne
Namen oder Stimmen** (öffentlicher Termin nach E29). Die Entscheidungen stehen in **E-MYS-88** und **E-MYS-89**
in `docs/entscheidungen.md` — dort bereits protokolliert, **nicht** ändern.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/InitiativeEndpunkte.cs` (nur bei Bedarf zusätzlich `src/Mys.Data/InitiativeAblaeufe.cs`) —
   **kleiner Dienstnachtrag (E-MYS-88):** `InitiativeLesenAntwort` erhält ein zusätzliches Feld
   `terminwahl_id` (`Guid?`, JSON-Name `terminwahl_id`). Es ist **nur** für Mitglied oder Leitung belegt und
   sonst `null`; `null` auch, wenn keine Wahl besteht oder die jüngste Wahl `verworfen` ist. Quelle ist
   `TerminwahlRepository.WahlZurInitiativeAsync(initiative_id)` (jüngste Wahl nach `erstellt_am`), nur für
   Mitglied/Leitung abgefragt. Die bestehenden Felder, Wege und Antwortcodes dieser Antwort bleiben
   unverändert; **kein** neuer Endpunkt, keine neue Route.
2. `src/Mys.Web/wwwroot/terminwahl.html` und `terminwahl.js` — **neue Seite „Terminwahl“ (nur Mitglieder)**,
   erreichbar unter `terminwahl.html?id=<initiative_id>`:
   - **Lesen:** die Seite liest `GET /api/mys/v1/initiativen/{initiative_id}` (Titel, `mitglied`, `leitung`,
     `terminwahl_id`). Ist der Anrufer weder Mitglied noch Leitung: Satz „Nur Mitglieder der Initiative
     können an der Terminwahl teilnehmen.“ mit Rückweg; `401` → `/anmelden.html`.
   - **Leitung, keine Wahl vorhanden** (`terminwahl_id` leer): Formular „Zeiten vorschlagen“ mit **zwei oder
     mehr** Zeilen (Beginn, Ende, Zeitzone) und Knopf „Vorschläge anlegen“ → `POST
     /api/mys/v1/initiativen/{initiative_id}/terminwahl/vorschlaege` mit
     `{ vorschlaege: [ { beginn_am, ende_am, zeitzone } ] }` (Zeiten als ISO-Zeichenketten, Zeitzone
     Standard `Europe/Berlin`); `200` → Seite neu lesen.
   - **Wahl vorhanden:** `GET /api/mys/v1/terminwahl/{terminwahl_id}` → Vorschläge (`vorschlag_id`,
     `beginn_am`, `ende_am`, `zeitzone`) und Summen (`vorschlag_id`, `ja`, `nein`).
   - **Mitglied:** je Vorschlag „Ja“ und „Nein“ → `PUT /api/mys/v1/terminwahl/{terminwahl_id}/stimmen/{vorschlag_id}`
     mit `{ stimme: 'ja' | 'nein' }`; `200` → Seite neu lesen. Die eigene Stimme ist erkennbar und änderbar.
     Stimmen nur bei `zustand = offen`; sonst Hinweis „Die Abstimmung ist beendet.“ **Die Summen erscheinen
     ausschließlich auf dieser Seite** (nur für die Gruppe), nie öffentlich, nie auf A3 oder A10.
   - **Leitung:** „Vorschlag bestätigen“ je Vorschlag (nur bei `zustand = offen`) → `POST …/bestaetigen` mit
     `{ gewaehlter_vorschlag_id }`; `200` → Seite neu lesen (`zustand = bestaetigt`, `gewaehlter_vorschlag_id`).
     „Wahl verwerfen“ → `POST …/verwerfen`; `200` → Seite neu lesen.
   - **Leitung, Veröffentlichung zweistufig (E29, E-MYS-89):** bei `zustand = bestaetigt` Felder „Titel“ und
     „Beschreibung“ sowie Knopf „Vorschau anzeigen“; die Vorschau zeigt **genau den öffentlichen Termin**
     (Titel, Beschreibung, Beginn, Ende, Ort) mit dem Hinweis „Öffentlich sichtbar sind nur Titel,
     Beschreibung, Zeit und Ort; Namen und Stimmen bleiben intern.“ und dem Knopf „Termin veröffentlichen“ →
     `POST /api/mys/v1/terminwahl/{terminwahl_id}/freigeben` mit `{ vorschau_bestaetigt_am, titel, beschreibung }`
     (`vorschau_bestaetigt_am` = Zeitpunkt der Bestätigung als ISO-Zeichenkette); `201`/`200` → Meldung „Der
     Termin ist veröffentlicht.“, Seite neu lesen, Verweis auf `/termine.html`.
   - **Fehler** wie gehabt in einfacher Sprache mit technischem Code klein darunter (M16); `401` →
     `/anmelden.html`; `403` → passender Mitglieds-/Leitungssatz; `404` → „Diese Terminwahl gibt es nicht
     mehr.“; `409` → „Das ist im aktuellen Zustand nicht möglich.“; Netzfehler mit Rückfalltext.
   - **Unverändert/verboten:** Helfer aus `app.js` (`window.Mys`); **kein** `localStorage`, kein `innerHTML`,
     kein `window.confirm`, keine absolute Adresse, keine Fachlogik im Browser (U2).
3. `src/Mys.Web/wwwroot/initiative.html` und `initiative.js` — für Mitglied oder Leitung ein Verweis „Zur
   Terminwahl“ auf `terminwahl.html?id=<initiative_id>` (nur wenn `mitglied === true` **oder**
   `leitung === true`); der übrige Inhalt (Lese-, Beitritts-, Austritts- und Leitungsbereich aus Teil 1/2)
   bleibt unverändert.
4. `uistructure.md` — Kopf **Fassung 0.21**, **Stand 27.12.2026**: neuer Abschnitt **§ 18 „A10 Terminwahl
   (intern) — Detail“** mit § 18.1–18.8 im Aufbau von § 17 (Zweck/Zugriff nur Mitglieder; Skizze; Reihenfolge
   und Aktionen mit den Nutzlasten `vorschlaege[]` bzw. `stimme` bzw. `gewaehlter_vorschlag_id` bzw.
   `vorschau_bestaetigt_am`/`titel`/`beschreibung`; Datenbindungen `vorschlag_id`, `beginn_am`, `ende_am`,
   `zeitzone`, `summen`; Rechte/Sichtbarkeit mit dem Hinweis, dass **Summen und Stimmen intern** bleiben und
   der öffentliche Termin **keine** Namen und Stimmen trägt; Zustände `200`/`201`/`400`/`403`/`404`/`409`;
   Tastatur/Fokus). § 3 Zeile A10 um „(Terminwahl intern: § 18)“ ergänzen; § 11 um die Terminwahl ergänzen;
   § 17.1 verweist auf § 18. § 4–§ 17 inhaltlich unverändert.
5. `docs/01-mys-schnittstelle.md` — Kopf **Fassung 0.13**, **Stand 27.12.2026**: Zeile „Initiative lesen“ um
   `terminwahl_id` (nur für Mitglied/Leitung belegt, sonst `null`) ergänzen; die Zeile „Veröffentlichen
   (Termin)“ auf den **gebauten** Weg richtigstellen (E-MYS-89): `POST
   /api/mys/v1/terminwahl/{terminwahl_id}/freigeben` mit `{ vorschau_bestaetigt_am, titel, beschreibung }` →
   `201` neu / `200` `{ terminwahl_id, termin_id, neu }`; die Zeilen „Terminwahl: Vorschläge/Stimme/
   bestätigen/verwerfen/lesen“ um die tatsächlichen Anfragefelder ergänzen. Wege, Antwortcodes und
   Antwortfelder der übrigen Zeilen bleiben unverändert.
6. `tests/Mys.Tests/TerminwahlOberflaecheTests.cs` (neu) — Prüffälle mit **echter Sitzung** und **genau** der
   Nutzlast der Seite (Feldnamen aus dem JavaScript; Regel aus `AGENTS.md`, Abschnitt „Abschluss je Paket“);
   je Beispiel und Gegenbeispiel:
   - `TerminwahlVorschlaegeUndStimmenUeberDieOberflaeche`: Leitung legt **zwei** Vorschläge an
     (`{ vorschlaege: [ { beginn_am, ende_am, zeitzone } ] }`) → `200` mit `terminwahl_id`; Mitglied liest
     (`GET …/terminwahl/{terminwahl_id}`) → `200` mit zwei Vorschlägen; Mitglied stimmt `{ stimme: 'ja' }` →
     `200`, Wechsel auf `{ stimme: 'nein' }` → `200`. **Gegenbeispiel:** nur **ein** Vorschlag → `400`;
     Nicht-Leitung legt Vorschläge an → `403`; `{ stimme: 'vielleicht' }` → `400`; Gast liest die Wahl → `403`.
   - `TerminwahlBestaetigenUndFreigebenUeberDieOberflaeche`: Leitung bestätigt `{ gewaehlter_vorschlag_id }` →
     `200`, `zustand = bestaetigt`; Leitung veröffentlicht `{ vorschau_bestaetigt_am, titel, beschreibung }` →
     `201` mit `termin_id`; Wiederholung → `200` und **derselbe** `termin_id`. **Gegenbeispiel:** `freigeben`
     ohne `vorschau_bestaetigt_am` → `400`; `freigeben` aus `offen` → `409`; Nicht-Leitung bestätigt → `403`;
     unbekannte Wahl → `404`.
   - `InitiativeLesenTraegtTerminwahlIdNurFuerMitglieder`: Mitglied/Leitung erhält `terminwahl_id` ungleich
     `null`; Gast/Nicht-Mitglied erhält `null`; nach `verwerfen` liefert die Initiative-Antwort wieder `null`.
   - `TerminwahlOberflaecheZeigtSummenNurIntern`: die ausgelieferte `terminwahl.html`/`terminwahl.js` enthält
     die Bausteine (Vorschläge, Ja/Nein, Summen, `vorschau_bestaetigt_am`) und **kein** `localStorage`, kein
     `innerHTML`, kein `window.confirm`, keine absolute Adresse; `initiative.html` trägt „Zur Terminwahl“ nur
     hinter `mitglied`/`leitung`; A3 (`beitrag.html`) und A11 (`termine.html`) nennen **keine** Summen.
   Muster: `InitiativeAbschliessenUndWeiterfuehrenUeberDieOberflaeche`, `VeroeffentlichtenBeitragAnlegenAsync`,
   `RegistriereUeberEndpunktAsync`, `MeldeAnAsync(geraet:)`, `MitCookie`.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Vorschläge | Leitung, `{ vorschlaege: [2 Stück] }` → `200` mit `terminwahl_id`; erneut → dieselbe offene Wahl | nur ein Vorschlag → `400`; Nicht-Leitung → `403`; unbekannte Initiative → `404` |
| Stimme | Mitglied, `{ stimme: 'ja' }` → `200`; Wechsel auf `'nein'` → `200` | `{ stimme: 'vielleicht' }` → `400`; Nicht-Mitglied → `403`; Gast → `403` |
| Bestätigen | Leitung, `{ gewaehlter_vorschlag_id }` → `200`, `zustand = bestaetigt` | fremder/unbekannter Vorschlag → `400`/`409`; Nicht-Leitung → `403` |
| Freigeben | Leitung, `{ vorschau_bestaetigt_am, titel, beschreibung }` → `201` mit `termin_id`; Wiederholung → `200`, derselbe Termin | ohne `vorschau_bestaetigt_am` → `400`; nicht bestätigte Wahl → `409`; Nicht-Leitung → `403` |
| Nachtrag „Initiative lesen“ | Mitglied/Leitung erhält `terminwahl_id` | Gast/Nicht-Mitglied `null`; verworfene Wahl `null`; alle übrigen Felder unverändert |
| Oberfläche | `terminwahl.html/js` senden genau die Nutzlast der Seite; Summen nur hier | A3/A10/`termine.html` ohne Summen; Lese-, Beitritts-, Austritts- und Leitungsbereich unverändert; kein `localStorage`/`innerHTML`/`window.confirm`/absolute Adresse |
| Unterlagen | `uistructure.md` Fassung 0.21 mit § 18; `docs/01` Fassung 0.13 mit `terminwahl_id` und dem `freigeben`-Weg | keine Datei außerhalb der Liste angefasst |
| Frühere Pakete bleiben | MYS-06-25 und alle früheren Pakete funktionieren unverändert | `datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, `docs/entscheidungen.md` bleiben unverändert |

**Ausgeschlossen:** keine neue Tabelle, keine Schema- oder Migrationsänderung, kein neuer Endpunkt außer dem
Feld-Nachtrag in Punkt 1, kein SignalR, kein RWI-Aufruf; keine Änderung an `datastructure.md`, `README.md`,
`abbildung-rwi.md`, `db/mys-schema.sql`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`; keine
Git-Befehle, keine fremden Server; kein Eintrag unter `scripts/`. Es entstehen **keine** neuen Tabellen, die
Aufräum-Blöcke in `tests/Mys.Tests/*.cs` bleiben unverändert. Nur bei echt offener fachlicher Frage selbst
entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf selbst
setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 341 Prüffälle grün; die neuen kommen hinzu.
Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-26**, danach Stopp.
