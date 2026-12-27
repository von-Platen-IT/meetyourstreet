# Auftrag an Zoo Code

Kennung: MYS-06-22
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 22: A3 „Initiative gründen“ (M33, Teil 1) — der Verfasser macht aus seinem Aushang eine Initiative

Rolle: Dienst und Oberfläche in **einem** Paket — der Knopf ist ohne den vorhandenen Endpunkt nicht prüfbar.
Teil 21 (MYS-06-21) ist geprüft und **vollständig** übernommen: A3 „Beitritt“ ist bedienbar, der Einzelbeitrag
trägt `initiative_id`, `initiative_titel` und `initiative_mitglied`. **332 Prüffälle grün** (von Hermes selbst
reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 332 gesamt, 332
erfolgreich, 0 übersprungen).

Die Entscheidungen für dieses Paket stehen in **E-MYS-79** und **E-MYS-80** in `docs/entscheidungen.md` — dort
bereits protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: **kein „Danke“** (bleibt „folgt“; E-MYS-77); **keine** Ansicht A10 als eigene Seite
und **kein** neuer Lese-Endpunkt `GET /api/mys/v1/initiativen/{id}` (eigenes Paket); **kein** Verweis auf
`/initiative.html` (E-MYS-80); keine Ansicht A5; kein Gruppenraum, keine Terminwahl, kein Ergebnis, kein
`abschliessen`/`weiterfuehren`, keine Titel-/Zieländerung; kein SignalR, keine Echtzeit, keine Installation/PWA;
**kein RWI-Aufruf und keine Änderung an der Indexkarte**; **kein neuer Endpunkt, keine neue Tabelle, keine
Schema-/Migrationsänderung**; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`, `docs/01-mys-schnittstelle.md`; keine Änderung an
`KontoEndpunkte.cs`, `MeldeEndpunkte.cs`, `InitiativeEndpunkte.cs`, `InitiativeAblaeufe.cs`,
`InitiativeRepository.cs`, `InitiativeRegeln.cs`, `KontaktEndpunkte.cs`, `HilfeEndpunkte.cs`,
`TerminEndpunkte.cs`, `TerminwahlEndpunkte.cs`, `OrteEndpunkte.cs`, `MetaEndpunkte.cs`, `BeitragEndpunkte.cs`,
`BeitragVerlaufAblaeufe.cs`, `BeitragAblaeufe.cs`, `BeitragRepository.cs`, `SperreRepository.cs`,
`PinnwandAblaeufe.cs`, `ThemaEndpunkte.cs`, `ThemaAblaeufe.cs`, `ThemaRepository.cs`, `ThemaRegeln.cs`,
`db/mys-schema.sql` oder anderen Dateien; keine Umbenennung vorhandener Wege oder Antwortfelder; keine
Git-Befehle, keine fremden Server.

**Vorab — genau lesen:**

- `src/Mys.Web/InitiativeEndpunkte.cs` (`GruendenAsync`, Zeilen 65–104): `POST /api/mys/v1/initiativen` mit
  `{ ursprung_beitrag_id, titel, ziel }`; `ursprung_beitrag_id` ist Pflicht (`400` sonst); Erfolg `201` neu /
  `200` besteht schon, beide mit `{ initiative_id }`; `404` unbekannter Beitrag; `403` „nur aus einem **eigenen,
  veröffentlichten** Beitrag“; `409` Konflikt. Der Endpunkt steht bereits vollständig — **nicht** ändern.
- `src/Mys.Data/InitiativeAblaeufe.cs` (`GruendenAsync`, Zeilen 44–113, `VorschlagAusBeitrag`): leerer `titel`
  bzw. leeres `ziel` wird durch den Vorschlag ersetzt (erste Zeile des Aushangtextes, höchstens 120 Zeichen);
  `InitiativeRegeln.TitelZielGueltig` verlangt **beide** nicht leer; die Leitung wird **erstes Mitglied** und
  der Gruppenraum entsteht; erneuter Aufruf je Ursprungsbeitrag ist idempotent (`200`).
- `src/Mys.Web/BeitragEndpunkte.cs` (`EinzelbeitragAsync`, `OptionaleKontoIdAsync`, `SitzungKontextAus`).
- `uistructure.md` § 5.2 Punkt 7, § 5.4 (Zeilen 3a, 4 und der Absatz „Bedienbar sind …“), § 5.5 (Zeile
  „Initiative“), § 5.6, § 5.7.
- `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js`, `app.js` (`window.Mys`, `Mys.API_BASIS`, `Mys.fehlerAus`).
- `tests/Mys.Tests/OberflaecheTests.cs` (`VeroeffentlichtenBeitragAnlegenAsync`, `RegistriereUndMeldeAnAsync`,
  `MitCookie`, `BeitrittOberflaeche_A3`) und `tests/Mys.Tests/InitiativeEndpunktTests.cs`
  (`GruendenNurEigenerVeroeffentlichterBeitragUndIdempotent`) als Muster.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0), ohne Umnummerierung von § 4–§ 16:
   a. Kopf: **Fassung 0.18**, **Stand 27.12.2026**; Geltungsbereich unverändert lassen.
   b. § 5.2 Punkt 7: „Initiative gründen“ als bedienbare Aktion aufnehmen (nur eigener Aushang ohne
      `initiative_id`); **nur noch** „Danke“ erscheint sichtbar-abgeschaltet mit „folgt“.
   c. § 5.4: neue Zeile **4a** „Initiative gründen“ direkt nach Zeile 4 — nur beim eigenen Aushang
      (`eigener_beitrag: true`) und **nur** ohne vorhandene `initiative_id`; Formular in der Seite mit zwei
      freiwilligen Feldern „Titel“ und „Ziel“ (vorbelegt mit dem Vorschlag); sendet
      `POST /api/mys/v1/initiativen` mit `{ ursprung_beitrag_id, titel, ziel }`, `201` neu / `200` besteht
      schon, beide `{ initiative_id }`; `400` ohne `ursprung_beitrag_id`, `401` ohne Sitzung, `403` fremder oder
      unveröffentlichter Beitrag bzw. leerer Titel/leeres Ziel, `404` unbekannter Beitrag, `409` Konflikt
      (E-MYS-79 `[ENT]`); den Absatz „Bedienbar sind …“ um „Initiative gründen“ ergänzen.
   d. § 5.5 Zeile „Initiative“: der Weg zum Gründen ergänzen; `initiative_titel` wird auf A3 als **Text**
      gezeigt, **kein** Verweis auf `/initiative.html` (E-MYS-80 `[ENT]`).
   e. § 5.7: zwei neue Zustände („Initiative gegründet (`201`/`200`)“, „Initiative nicht gegründet
      (`400`/`401`/`403`/`404`/`409`)“) — Sätze und technische Codes klein darunter (M16), Muster wie die
      Zusage- und Beitritt-Zustände.
   f. § 11 und § 16 unverändert lassen (A10 hat weiterhin keinen Detailabschnitt).
2. Oberfläche (E-MYS-79) — `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js`:
   - Neuer Knopf „Initiative gründen“, **nur** sichtbar bei `beitrag.eigener_beitrag === true` **und** ohne
     `beitrag.initiative_id`.
   - Ein kleines Formular **in der Seite** (kein `window.confirm`, keine neue Seite) mit zwei freiwilligen
     Feldern „Titel“ und „Ziel“, vorbelegt mit dem Vorschlag (erste Zeile des Aushangtextes, höchstens 120
     Zeichen), den Knöpfen „Initiative gründen“ und „Abbrechen“ und dem Hinweis „Öffentlich sichtbar wird nur
     der Aushang; die Gruppe bleibt intern.“
   - Senden: `POST /api/mys/v1/initiativen` mit `{ ursprung_beitrag_id: beitragId, titel, ziel }`; `201`/`200`
     → Meldung „Die Initiative ist angelegt.“, Formular geschlossen, Kopf über
     `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen (`verlaufLaden(true)`); `initiative_titel` erscheint
     als Text, der Knopf „Beitritt“ wird bedienbar. Fehlersätze mit technischem Code klein darunter (M16):
     `401` → Weiterleitung zu `/anmelden.html`; `403` → „Eine Initiative entsteht nur aus deinem eigenen,
     veröffentlichten Aushang.“; `404` → „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“;
     `409` → „Die Initiative konnte nicht eindeutig angelegt werden.“; `400` → „Für die Initiative brauchst du
     einen Titel und ein Ziel.“.
   - Der Knopf „Danke“ bleibt sichtbar-abgeschaltet mit dem Zusatz „folgt“ und **ohne** Ziel/Aufruf.
   - **Kein** `localStorage`, **kein** `innerHTML`, **kein** `window.confirm`, keine absolute Adresse; die
     Helfer aus `app.js` (`window.Mys`) benutzen. **Keine** Änderung an `schreiben.*`, `thema.*`, `index.*`,
     `konto.*`; die Wege „Antworten“, „Ich mache mit“, „Beitritt“, „Melden“, „Blockieren“, „Bearbeiten“ und
     „Löschen“ bleiben unverändert.
3. `tests/Mys.Tests/OberflaecheTests.cs` (erweitern) und `tests/Mys.Tests/InitiativeEndpunktTests.cs`
   (**nur** ergänzen, nicht umbauen): je ein Prüffall für den Oberflächenweg und für den Endpunkt, mit Beispiel
   und Gegenbeispiel. Keine neue Tabelle — ein Eintrag in den Aufräum-Blöcken ist **nicht** nötig.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Gründen | der Verfasser ruft `POST /initiativen` mit seiner `ursprung_beitrag_id` → `201` mit `initiative_id`; erneut → `200` mit derselben `initiative_id` | fremder Beitrag → `403`; eigener **Entwurf** → `403`; unbekannter Beitrag → `404`; ohne Sitzung → `401`; ohne `ursprung_beitrag_id` → `400` |
| Vorschlag | leeres `titel` und leeres `ziel` → der Dienst setzt für **beide** die erste Zeile des Aushangtextes (höchstens 120 Zeichen) | leerer Aushangtext und leere Felder → `403` (Titel/Ziel ungültig); ein gefülltes Feld bleibt unverändert |
| Oberfläche | `beitrag.html`/`beitrag.js` zeigen „Initiative gründen“ nur bei `eigener_beitrag` **und** ohne `initiative_id`; `beitrag.js` trägt `'/initiativen'` und `'ursprung_beitrag_id'`; nach `201` erscheint `initiative_titel` als Text und „Beitritt“ wird bedienbar | kein Verweis auf `/initiative.html`; kein `localStorage`, kein `innerHTML`, kein `window.confirm`, keine absolute Adresse; `thema.*` und `schreiben.*` unverändert; „Danke“ bleibt „folgt“ |
| Unterlagen | § 5.2/§ 5.4/§ 5.5/§ 5.7 tragen `[ENT]` (E-MYS-79/80); Kopf Fassung 0.18 | § 4, § 6–§ 16 bleiben inhaltlich unverändert; keine Datei außerhalb der Liste angefasst |
| Frühere Pakete bleiben | Melden (MYS-06-16), „Ich mache mit“ (MYS-06-17), „Bearbeiten“/„Löschen“ (MYS-06-18), „Blockieren“ (MYS-06-19), „Thema“ (MYS-06-20) und „Beitritt“ (MYS-06-21) funktionieren unverändert | § 5.2 Punkt 7 führt weiter **nur** „Danke“ als „folgt“ |

**Ausgeschlossen:** kein „Danke“; keine A10-Seite und kein `GET /initiativen/{id}`; kein Verweis auf
`/initiative.html`; keine Ansicht A5; kein Gruppenraum, keine Terminwahl, kein Ergebnis,
`abschliessen`/`weiterfuehren` oder Titel-/Zieländerung; kein SignalR, keine Echtzeit, keine Installation/PWA;
kein RWI-Aufruf und keine Änderung an der Indexkarte; **kein neuer Endpunkt, keine neue Tabelle, keine
Schema-/Migrationsänderung**; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`, `docs/01-mys-schnittstelle.md`; keine Umbenennung von
Wegen oder Antwortfeldern; keine Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher Frage selbst
entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort —
vor dem Lauf selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 332 Prüffälle grün (von Hermes
reproduziert: 332 gesamt, 332 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests getrennt
melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-22**, danach Stopp.
