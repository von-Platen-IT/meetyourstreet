# Auftrag an Zoo Code

Kennung: MYS-06-18
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 18: A3 „Bearbeiten“ und „Löschen“ des eigenen Beitrags (M09) — mit den gebündelten Kleinigkeiten aus MYS-06-17

Rolle: Oberfläche, mit **einer** kleinen Diensterweiterung (Punkt 3). Teil 17 (MYS-06-17) ist geprüft und
**vollständig** übernommen: „Ich mache mit“ (Zusage) und die Zusageliste der Organisation sind gebaut
(`beitrag.html`/`beitrag.js`, `ZusageEintragAntwort.anzeigename`). **316 Prüffälle grün** (von Hermes
selbst reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx`
316 gesamt, 316 erfolgreich, 0 übersprungen).

Die Entscheidungen für dieses Paket stehen in **E-MYS-69** und **E-MYS-70** in `docs/entscheidungen.md` —
dort bereits protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: kein „Beitritt“, kein „Danke“, kein „Blockieren“; keine Ansicht A5, A7 oder
A10 als eigene Seite; kein SignalR, keine Echtzeit, keine Installation/PWA; keine neue Tabelle, keine
Schema- oder Migrationsänderung; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` oder `docs/01-mys-schnittstelle.md`; **keine**
Änderung an `BeitragEndpunkte.cs`, `HilfeEndpunkte.cs`, `MeldeEndpunkte.cs`, `KontoEndpunkte.cs`,
`InitiativeEndpunkte.cs`, `KontaktEndpunkte.cs` oder anderen Endpunktdateien — die vorhandenen Wege
`PATCH /api/mys/v1/beitraege/{beitrag_id}` und `DELETE /api/mys/v1/beitraege/{beitrag_id}` bestehen und
werden **nicht** angefasst; kein neuer Endpunkt, kein umbenannter Weg und kein umbenanntes Antwortfeld;
kein RWI-Aufruf, keine Git-Befehle, keine fremden Server.

**Vorab — genau lesen:**

- `uistructure.md` § 5.2 Punkte 5 und 7, § 5.4 Zeile 9 und der Absatz „Bedienbar sind …“, § 5.5, § 5.6,
  § 5.7, § 12 (Muster für Textfeld und Zustände), § 15.6 (keine Konto-Kennung anzeigen).
- `docs/entscheidungen.md` **E-MYS-69**, E-MYS-70, E-MYS-39, E-MYS-40.
- `src/Mys.Web/BeitragEndpunkte.cs` (`BearbeitenAsync` PATCH mit `{ text }` → `200` mit `beitrag_id`,
  `zustand`, `bearbeitet_am`; `LoeschenAsync` DELETE → `204`, auch bei RWI-Ausfall), 
  `src/Mys.Data/BeitragVerlaufAblaeufe.cs` (`BeitragVerlaufKopf`, `VerlaufLesenAsync` mit `leserKontoId`
  und `kopf.VerfasserKontoId`), `src/Mys.Data/BeitragRepository.cs` (`VerlaufAsync`).
- `src/Mys.Web/wwwroot/beitrag.html`/`beitrag.js` (Muster: Zustände, Fehlersatz mit technischem Code,
  Helfer aus `app.js`), `schreiben.html`/`schreiben.js` (Muster für Textfeld und Absenden), `app.css`.
- `tests/Mys.Tests/OberflaecheTests.cs` (`BeitragsseiteZusagenUndZusagelisteNurFuerVerfasser`,
  `VeroeffentlichtenBeitragAnlegenAsync`, `RegistriereUndMeldeAnAsync`, `MitCookie` als Muster),
  `tests/Mys.Tests/BeitragVerlaufEndpunktTests.cs` (Felder des Einzelbeitrags),
  `tests/Mys.Tests/BeitragBearbeitenEndpunktTests.cs`, `tests/Mys.Tests/BeitragLoeschenEndpunktTests.cs`.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), ohne Umnummerierung von § 4–15:
   a. Kopf: **Fassung 0.14**, **Stand 27.12.2026**; Geltungsbereich unverändert lassen.
   b. § 5.2 Punkt 5: „Bearbeiten“/„Löschen“ **nur beim eigenen Aushang** und dort **bedienbar** beschreiben;
      § 5.2 Punkt 7: beide aus der Reihe der sichtbar-abgeschalteten Aktionen herausnehmen.
   c. § 5.2 Punkt 7 und § 5.4, Absatz „Bedienbar sind …“: **„Melden“ als bedienbar** führen (so seit
      MYS-06-16, `beitrag.html` Knopf „Meldung senden“); „Blockieren“ bleibt sichtbar-abgeschaltet mit
      „folgt“ (gebündelte Kleinigkeit aus MYS-06-17).
   d. § 5.4 Zeile 9 und der Absatz „Bedienbar sind …“: „Bearbeiten“
      (`PATCH /api/mys/v1/beitraege/{beitrag_id}` mit `{ text }`, `200` mit `bearbeitet_am`) und „Löschen“
      (`DELETE /api/mys/v1/beitraege/{beitrag_id}`, `204`) als bedienbar beschreiben, **nur** beim eigenen
      Aushang sichtbar; ohne bestätigte Ortszugehörigkeit bleiben beide erlaubt (E-MYS-39, E-MYS-40);
      „Danke“ und „Blockieren“ bleiben „folgt“ (E-MYS-69 `[ENT]`).
   e. § 5.5 „Beitrag“: das neue Feld **`eigener_beitrag`** (Wahrheitswert) des Einzelbeitrags nennen; es
      dient nur der Anzeige, geprüft wird im Dienst (V4). Neue Zeile „Bearbeiten“/„Löschen“ mit Wegen,
      Codes und Antwortfeldern.
   f. § 5.6: „Bearbeiten“/„Löschen“ nur beim eigenen Aushang; ein Dritter erhält `403`.
   g. § 5.7: neue Zustände „Änderung gesendet (`200`)“, „Beitrag gelöscht (`204`)“, „nicht erlaubt
      (`401`/`403`/`404`)“ und „Löschen bei RWI-Ausfall (`204`, Widerruf folgt später)“.
   h. § 5.7: ein Satz nach E-MYS-70 — nach dem Neuladen beginnt der Zusage-Knopf wieder als „Ich mache
      mit“; ein erneuter Griff antwortet `200` (keine zweite Zusage), **kein** Merker im `localStorage`.
2. `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js` — „Bearbeiten“ und „Löschen“ bedienbar machen
   (Punkt 2 aus E-MYS-69):
   - **Nur beim eigenen Aushang** (`beitrag.eigener_beitrag === true`): die beiden Knöpfe werden bedienbar;
     sonst erscheinen sie **nicht**. „Beitritt“, „Danke“ und „Blockieren“ bleiben unverändert
     `disabled`/`aria-disabled` mit „folgt“.
   - **Bearbeiten:** Textfeld (10–2.000 Zeichen, mit dem vorhandenen Text vorbelegt) und Knopf „Änderung
     senden“ → `PATCH /api/mys/v1/beitraege/{beitrag_id}` mit `{ text }`; `200` → Kopf über
     `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen, Bearbeitungsbereich schließen, Meldung „Deine
     Änderung ist gespeichert.“; `400` → „Der Text muss zwischen 10 und 2000 Zeichen lang sein.“; `403` →
     „Nur der Verfasser darf seinen Beitrag bearbeiten.“; `404` → „Diesen Beitrag gibt es nicht oder er
     ist nicht mehr sichtbar.“; `401` → `/anmelden.html`; jeder Fehler als Satz in einfacher Sprache mit
     technischem Code klein darunter (M16). Keine Ortsprüfung im Browser (E-MYS-40).
   - **Löschen:** Rückfrage **in der Seite** („Wirklich löschen?“ mit „Ja, löschen“ und „Abbrechen“;
     **kein** `window.confirm`) → `DELETE /api/mys/v1/beitraege/{beitrag_id}`; `204` → zurück zur
     Nachbarschaft (`window.location.assign('/')`); `403` → „Nur der Verfasser darf seinen Beitrag
     löschen.“; `404`/`401` wie oben.
   - Kein `innerHTML` mit Fremdtext, kein `x-html`, kein `http://`/`https://`, kein Passwort und kein
     Token im lokalen Speicher; **kein neuer Eintrag** im `localStorage` (nur Ort und Thema wie bisher);
     Helfer aus `app.js` (`window.Mys`) benutzen, nicht doppelt schreiben.
3. `src/Mys.Data/BeitragVerlaufAblaeufe.cs` — **kleine Diensterweiterung**: `BeitragVerlaufKopf` erhält
   zusätzlich `bool EigenerBeitrag` mit `[property: JsonPropertyName("eigener_beitrag")]` (Schreibweise
   wie die übrigen Felder dieses Datensatzes); `VerlaufLesenAsync` füllt es aus
   `leserKontoId == kopf.VerfasserKontoId` und `false`, wenn `leserKontoId` leer ist. Kein Feld wird
   umbenannt, kein Weg geändert, kein neuer Endpunkt, keine Tabelle, keine Schemaänderung. Die Antwort
   trägt weiterhin **keine** Konto-Kennung.
4. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an den
   Aufräum-Blöcken der übrigen Testdateien): ein Prüffall
   „BeitragsseiteBearbeitenUndLoeschenNurFuerVerfasser“: `beitrag.js` trägt `'PATCH'`, `'DELETE'` und den
   Pfad `/beitraege/`; der Einzelbeitrag trägt für den Verfasser `eigener_beitrag: true`, für einen
   Dritten `false`; `PATCH` ohne Sitzung → `401`; fremder Beitrag → `403`; eigener Beitrag mit gültigem
   Text → `200` mit `bearbeitet_am`; `DELETE` des eigenen → `204`; fremder → `403`. Die vorhandenen
   316 Prüffälle bleiben grün; falls ein vorhandener Prüffall die Felder des Einzelbeitrags aufzählt,
   darf er um `eigener_beitrag` ergänzt werden — sonst nichts.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bearbeiten | der Verfasser ändert seinen Text → `200`, der Kopf zeigt den neuen Text und „bearbeitet“ | ein Dritter → `403`; Text unter 10 oder über 2.000 Zeichen → `400`; ohne Sitzung → `401`; ohne bestätigten Ort → `200` (E-MYS-40) |
| Löschen | der Verfasser bestätigt die Rückfrage → `204`, Rückkehr zur Nachbarschaft | ein Dritter → `403`; zweites Löschen bleibt `204` ohne weitere Änderung; ohne Sitzung → `401` |
| Sichtbarkeit | „Bearbeiten“/„Löschen“ erscheinen **nur** beim eigenen Aushang (`eigener_beitrag: true`) | Gast und Dritter sehen die beiden Knöpfe **nicht**; „Beitritt“, „Danke“ und „Blockieren“ bleiben `disabled`/`aria-disabled` mit „folgt“ |
| Felder | die Antwort bindet `eigener_beitrag`; `BeitragBearbeitenAntwort` trägt `beitrag_id`, `zustand`, `bearbeitet_am` | keine Konto-Kennung in der Antwort; kein Feld umbenannt; kein neuer Endpunkt |
| Melden bleibt | der Meldebereich aus MYS-06-16 und „Ich mache mit“ aus MYS-06-17 funktionieren unverändert | § 5.2 Punkt 7 und § 5.4 nennen „Melden“ bedienbar und „Blockieren“ weiter „folgt“ |
| Unterlagen | § 5 nennt „Bearbeiten“/„Löschen“ als bedienbar und trägt `[ENT]` (E-MYS-69, E-MYS-70); Kopf trägt Fassung 0.14, Stand 27.12.2026 | § 4 und § 6–§ 15 bleiben inhaltlich unverändert; kein Endpunkt und kein Antwortfeld umbenannt |

**Ausgeschlossen:** kein „Beitritt“, kein „Danke“, kein „Blockieren“; keine Ansicht A5, A7 oder A10 als
eigene Seite; kein Anlegen eines Beitrags aus A3 heraus; kein SignalR, keine Echtzeit, keine
Installation/PWA; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` oder `docs/01-mys-schnittstelle.md`; keine neue
Tabelle, keine Schema- oder Migrationsänderung; keine Änderung an `BeitragEndpunkte.cs`,
`HilfeEndpunkte.cs`, `MeldeEndpunkte.cs`, `KontoEndpunkte.cs`, `InitiativeEndpunkte.cs`,
`KontaktEndpunkte.cs` oder anderen Endpunktdateien; keine Umbenennung von Wegen oder Antwortfeldern;
kein RWI-Aufruf, keine Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher Frage selbst
entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 316 Prüffälle grün (von Hermes
reproduziert: 316 gesamt, 316 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-18**, danach Stopp.
