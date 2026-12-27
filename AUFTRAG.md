# Auftrag an Zoo Code

Kennung: MYS-06-20
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 20: A7 „Thema" (M14) — Thema beim Anlegen und Bearbeiten zuordnen, Themenseite lesen

Rolle: Datenhaltung, Dienst und Oberfläche in **einem** Paket — die Zuordnung ist ohne die sichtbare
Themenseite nicht prüfbar. Teil 19 (MYS-06-19) ist geprüft und **vollständig** übernommen: „Blockieren“ ist
auf A3 bedienbar, der Dienst löst den Verfasser über `bezugBeitragId` auf. **318 Prüffälle grün** (von Hermes
selbst reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx`
318 gesamt, 318 erfolgreich, 0 übersprungen).

Die Entscheidungen für dieses Paket stehen in **E-MYS-73**, **E-MYS-74** und **E-MYS-75** in
`docs/entscheidungen.md` — dort bereits protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: kein „Danke“, kein „Beitritt“; keine Ansicht A5 oder A10 als eigene Seite;
kein SignalR, keine Echtzeit, keine Installation/PWA; **kein RWI-Aufruf und keine Änderung an der
Indexkarte** (E-MYS-75); keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` oder `docs/01-mys-schnittstelle.md`; keine Änderung
an `MeldeEndpunkte.cs`, `KontoEndpunkte.cs`, `InitiativeEndpunkte.cs`, `KontaktEndpunkte.cs`,
`HilfeEndpunkte.cs`, `TerminEndpunkte.cs`, `TerminwahlEndpunkte.cs`, `OrteEndpunkte.cs`,
`MetaEndpunkte.cs`, `SperreRepository.cs`, `PinnwandAblaeufe.cs` oder anderen Dateien; keine Umbenennung
vorhandener Wege oder Antwortfelder; keine Git-Befehle, keine fremden Server.

**Vorab — genau lesen:**

- `datastructure.md` § 27 (Tabelle `thema`: `thema_id`, `name`, `name_normalisiert` eindeutig, `erstellt_am`,
  `erstellt_von_konto_id`, `zustand`), § 26 (`beitrag.thema_id`), § 5.3/§ 6.1 (Suchwege: Bündel über alle
  Orte über `beitrag(thema_id, veroeffentlicht_am, beitrag_id)`; Suche über `thema(name_normalisiert)`).
- `docs/01-mys-schnittstelle.md` § 2 (M14: „Vorgang Anlegen/Bearbeiten mit Thema; reine Ansicht A7“).
- `uistructure.md` § 3 (A7), § 5.2/§ 5.4/§ 5.5/§ 5.7 (A3), § 11, § 12 (A4).
- `src/Mys.Web/BeitragEndpunkte.cs` (`BeitragAnlegenAnfrage`, `BeitragAnlegenAntwort`,
  `BeitragBearbeitenAnfrage`, `AnlegenAsync`, `BearbeitenAsync`, `EinzelbeitragAsync`),
  `src/Mys.Data/BeitragRepository.cs` (INSERT mit `thema_id`), `src/Mys.Data/BeitragVerlaufAblaeufe.cs`
  (`BeitragVerlaufKopf`), `src/Mys.Data/PinnwandAblaeufe.cs` (`PinnwandZeile` als Muster einer Listenzeile).
- `src/Mys.Web/wwwroot/schreiben.html`/`schreiben.js`, `beitrag.html`/`beitrag.js`, `app.js` (`window.Mys`,
  `Mys.API_BASIS`, `Mys.fehlerAus`, `Mys.zeitText`), `app.css`.
- `db/mys-schema.sql` (die Tabelle `thema` **fehlt** dort; `beitrag.thema_id` ist vorhanden),
  `tests/Mys.Tests/*.cs` (Aufräum-Blöcke), `tests/Mys.Tests/BeitragEndpunktTests.cs`,
  `tests/Mys.Tests/OberflaecheTests.cs` (`VeroeffentlichtenBeitragAnlegenAsync`,
  `RegistriereUndMeldeAnAsync`, `MitCookie`) als Muster.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), ohne Umnummerierung von § 4–§ 15:
   a. Kopf: **Fassung 0.16**, **Stand 27.12.2026**; Geltungsbereich unverändert lassen.
   b. § 3: in der Zeile A7 „(Detail in § 16)“ ergänzen; **unter** der Tabelle ein Satz: A5 hat **keine**
      eigene Seite — die Funktion (Ortssuche, „Orte in der Nähe“, Hinweis „Du schaust in … hinein“ samt
      Rückweg) liegt in A2 (E-MYS-57).
   c. Neuer Abschnitt **§ 16 „A7 Thema — Detail“** mit 16.1 Zweck und Zugriff, 16.2 Skizze für schmale
      Bildschirme (320–430 CSS-Pixel), 16.3 Unterschiede am Rechner, 16.4 Reihenfolge und Aktionen,
      16.5 Datenbindungen, 16.6 Rechte und Sichtbarkeit, 16.7 Zustände, 16.8 Tastatur, Fokus, Kontrast,
      Sichtbarkeit — inhaltlich nach E-MYS-73 und E-MYS-74, mit `[ENT]`.
   d. § 5.2 Punkt 2 und § 5.5 „Beitrag“: das Thema des Beitrags erscheint als Verweis auf A7
      (`thema_id`, `thema_name`), nur wenn vorhanden; § 5.7: neue Zustände „Thema gespeichert (`200`)“ und
      „Thema nicht erlaubt (`400`/`401`/`403`/`404`)“; § 12 (A4): optionales Feld „Thema (freiwillig)“.
   e. § 11: A7 in die Abnahmeliste aufnehmen („A1–A4, A6–A9, A11 und **A7** sind beschrieben …“).
   f. **Gebündelte Kleinigkeit aus MYS-06-19:** in § 5.4 Zeile 8, § 5.5 und § 5.7 das Antwortfeld
      `sperre_id` auf den tatsächlichen Namen **`sperreId`** angleichen (der Dienst liefert
      `SperreAntwort.SperreId` als camelCase, wie `zusageId` in § 5.5).
2. `db/mys-schema.sql` — die fehlende Tabelle **`thema`** nach `datastructure.md` § 27 ergänzen:
   `thema_id uuid` Primärschlüssel, `name text not null`, `name_normalisiert text not null unique`,
   `erstellt_am timestamptz not null`, `erstellt_von_konto_id uuid null` (Fremdverweis auf `konto`),
   `zustand text not null`. Keine weitere Spalte, **keine** Änderung an einer anderen Tabelle und **kein**
   Fremdschlüssel an `beitrag.thema_id`.
3. **Aufräum-Blöcke:** `thema` in **jede** `DROP … CASCADE`-Liste in `tests/Mys.Tests/*.cs` aufnehmen —
   derzeit **39** Dateien (`grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l`). Fehlt
   eine Datei, scheitert der nächste Lauf am doppelten `CREATE TABLE`.
4. Dienst (neu, drei Dateien):
   - `src/Mys.Core/ThemaRegeln.cs`: `Normalisiere(name)` (Trimmen, Mehrfach-Leerzeichen zu einem Leerzeichen,
     kleingeschrieben) und `IstGueltig(name)` (2–60 Zeichen nach Trimmen).
   - `src/Mys.Data/ThemaRepository.cs`: `FindeNachNameAsync(nameNormalisiert)`, `AnlegenAsync(eintrag)`,
     `LesenAsync(themaId)`, `BeitraegeAsync(themaId)` (nur `zustand = veroeffentlicht`, über alle Orte,
     `veroeffentlicht_am DESC, beitrag_id DESC`, mit Ortsname und Anzeigename).
   - `src/Mys.Data/ThemaAblaeufe.cs`: `ZuordnenAsync(name, kontoId)` → vorhandenes Thema oder neu anlegen,
     liefert die `thema_id`; `ThemenseiteAsync(themaId)` → `{ thema_id, name, anzahl, beitraege }` oder
     `null` (unbekannt bzw. ohne veröffentlichte Beiträge).
5. `src/Mys.Web/BeitragEndpunkte.cs` — **nur** diese Erweiterungen:
   - `BeitragAnlegenAnfrage` und `BeitragBearbeitenAnfrage` erhalten zusätzlich
     `[property: JsonPropertyName("thema")] string? Thema`.
   - **Anlegen:** ist `thema` gesetzt und ungültig → `400` „Das Thema muss 2 bis 60 Zeichen haben.“; sonst
     wird das Thema gefunden oder neu angelegt und am Beitrag gespeichert.
   - **Bearbeiten:** nur der Verfasser (wie bisher); ist `thema` gesetzt, ersetzt es die Zuordnung; **fehlt**
     `thema`, bleibt die bisherige Zuordnung unverändert. Ein Entfernen der Zuordnung ist in diesem Paket
     **nicht** vorgesehen.
   - `BeitragVerlaufKopf` (in `src/Mys.Data/BeitragVerlaufAblaeufe.cs`) erhält zusätzlich
     `[property: JsonPropertyName("thema_id")] Guid? ThemaId` und
     `[property: JsonPropertyName("thema_name")] string? ThemaName`; **keine** Konto-Kennung.
6. `src/Mys.Web/ThemaEndpunkte.cs` (neu) — `GET /api/mys/v1/themen/{themaId:guid}` → `200` mit
   `{ thema_id, name, anzahl, beitraege }`; je Zeile `beitrag_id`, `art`, `veroeffentlicht_am`,
   `anzeigename`, `ort`, `text_anfang` (höchstens 160 Zeichen). **Nur** veröffentlichte Beiträge,
   **über alle Orte**, neueste zuerst, **keine** Konto-Kennung, **kein** Sitzungsfilter (auch ein Gast
   liest). Unbekanntes Thema oder ein Thema **ohne** veröffentlichte Beiträge → `404` („Dieses Thema gibt
   es nicht oder es hat keine Beiträge mehr.“). Kein Schreibweg, kein RWI-Aufruf, kein SignalR. Die Klasse
   wie die übrigen Endpunktklassen registrieren.
7. Oberfläche (E-MYS-73, E-MYS-74):
   - `schreiben.html`/`schreiben.js` (A4): optionales Feld **„Thema (freiwillig)“** (Textfeld,
     `maxlength="60"`, `minlength="2"`), wird als `thema` mitgesendet; leer = kein Thema; **kein**
     Pflichtfeld, keine Vorbelegung.
   - `beitrag.html`/`beitrag.js` (A3): das Thema erscheint als Verweis `/thema.html?id=<thema_id>` mit dem
     Text `thema_name`, nur wenn vorhanden; im Bearbeiten-Bereich (nur eigener Beitrag) ein Feld
     „Thema (freiwillig)“ mit dem bisherigen Namen vorbelegt, das mit dem vorhandenen `PATCH` gesendet wird;
     `400` → „Das Thema muss 2 bis 60 Zeichen haben.“ mit technischem Code klein darunter (M16).
   - `thema.html`/`thema.js` (neu, A7): Kopf (Zurück zur Nachbarschaft, Ort, Zustand), Überschrift =
     Themenname, darunter die Liste (Art, Zeit, Anzeigename, Ort, Textanfang) mit Verweis auf
     `/beitrag.html?id=<beitrag_id>`; Zustände **lädt**, **Fehler**, **gefüllt**; `404` → Satz „Dieses Thema
     gibt es nicht oder es hat keine Beiträge mehr.“ mit technischem Code `404` klein darunter und
     „Erneut versuchen“; gelesen über `Mys.API_BASIS + '/themen/' + encodeURIComponent(themaId)`; **kein**
     `localStorage`, **kein** `innerHTML`, **kein** `window.confirm`, keine absolute Adresse; Helfer aus
     `app.js` (`window.Mys`) benutzen.
8. `tests/Mys.Tests/ThemaEndpunktTests.cs` (neu) und `tests/Mys.Tests/OberflaecheTests.cs` (erweitern).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Zuordnung beim Anlegen | Aushang mit `thema: "Straßenlaterne"` → `201`; `GET /beitraege/{id}` trägt `thema_id` und `thema_name` | derselbe Name in anderer Schreibweise („strassenlaterne“) erzeugt **kein** zweites Thema; `thema` mit 1 Zeichen → `400` |
| Zuordnung beim Bearbeiten | der Verfasser ändert den Text und setzt ein anderes Thema → `200`, neue Zuordnung | ein Dritter → `403`; ohne Sitzung → `401`; `PATCH` **ohne** `thema` lässt die bisherige Zuordnung unverändert |
| Themenseite | zwei veröffentlichte Beiträge zu einem Thema aus **zwei** Orten → `200` mit beiden, neueste zuerst, `anzahl` stimmt | ein unveröffentlichter Beitrag erscheint **nicht**; unbekannte `thema_id` → `404`; Thema, dessen letzter Beitrag widerrufen ist → `404` |
| Felder | die Antwort trägt `thema_id`, `name`, `anzahl`, `beitraege` | **keine** Konto-Kennung in der Antwort; kein Weg und kein Antwortfeld umbenannt; kein RWI-Aufruf |
| Oberfläche | A4 sendet `thema`; A3 verweist auf `/thema.html?id=`; A7 liest `/themen/` | Gast liest A7 ohne Konto; kein `localStorage`, kein `innerHTML`, kein `window.confirm` |
| Frühere Pakete bleiben | Melden (MYS-06-16), „Ich mache mit“ (MYS-06-17), „Bearbeiten“/„Löschen“ (MYS-06-18) und „Blockieren“ (MYS-06-19) funktionieren unverändert | § 5.2 Punkt 7 führt weiter nur „Beitritt“ und „Danke“ als „folgt“ |
| Gebündelter Prüffall | **aus MYS-06-19:** „Sperren besteht bereits“ — zweimal über denselben Beitrag blockieren → beim zweiten Mal `409` | ein direkter `POST /sperren` mit `blockiertesKontoId` auf dieselbe Person liefert ebenfalls `409` |
| Unterlagen | § 3, § 5, § 11, § 12 und § 16 tragen `[ENT]` (E-MYS-73/74/75); Kopf Fassung 0.16, Stand 27.12.2026 | § 4 und § 6–§ 15 bleiben inhaltlich unverändert; keine Datei außerhalb der Liste angefasst |

**Ausgeschlossen:** kein „Danke“, kein „Beitritt“; keine Ansicht A5 oder A10 als eigene Seite; kein
SignalR, keine Echtzeit, keine Installation/PWA; **kein RWI-Aufruf und keine Änderung an der Indexkarte**
(E-MYS-75); keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md`,
`docs/wp-06-pruefprotokoll.md`, `docs/01-mys-schnittstelle.md`; keine andere Tabelle als `thema` im Schema;
keine Umbenennung von Wegen oder Antwortfeldern; keine Git-Befehle, keine fremden Server. Nur bei echt
offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares
Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau diesen
Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 318 Prüffälle grün (von Hermes reproduziert:
318 gesamt, 318 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests getrennt melden.
Bericht in `BERICHT.md` mit Kennung **MYS-06-20**, danach Stopp.
