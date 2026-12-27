# Auftrag an Zoo Code

Kennung: MYS-06-27
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 27: Die letzten offenen Soll-Funktionen der Stufe 1 — Stichwortsuche (M18, A2) und Vorlage „Wer hat Lust auf …?“ (M38, A4)

Teil 26 (MYS-06-26) ist geprüft und übernommen: **345 Prüffälle grün** (von Hermes selbst reproduziert:
`dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 345 gesamt, 345 erfolgreich,
0 übersprungen). Die interne Terminwahl steht in `terminwahl.html`/`terminwahl.js`; `InitiativeEndpunkte.cs`
trägt das Feld `terminwahl_id`.

Mit diesem Auftrag schließt **WP-06** ab: `README.md` § 9 nennt als Nachweis „§ 7.2 bis M38 prüfen“. Offen
sind nur noch die beiden **Soll**-Funktionen **M18 (Stichwortsuche)** und **M38 (Vorlage „Wer hat Lust auf …?“)**;
beide werden in diesem Paket gebaut. Die Entscheidung dazu steht in **E-MYS-90** in `docs/entscheidungen.md` —
dort bereits protokolliert, **nicht** ändern. WP-06a (SignalR, M43) folgt danach.

**Ziel M18 (Stichwortsuche, README § 7.2):** Suche über die **eigene** Ablage (Text) innerhalb des gewählten
Ortes und Zeitraums; der RWI hat keine Volltextsuche (§ 5.4). Gast und Nachbar dürfen suchen; gelesen werden
nur **öffentliche** Inhalte (M27).

**Ziel M38 (Vorlage „Wer hat Lust auf …?“, A4):** Eine Vorlage für Spaziergang, Spieleabend oder gemeinsame
Fahrt genügt. Mitmachen ist ohne Gruppenbildung möglich (bereits über M32 vorhanden). Eine private
Abholadresse gehört ins freigegebene Gespräch, **nicht** in den Aushang.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/BeitragEndpunkte.cs` — **neuer Endpunkt** `GET /api/mys/v1/suche` in derselben Gruppe,
   **ohne** Sitzungspflicht (Gast liest öffentliche Inhalte, M27); nur bei Bedarf zusätzlich
   `src/Mys.Data/BeitragRepository.cs` (Abfrage) — **keine** neue Tabelle, keine Schemaänderung.
   - Abfrageparameter: `q` (Pflicht; nach Trim **2–100 Zeichen**, sonst `400`), `ort_id` (Pflicht, `Guid`,
     sonst `400`), `von` und `bis` (optional, ISO-Zeitpunkte; fehlt einer, gilt in dieser Richtung keine
     Grenze; nicht lesbar oder `von > bis` → `400`). Der Ort wird als **`ort_id`** abgefragt, wie bei der
     Pinnwand (`GET /beitraege?ort_id=…`) — nicht als `ort` (E-MYS-90).
   - Antwort `200`: `{ treffer: [ <PinnwandZeile> ] }` — **genau die vorhandene Zeilenform `PinnwandZeile`**
     aus `BeitragEndpunkte.cs` wiederverwenden; keine neue Zeilenform, keine internen Angaben, keine Summen,
     keine Zusagen, keine Mitgliederzahl.
   - Inhalt: nur **veröffentlichte** Beiträge des angegebenen Ortes (Zustand wie die Pinnwand); Treffer bei
     Teilzeichenkette im Text **ohne** Beachtung der Groß-/Kleinschreibung; **neueste zuerst** (dieselbe feste
     Sortierung wie die Pinnwand); höchstens **50** Treffer. `von`/`bis` grenzen auf `veroeffentlicht_am` ein.
     Kein RWI-Aufruf, kein SignalR, kein Entwurf, kein widerrufener und kein gemeldeter Beitrag.
   - Fehler wie gehabt als Problem Details (M16) über den vorhandenen `ProblemHelfer`.
2. `src/Mys.Web/wwwroot/index.html` und `index.js` — A2: Suchbereich „Stichwortsuche“ mit Eingabefeld
   (`id="stichwort"`), Knopf „Suchen“ und „Filter zurücksetzen“; gesendet wird genau
   `GET /api/mys/v1/suche?q=…&ort_id=…&von=…&bis=…` (Werte über `encodeURIComponent`). Ergebnisliste in
   derselben Darstellung wie die Pinnwandzeilen (Art, Zeit, Anzeigename, Textanfang, Verweis auf
   `/beitrag.html?id=…`). Ein leeres Ergebnis wird **erklärt** („Zu diesem Stichwort gibt es in diesem Ort
   und Zeitraum keinen Aushang.“), nie leer gelassen; `400`/Netzfehler als Satz in einfacher Sprache mit
   technischem Code klein darunter (M16, NFA-09). Der übrige Inhalt von A2 (Zeitachse M12, Art-Filter M13,
   Orte in der Nähe M11, „Ältere laden“ M05) bleibt unverändert.
3. `src/Mys.Web/wwwroot/schreiben.html` und `schreiben.js` — A4: Vorlage „Wer hat Lust auf …?“ mit drei
   Knöpfen (Spaziergang, Spieleabend, gemeinsame Fahrt); ein Klick **belegt nur das Textfeld vor** (die Art
   bleibt wählbar) und sendet nichts. Dazu der Hinweis: „Eine private Abholadresse gehört in das Gespräch,
   nicht in den Aushang.“ Kein neuer Endpunkt, keine Fachlogik im Browser (U2); die übrigen Angaben von A4
   (Text 10–2.000 Zeichen, Art Pflicht, Ort) bleiben unverändert.
4. `uistructure.md` — Kopf **Fassung 0.22**, **Stand 27.12.2026**: § 4 (A2) um die **Stichwortsuche** ergänzen
   (Skizze, Reihenfolge/Aktion mit den Abfrageparametern, Datenbindung `treffer`, Zustände leer/`400`/Netzfehler);
   § 12 (A4) um die **Vorlage M38** ergänzen; § 3 (Zeilen A2/A4) und § 11 kurz nachziehen. § 1, § 2 und
   § 5–§ 18 bleiben inhaltlich unverändert.
5. `docs/01-mys-schnittstelle.md` — Kopf **Fassung 0.14**, **Stand 27.12.2026**: die Zeile „Stichwortsuche“
   auf den **gebauten** Weg richtigstellen: `GET /api/mys/v1/suche?q=…&ort_id=…&von=…&bis=…`,
   `200 { treffer: [ … ] }` (dieselbe Zeilenform wie die Pinnwand), `400` bei ungültiger Eingabe; die übrigen
   Zeilen, Wege und Antwortcodes bleiben unverändert.
6. `tests/Mys.Tests/SucheEndpunktTests.cs` (neu) — Prüffälle mit **echter** Anlage über die Endpunkte
   (Muster `RegistriereUeberEndpunktAsync`, `MeldeAnAsync(geraet:)`, `MitCookie` aus
   `tests/Mys.Tests/KontoEndpunkteTests.cs`), je Beispiel und Gegenbeispiel:
   - `StichwortsucheFindetNurVeroeffentlichteBeitraegeDesOrtes`: zwei veröffentlichte Beiträge („Leiter
     ausleihen“, „Spieleabend“) in Ort A, ein Beitrag in Ort B → `q=Leiter&ort_id=A` findet **genau** den
     einen Treffer. **Gegenbeispiel:** `q=Spieleabend&ort_id=B` → `200` mit leerer Liste; `q` fehlt oder hat
     ein Zeichen → `400`; `ort_id` fehlt → `400`; `von > bis` → `400`; ein Entwurf und ein widerrufener
     Beitrag erscheinen **nicht**.
   - `StichwortsucheGrenztAufDenZeitraumEin`: `von`/`bis` um einen der beiden Beiträge → nur der passende
     Treffer. **Gegenbeispiel:** Zeitraum ohne Treffer → `200` mit leerer Liste (kein Fehler).
7. `tests/Mys.Tests/OberflaecheTests.cs` — je Beispiel und Gegenbeispiel ergänzen: die ausgelieferten
   `index.html`/`index.js` tragen das Suchfeld und senden `/suche?q=`; `schreiben.html`/`schreiben.js` tragen
   die drei Vorlagen und den Hinweis zur Abholadresse. **Gegenbeispiel:** keine dieser Dateien enthält
   `localStorage`, `innerHTML`, `window.confirm` oder eine absolute Adresse; ein Klick auf eine Vorlage sendet
   nichts (kein `fetch` im Vorlagenpfad).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Suche | `q` + `ort_id` → `200` mit den veröffentlichten Treffern des Ortes, neueste zuerst, höchstens 50 | `q` fehlt/zu kurz → `400`; `ort_id` fehlt → `400`; `von > bis` → `400` |
| Umfang | nur veröffentlichte Beiträge des Ortes | Entwurf, widerrufener und fremder Ort erscheinen nicht |
| Zeitraum | `von`/`bis` grenzen auf `veroeffentlicht_am` ein | leerer Zeitraum → `200` mit leerer Liste, kein Fehler |
| Oberfläche A2 | Suchfeld sendet genau `q`, `ort_id`, `von`, `bis`; leeres Ergebnis erklärt | kein `localStorage`/`innerHTML`/`window.confirm`/absolute Adresse |
| Oberfläche A4 | drei Vorlagen belegen nur das Textfeld vor; Hinweis zur Abholadresse | Klick auf eine Vorlage sendet nichts; übrige Angaben unverändert |
| Unterlagen | `uistructure.md` Fassung 0.22; `docs/01` Fassung 0.14 mit dem gebauten Suchweg | keine Datei außerhalb der Liste angefasst |
| Frühere Pakete bleiben | MYS-06-26 und alle früheren Pakete funktionieren unverändert | `datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, `docs/entscheidungen.md` bleiben unverändert |

**Ausgeschlossen:** keine neue Tabelle, keine Schema- oder Migrationsänderung, kein RWI-Aufruf, kein SignalR,
keine PWA; keine Änderung an `datastructure.md`, `README.md`, `abbildung-rwi.md`, `db/mys-schema.sql`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`; keine Git-Befehle, keine fremden Server; kein Eintrag
unter `scripts/`. Es entstehen **keine** neuen Tabellen, die Aufräum-Blöcke (`DROP … CASCADE`) in
`tests/Mys.Tests/*.cs` bleiben unverändert. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf selbst
setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 345 Prüffälle grün; die neuen kommen hinzu.
Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-27**, danach Stopp.
