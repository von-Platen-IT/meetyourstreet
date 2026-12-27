# Auftrag an Zoo Code

Kennung: MYS-06-17
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 17: A3 „Ich mache mit“ (Zusage, M32) und die Zusageliste der Organisation — der öffentliche Teil von A10 „Gemeinsam aktiv“

Rolle: Oberfläche, mit **einer** kleinen Diensterweiterung (Punkt 3). Teil 16 (MYS-06-16) ist geprüft und
**vollständig** übernommen: A9 „Moderation“ ist gebaut (`moderation.html`/`moderation.js`), „Melden“ auf A3
ist bedienbar, und die gebündelte Kleinigkeit aus § 11 ist erledigt. **315 Prüffälle grün** (von Hermes
selbst reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx`
315 gesamt, 315 erfolgreich, 0 übersprungen).

Die Entscheidung für dieses Paket steht in **E-MYS-68** in `docs/entscheidungen.md` — dort bereits
protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: keine Ansicht A5, A7 oder A10 als eigene Seite; kein „Beitritt“, kein „Danke“,
kein „Blockieren“; kein SignalR, keine Echtzeit, keine Installation/PWA; keine neue Tabelle, keine
Schema- oder Migrationsänderung; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`; **keine** Änderung an `MeldeEndpunkte.cs`,
`KontoEndpunkte.cs`, `BeitragEndpunkte.cs`, `InitiativeEndpunkte.cs`, `KontaktEndpunkte.cs` oder anderen
Endpunktdateien — **nur** `src/Mys.Web/HilfeEndpunkte.cs` darf um das Feld `anzeigename` erweitert werden
(Punkt 3); kein neuer Endpunkt, kein umbenannter Weg und kein umbenanntes Antwortfeld; kein RWI-Aufruf,
keine Git-Befehle, keine fremden Server.

**Vorab — genau lesen:**

- `uistructure.md` § 2.1 (Bereichsleiste), § 3 (Zeile A3), § 5 (A3 Detail, besonders § 5.2 Punkte 5–7,
  § 5.4 Zeile 3 und der Absatz „Bedienbar sind …“, § 5.5 „Zusage“, § 5.6, § 5.7, § 5.8), § 8
  (gemeinsame Zustände), § 9 (Gegenproben 1 und 4), § 11 und § 15 (Muster für einen Detailabschnitt).
- `docs/entscheidungen.md` **E-MYS-68**, E-MYS-31, E-MYS-32; `docs/01-mys-schnittstelle.md` § 2 (Zeilen
  „Zusagen“, „Zusage zurücknehmen“, „Zusageliste“) und § 5 (Rollen).
- `src/Mys.Web/HilfeEndpunkte.cs` (`ZusagenAsync`, `ZusageZuruecknehmenAsync`, `ZusagelisteAsync`,
  `ZusageEintragAntwort`, `Mappe`), `src/Mys.Core/ZusageRegeln.cs`,
  `src/Mys.Data/ZusageRepository.cs`, `src/Mys.Data/ZusageAblaeufe.cs` (`ZusagenAsync`,
  `ZusagelisteAsync`), `src/Mys.Data/BeitragVerlaufAblaeufe.cs` (`AnzeigenameAsync` als Muster).
- `src/Mys.Web/wwwroot/beitrag.html`/`beitrag.js` (der abgeschaltete Knopf „Ich mache mit“, Muster für
  Zustände und Fehlersatz), `termine.html`/`termine.js` (Muster: Kopf, Zustände, Helfer aus `app.js`),
  `app.js` (Helfer unter `window.Mys`), `app.css`.
- `tests/Mys.Tests/OberflaecheTests.cs` (`EigenePfade`,
  `ModerationsseiteWirdAusgeliefertUndMeldeeingangNurFuerModerator` als Muster),
  `tests/Mys.Tests/HilfeEndpunktTests.cs` (`ZusageUndZusageliste` als Muster).

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), ohne Umnummerierung von § 4–15:
   a. Kopf: **Fassung 0.13**, **Stand 27.12.2026**; Geltungsbereich unverändert lassen.
   b. § 5.2 Punkt 7 und § 5.4 (Zeile 3 und der Absatz „Bedienbar sind …“): „Ich mache mit“ aus der Reihe
      der sichtbar-abgeschalteten Aktionen herausnehmen und als **bedienbar** beschreiben; die übrigen
      Aktionen bleiben „folgt“.
   c. § 5.4: „Ich mache mit“ als eigener Weg aufnehmen — `POST /api/mys/v1/beitraege/{beitrag_id}/zusagen`
      ohne Inhalt, `201` neu / `200` schon zugesagt; Rücknahme `DELETE /api/mys/v1/beitraege/{beitrag_id}/zusagen`,
      `204`; erscheint bei allen veröffentlichten Aushängen **außer** den Arten „Gesuch“ und „Warnung“
      (E-MYS-68 `[ENT]`); eine Zusage ist kein Beitritt und öffnet weder Gruppe noch Privatgespräch.
   d. § 5.5 „Zusage“: die genauen Wege und Antwortfelder nennen (`GET /api/mys/v1/beitraege/{beitrag_id}/zusagen`
      → Liste mit `zusageId`, `beitragId`, `kontoId`, `zustand`, `zugesagtAm`, `zurueckgezogenAm` und
      **`anzeigename`**); die Ansicht zeigt Anzeigename und Zeit, **keine** Konto-Kennung.
   e. § 5.6/§ 5.7: „nur die Organisation (Verfasser) sieht die Zusageliste“; Zustände „Zusage gesendet“
      (`201`/`200`), „Zusage zurückgenommen“ (`204`), `401` → A1, `403` → Hinweis, `404` → „Diesen Beitrag
      gibt es nicht oder er ist nicht mehr sichtbar.“
2. `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js` — „Ich mache mit“ bedienbar machen (Punkt 1 aus
   E-MYS-68): bei allen Arten **außer** „Gesuch“ und „Warnung“; ein Griff sendet
   `POST /api/mys/v1/beitraege/{beitrag_id}/zusagen` ohne Inhalt; `201`/`200` → der Knopf wird zu
   „Zusage zurücknehmen“ (`DELETE`, `204`); `401` → `/anmelden.html`; `403` → „Zum Mitmachen brauchst du
   ein Konto mit bestätigtem Ort.“; jeder Fehler als Satz in einfacher Sprache mit technischem Code klein
   darunter (M16). **Bereich der Organisation:** `GET /api/mys/v1/beitraege/{beitrag_id}/zusagen`;
   `200` → Liste mit Anzeigename und Zeit (`Mys.zeitText`); `403` → der Bereich bleibt **verborgen** (der
   Dienst entscheidet); `404` → wie „Beitrag nicht gefunden“. Kein `innerHTML` mit Fremdtext, kein
   `x-html`, kein `http://`/`https://`, kein Passwort und kein Token im lokalen Speicher (nur Ort und Thema
   wie bisher); Helfer aus `app.js` (`window.Mys`) benutzen, nicht doppelt schreiben. „Beitritt“, „Danke“,
   „Blockieren“, „Bearbeiten“ und „Löschen“ bleiben unverändert `disabled`/`aria-disabled` mit „folgt“.
3. `src/Mys.Web/HilfeEndpunkte.cs` — **kleine Diensterweiterung**: `ZusageEintragAntwort` erhält zusätzlich
   `string? Anzeigename` (camelCase `anzeigename`, wie bei `BeitragVerlaufKopf`); `Mappe` füllt es.
   Kein Feld wird umbenannt, kein Weg geändert, kein neuer Endpunkt, keine Tabelle, keine Schemaänderung.
   Den Namen darf `src/Mys.Data/ZusageAblaeufe.cs` nach dem Muster von `BeitragVerlaufAblaeufe.AnzeigenameAsync`
   über den `KontoRepository` ergänzen (oder `ZusageRepository.ZusagelisteAsync` per JOIN auf `konto.anzeigename`
   erweitern) — Regelwerk **nicht** doppelt schreiben (V2). Nur `zugesagt`-Zeilen erscheinen (wie bisher).
4. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an den
   Aufräum-Blöcken der übrigen Testdateien): ein Prüffall
   „BeitragsseiteZusagenUndZusagelisteNurFuerVerfasser“: `beitrag.js` trägt `/zusagen`;
   `GET /api/mys/v1/beitraege/{beitragId}/zusagen` ohne Sitzung → `401`; mit einem Konto **ohne**
   bestätigte Ortszugehörigkeit → `403`; der Verfasser → `200` mit `anzeigename`; ein Dritter → `403`.
   Die vorhandenen 315 Prüffälle bleiben grün.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Zusage | „Ich mache mit“ sendet `POST /beitraege/{id}/zusagen` → `201`, der Knopf wird zu „Zusage zurücknehmen“ | zweimaliges Senden erzeugt keine zweite Zusage; `DELETE` zweimal → `204`; ohne bestätigten Ort → `403`; ohne Sitzung → `401` |
| Arten | die Aktion erscheint bei „Frage“, „Biete“, „Verschenke“, „Termin“, „Nachricht“, „Verloren/Gefunden“ | bei „Gesuch“ (dort „Ich helfe“) und „Warnung“ erscheint sie **nicht** |
| Zusageliste | der Verfasser sieht Anzeigename und Zeit (`200`) | ein Dritter erhält `403` und sieht keine Namen und keine Kennungen |
| Felder | die Liste bindet `anzeigename`, `zugesagtAm`, `zustand` | keine Konto-Kennung wird angezeigt; kein Feld umbenannt; kein neuer Endpunkt |
| Melden bleibt | der Meldebereich aus MYS-06-16 funktioniert unverändert | „Beitritt“, „Danke“, „Blockieren“, „Bearbeiten“, „Löschen“ bleiben `disabled`/`aria-disabled` mit „folgt“ |
| Unterlagen | § 5 nennt „Ich mache mit“ als bedienbar und trägt `[ENT]` (E-MYS-68); Kopf trägt Fassung 0.13, Stand 27.12.2026 | § 4 und § 6–§ 15 bleiben inhaltlich unverändert; kein Endpunkt und kein Antwortfeld umbenannt |

**Ausgeschlossen:** keine Ansicht A5, A7, A10 als eigene Seite; kein Anlegen, Bearbeiten oder Löschen von
Beiträgen aus A3 heraus; kein „Beitritt“, kein „Danke“, kein „Blockieren“; kein SignalR, keine Echtzeit,
keine Installation/PWA; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`; keine neue Tabelle, keine Schema- oder
Migrationsänderung; keine Änderung an `MeldeEndpunkte.cs`, `KontoEndpunkte.cs`, `BeitragEndpunkte.cs`,
`InitiativeEndpunkte.cs`, `KontaktEndpunkte.cs` oder anderen Endpunktdateien; keine Umbenennung von Wegen
oder Antwortfeldern; kein RWI-Aufruf, keine Git-Befehle, keine fremden Server. Nur bei echt offener
fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 315 Prüffälle grün (von Hermes
reproduziert: 315 gesamt, 315 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-17**, danach Stopp.
