# Auftrag an Zoo Code

Kennung: MYS-06-21
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 21: A3 „Beitritt“ zur Initiative (M33) — Initiative am Beitrag erkennen, beitreten und austreten

Rolle: Dienst und Oberfläche in **einem** Paket — der Knopf ist ohne die Initiativenkennung am Beitrag nicht
prüfbar. Teil 20 (MYS-06-20) ist geprüft und **vollständig** übernommen: A7 „Thema“ ist auf A4/A3/A7 bedienbar,
das Antwortfeld heißt `sperreId`. **330 Prüffälle grün** (von Hermes selbst reproduziert: `dotnet build Mys.slnx`
0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 330 gesamt, 330 erfolgreich, 0 übersprungen).

Die Entscheidungen für dieses Paket stehen in **E-MYS-76**, **E-MYS-77** und **E-MYS-78** in
`docs/entscheidungen.md` — dort bereits protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: **kein „Danke“** (ohne Datenmodell, bleibt „folgt“; E-MYS-77); **keine** Ansicht A10
als eigene Seite (eigenes Paket); keine Ansicht A5; kein SignalR, keine Echtzeit, keine Installation/PWA; **kein
RWI-Aufruf und keine Änderung an der Indexkarte**; **kein neuer Endpunkt, keine neue Tabelle, keine
Schema-/Migrationsänderung**; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`; keine Änderung an `KontoEndpunkte.cs`,
`MeldeEndpunkte.cs`, `InitiativeEndpunkte.cs`, `InitiativeAblaeufe.cs`, `InitiativeRepository.cs`,
`KontaktEndpunkte.cs`, `HilfeEndpunkte.cs`, `TerminEndpunkte.cs`, `TerminwahlEndpunkte.cs`, `OrteEndpunkte.cs`,
`MetaEndpunkte.cs`, `SperreRepository.cs`, `PinnwandAblaeufe.cs`, `ThemaEndpunkte.cs`, `ThemaAblaeufe.cs`,
`ThemaRepository.cs`, `ThemaRegeln.cs`, `db/mys-schema.sql` oder anderen Dateien; keine Umbenennung vorhandener
Wege oder Antwortfelder; keine Git-Befehle, keine fremden Server.

**Vorab — genau lesen:**

- `datastructure.md` Teil 4 § 40 (`initiative`: `initiative_id`, `ursprung_beitrag_id` eindeutig, `titel`, `ziel`,
  `zustand` `aktiv`/`abgeschlossen`/`geschlossen`, `leitung_konto_id`, `ergebnis_beitrag_id`; `initiative_mitglied`:
  aktive Mitgliedschaft je `(initiative_id, konto_id)`, `gueltig_bis` leer = aktiv), § 24
  (`gespraech.initiative_id` = Gruppenraum), § 36 (Suchweg `initiative(ursprung_beitrag_id)`).
- `src/Mys.Data/InitiativeRepository.cs` (`ZuUrsprungsbeitragAsync(beitragId)`, `AktivesMitgliedAsync(initiativeId, kontoId)`)
  und `src/Mys.Data/InitiativeAblaeufe.cs` (`BeitretenAsync`, `AustretenAsync`).
- `src/Mys.Web/InitiativeEndpunkte.cs` (`POST /initiativen/{initiativeId:guid}/mitglieder` → `201`/`200` mit
  `{ initiative_id }`; `DELETE /initiativen/{initiativeId:guid}/mitglieder/{kontoId:guid}` → `204`; `403`, wenn
  `kontoId` nicht die eigene Kennung ist).
- `src/Mys.Data/BeitragVerlaufAblaeufe.cs` (`BeitragVerlaufKopf`, `VerlaufLesenAsync`, `EigenerBeitrag`,
  Muster `ThemennameAsync`) und `src/Mys.Web/BeitragEndpunkte.cs` (`EinzelbeitragAsync`, `OptionaleKontoIdAsync`,
  `SitzungKontextAus`).
- `uistructure.md` § 5.2 Punkt 7, § 5.4 Zeile 4 und der Absatz „Bedienbar sind …“, § 5.5 Zeile „Initiative“,
  § 5.7.
- `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js`, `app.js` (`window.Mys`, `Mys.API_BASIS`, `Mys.fehlerAus`).
- `tests/Mys.Tests/OberflaecheTests.cs` (`VeroeffentlichtenBeitragAnlegenAsync`, `RegistriereUndMeldeAnAsync`,
  `MitCookie`) und `tests/Mys.Tests/InitiativeEndpunktTests.cs` als Muster.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0), ohne Umnummerierung von § 4–§ 16:
   a. Kopf: **Fassung 0.17**, **Stand 27.12.2026**; Geltungsbereich unverändert lassen.
   b. § 5.2 Punkt 7: „Beitritt“ ist **bedienbar**; **nur noch** „Danke“ erscheint sichtbar-abgeschaltet mit „folgt“.
   c. § 5.4 Zeile 4 „Beitritt“ und der Absatz „Bedienbar sind …“: „Beitritt“ bedienbar nach E-MYS-76 (sendet
      `POST /api/mys/v1/initiativen/{initiative_id}/mitglieder` ohne Inhalt, `201` neu / `200` schon Mitglied;
      „Austritt“ `DELETE …/mitglieder/{konto_id}`, `204`); „Danke“ (7) bleibt „folgt“.
   d. § 5.5 Zeile „Initiative“ ausfüllen: der **Einzelbeitrag** trägt zusätzlich `initiative_id`, `initiative_titel`
      (nur wenn der Beitrag der **Ursprungsbeitrag** einer Initiative ist; sonst leer) und `initiative_mitglied`
      (Wahrheitswert, nur für den Anrufer; Gast `false`) — **keine** Konto-Kennung. Der Knopf erscheint **nur** bei
      vorhandener `initiative_id`; „Austritt“ verwendet die **eigene** `konto_id` aus `GET /api/mys/v1/konto`. Eine
      Zusage ist **kein** Beitritt (M32). Die Mitgliederliste bleibt intern (§ 15.6).
   e. § 5.7: drei neue Zustände („Beitritt gesendet (`201`/`200`)“, „Austritt vollzogen (`204`)“, „Beitritt nicht
      erlaubt (`401`/`403`/`404`/`409`)“) — Sätze und technische Codes klein darunter (M16), Muster wie die
      Zusage-Zustände.
   f. § 11 unverändert lassen (A10 hat weiterhin keinen Detailabschnitt).
2. `docs/01-mys-schnittstelle.md` — **kleine Angleichung** (E-MYS-78): Fassung **0.9**, Stand 27.12.2026. Die Zeile
   „**Beitreten**“ § 2 an die Umsetzung angleichen (keine Eingabe; Erfolg `201` neu / `200` schon Mitglied mit
   `{ initiative_id }`); die Zeile „**Beitrag lesen (Permalink)**“ um die drei neuen Felder `initiative_id`,
   `initiative_titel`, `initiative_mitglied` ergänzen. **Keine** andere Zeile ändern.
3. Dienst — `src/Mys.Data/BeitragVerlaufAblaeufe.cs` (**nur** diese Datei):
   - `BeitragVerlaufKopf` erhält zusätzlich
     `[property: JsonPropertyName("initiative_id")] Guid? InitiativeId`,
     `[property: JsonPropertyName("initiative_titel")] string? InitiativeTitel`,
     `[property: JsonPropertyName("initiative_mitglied")] bool InitiativeMitglied`.
   - `InitiativeRepository` zusätzlich einbinden. In `VerlaufLesenAsync`: `var initiative = await
     _initiativen.ZuUrsprungsbeitragAsync(kopf.BeitragId);` — ist sie vorhanden, `initiative_id` und
     `initiative_titel` setzen, sonst beide leer; `initiative_mitglied` ist `true`, wenn `leserKontoId` gesetzt ist
     **und** `AktivesMitgliedAsync(initiative.InitiativeId, leser)` einen Eintrag liefert (Gast und Nicht-Mitglied
     `false`). **Keine** Konto-Kennung im Kopf; keine Umbenennung der vorhandenen Felder.
   - Registrierung: nur **wenn nötig** `src/Mys.Data/DependencyInjection.cs` anfassen — `InitiativeRepository` und
     `InitiativeAblaeufe` sind laut MYS-06-19/20 bereits registriert; vorher prüfen, sonst unberührt lassen.
4. Oberfläche (E-MYS-76) — `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js`:
   - Der vorhandene Knopf „Beitritt“ wird **bedienbar**, **nur** wenn `initiative_id` vorhanden ist; Beschriftung
     „Beitritt“ bzw. „Austritt“ nach `initiative_mitglied`. „Beitritt“ → `POST /api/mys/v1/initiativen/{id}/mitglieder`
     (`201`/`200`); „Austritt“ → eigene `konto_id` über `GET /api/mys/v1/konto` holen, dann
     `DELETE /api/mys/v1/initiativen/{id}/mitglieder/{konto_id}` (`204`); nach Erfolg den Kopf über
     `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen. Fehlersätze mit technischem Code klein darunter (M16):
     `401` → Weiterleitung zu `/anmelden.html`; `403` → „Zum Beitreten brauchst du ein Konto mit bestätigtem Ort.“;
     `404` → „Diese Initiative gibt es nicht mehr.“; `409` → „Der Beitritt konnte nicht gespeichert werden.“.
   - Der Knopf „Danke“ bleibt sichtbar-abgeschaltet mit dem Zusatz „folgt“ und **ohne** Ziel/Aufruf.
   - **Kein** `localStorage`, **kein** `innerHTML`, **kein** `window.confirm`, keine absolute Adresse; die Helfer aus
     `app.js` (`window.Mys`) benutzen. **Keine** Änderung an `schreiben.*`, `thema.*`, `index.*`, `konto.*`.
5. `tests/Mys.Tests/OberflaecheTests.cs` (erweitern) und `tests/Mys.Tests/InitiativeEndpunktTests.cs` (**nur**
   ergänzen, nicht umbauen).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Kennung am Beitrag | ein Aushang, aus dem eine Initiative gegründet wurde → `GET /beitraege/{id}` trägt `initiative_id` und `initiative_titel` | ein gewöhnlicher Aushang ohne Initiative → beide Felder leer; eine **Antwort** trägt die Felder nicht fälschlich |
| Mitgliedschaftsfeld | ein angemeldeter Nicht-Mitglied liest → `initiative_mitglied: false`; nach dem Beitritt neu gelesen → `true` | ein **Gast** liest → `initiative_mitglied: false`; **keine** Konto-Kennung in der Antwort |
| Beitritt | `POST /initiativen/{id}/mitglieder` → `201` neu / erneut `200`; danach `initiative_mitglied: true` | ohne Sitzung → `401`; ohne bestätigten Ort → `403`; unbekannte Initiative → `404`; `geschlossen`/`abgeschlossen` → `403` |
| Austritt | `DELETE /initiativen/{id}/mitglieder/{eigene konto_id}` → `204`; danach `initiative_mitglied: false` | fremde `konto_id` im Pfad → `403`; erneuter Austritt → `204` (idempotent) |
| Oberfläche | `beitrag.html`/`beitrag.js` zeigen den Knopf nur bei `initiative_id`; `beitrag.js` trägt `'/initiativen/'` und `'/mitglieder'`; „Danke“ bleibt „folgt“ | kein `localStorage`, kein `innerHTML`, kein `window.confirm`, keine absolute Adresse; `thema.*` und `schreiben.*` unverändert |
| Unterlagen | § 5.2/§ 5.4/§ 5.5/§ 5.7 tragen `[ENT]` (E-MYS-76/77); `docs/01-mys-schnittstelle.md` Fassung 0.9 (E-MYS-78) | § 4, § 6–§ 16 bleiben inhaltlich unverändert; keine Datei außerhalb der Liste angefasst |
| Frühere Pakete bleiben | Melden (MYS-06-16), „Ich mache mit“ (MYS-06-17), „Bearbeiten“/„Löschen“ (MYS-06-18), „Blockieren“ (MYS-06-19) und „Thema“ (MYS-06-20) funktionieren unverändert | § 5.2 Punkt 7 führt weiter **nur** „Danke“ als „folgt“ |

**Ausgeschlossen:** kein „Danke“; keine A10-Seite; keine Ansicht A5; kein SignalR, keine Echtzeit, keine
Installation/PWA; kein RWI-Aufruf und keine Änderung an der Indexkarte; **kein neuer Endpunkt, keine neue Tabelle,
keine Schema-/Migrationsänderung**; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`; keine Umbenennung von Wegen oder Antwortfeldern; keine
Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor
dem Lauf selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 330 Prüffälle grün (von Hermes reproduziert:
330 gesamt, 330 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests getrennt melden. Bericht in
`BERICHT.md` mit Kennung **MYS-06-21**, danach Stopp.
