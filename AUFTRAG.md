# Auftrag an Zoo Code

Kennung: MYS-06-10
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 10: A4 Aushang schreiben (M06 schreibend, M16; A4)

Rolle: Oberfläche. Teil 9 (MYS-06-09) ist abgenommen: A3 antwortet über den vorhandenen Endpunkt
`POST /api/mys/v1/beitraege/{beitrag_id}/antworten`. Jetzt entsteht die Ansicht **A4** „Aushang
schreiben" als neue statische Seite und der bedienbare Knopf „Schreiben" auf A2. Der Schreibweg ist der
**vorhandene** Endpunkt `POST /api/mys/v1/beitraege` (E-MYS-36) — **keine** Änderung daran.

Die fachlichen Festlegungen stehen in **neu E-MYS-61** (A4 und Artenliste) in `docs/entscheidungen.md`
— dort bereits protokolliert, **nicht** ändern. Die Schlüssel- und Meldungsregeln aus **E-MYS-60**
gelten unverändert. Die Artenliste aus E11 steht in `README.md` § 12 auf `[ENT]`.

**Kein** weiteres Schreiben: kein Thema-Feld, kein Ortsfeld, keine Hauptaktion, keine Zusage, kein
Beitritt, kein privater Kontakt, kein Melden/Blockieren/Bearbeiten/Löschen. **Kein** SignalR, **keine**
Echtzeit, **keine** Installation/PWA, **keine** Anmeldung (A1), **keine** neue Tabelle, **keine**
Schema- oder Migrationsänderung, **keine** Änderung an bestehenden Endpunkten oder Antwortfeldern,
**kein** RWI-Aufruf, **keine** Änderung am RWI, **keine** Git-Befehle. Die Bereichsleiste
(Nachbarschaftshilfe, Gemeinsam aktiv, Veranstaltungen, Gespräche) bleibt abgeschaltet.

**Vorab — genau lesen:**

- `uistructure.md` § 2.3, § 3 (Zeile A4), § 4.2 Punkt 6, § 4.4 Zeile 6, § 4.5, § 5 (Muster für den
  Aufbau einer Detailsektion), § 8, § 11 und § 12 (neu, siehe unten).
- `docs/entscheidungen.md` E-MYS-36, E-MYS-58, E-MYS-59, E-MYS-60, **E-MYS-61**.
- `docs/01-mys-schnittstelle.md` § 1 (wiederholte Aufträge) und § 2, Zeile „Anlegen (Aushang)".
- `src/Mys.Web/wwwroot/index.html`, `app.js`, `beitrag.html`, `beitrag.js` (Muster),
  `src/Mys.Web/BeitragEndpunkte.cs` (`AnlegenAsync`, `BeitragAnlegenAnfrage`).
- README § 7.2 M06, § 6.2 (A4), § 11 (Begriff „Art"), § 3.5 (E29), § 12 (E11).

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**): neue Detailsektion **§ 12 „A4 Aushang
   schreiben — Detail"** am **Ende** der Datei, mit derselben Gliederung wie § 4/§ 5 (12.1 Zweck und
   Zugriff, 12.2 Skizze für schmale Bildschirme, 12.3 Unterschiede am Rechner, 12.4 Reihenfolge und
   Aktionen, 12.5 Datenbindungen, 12.6 Rechte und Sichtbarkeit, 12.7 Zustände, 12.8 Tastatur, Fokus,
   Kontrast, Sichtbarkeit): die drei Angaben (Art, Text, Empfängerkreis „Öffentlich für alle"), die
   acht Arten nach E-MYS-61, `POST /api/mys/v1/beitraege` mit `text`, `art` und
   `idempotenz_schluessel`, die Erfolgs-, `503`- und `401`-Zustände nach E-MYS-61, kein Ortsfeld und
   kein Thema. **Keine** Umnummerierung der Abschnitte 6–11 (nur anhängen). Außerdem: § 3 Zeile A4 um
   „Detail in § 12" ergänzen; § 4.2 Punkt 6 und § 4.4 Zeile 6 so fassen, dass der Knopf „Schreiben"
   **bedienbar** ist und nach A4 führt (Vorauswahl folgt mit den Bereichen). Sonst nichts ändern,
   § 10 bleibt unverändert.
2. `src/Mys.Web/wwwroot/schreiben.html` (neu) — Kopf wie A2/A3 (Rückweg zur Nachbarschaft, Ort, Zustand
   mys/RWI, Hell/Dunkel); Formular mit Art-Auswahl (die acht Arten, Pflicht), mehrzeiligem Textfeld
   (10–2.000 Zeichen) mit Beschriftung, sichtbarem Empfängerkreis „Öffentlich für alle" und Knopf
   „Aushang veröffentlichen"; Meldungen für Erfolg („Dein Aushang steht jetzt in der Nachbarschaft."
   mit Verweis „Aushang öffnen" auf `/beitrag.html?id=<beitrag_id>`), RWI-Ausfall („Dein Aushang ist
   gespeichert und erscheint, sobald der Finder wieder erreichbar ist.", Code `503` klein darunter)
   und Fehler nach E-MYS-61, technischer Code klein darunter (M16); ohne Konto oder ohne bestätigten
   Ort: Formular **sichtbar-abgeschaltet** mit dem Hinweis „Zum Schreiben brauchst du ein Konto mit
   bestätigtem Ort."; lädt `app.js` und `schreiben.js`.
3. `src/Mys.Web/wwwroot/schreiben.js` (neu) — `aushangSenden()`: Schlüssel je Sendeversuch nach
   E-MYS-60 (`crypto.randomUUID()`, Rückfall über `crypto.getRandomValues`; bei Netzfehler derselbe
   Schlüssel erneut, nach Erfolg verworfen, nie im `localStorage`), `POST /api/mys/v1/beitraege` mit
   `text`, `art` und `idempotenz_schluessel`, Behandlung von `201`, `400`, `401`, `403`, `409`, `503`
   und Netzfehler, Vorprüfung auf Konto und bestätigten Ort (`GET /api/mys/v1/konto`) **nur** für die
   Anzeige. Nutzertexte **nicht** als Auszeichnung einfügen (U3: `x-text`/`x-model`, **kein**
   `innerHTML` mit Fremdtext); **kein** `http://`/`https://` außer dem eigenen Ursprung; keine
   Fachlogik im Browser (U2).
4. `src/Mys.Web/wwwroot/index.html` — der Knopf „Schreiben" wird ein bedienbarer Verweis auf
   `/schreiben.html`; sonst nichts (Bereichsleiste und Leerzustand bleiben, der Hinweis „Schreib den
   ersten Aushang." bleibt Text).
5. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an
   den Aufräum-Blöcken der übrigen Testdateien): `GET /schreiben.html` trägt Textfeld, die acht Arten,
   „Öffentlich für alle" und „Aushang veröffentlichen"; `schreiben.js` trägt `crypto.randomUUID` und
   `/beitraege` und weiterhin kein `http://`/`https://`; `index.html` trägt den Verweis
   `/schreiben.html`; `POST /api/mys/v1/beitraege` ohne Sitzung → `401`; `GET /schreiben.html` und
   `/schreiben.js` in die Liste der Dateien ohne Adresse, ohne Betreiberangabe und ohne `innerHTML`
   aufnehmen.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Formular ausgeliefert | `GET /schreiben.html` → `200` `text/html` mit Art-Auswahl (acht Arten), Textfeld, „Öffentlich für alle" und „Aushang veröffentlichen" | Gast ohne Konto: Formular sichtbar-abgeschaltet mit Hinweis auf Konto und bestätigten Ort — kein Aufruf, keine Ausnahme in der Konsole |
| Knopf auf A2 | `index.html` trägt einen bedienbaren Verweis auf `/schreiben.html` | die Bereiche der Bereichsleiste bleiben abgeschaltet; kein zweiter Schreibweg aus der Liste heraus |
| Genau ein Schreibweg | `schreiben.js` ruft ausschließlich `POST /api/mys/v1/beitraege` mit `text`, `art` und `idempotenz_schluessel` auf | **kein** zweiter Schreibweg, kein PATCH/DELETE, kein RWI-Aufruf, keine Änderung an Endpunkten oder Antwortfeldern |
| Schlüssel und Wiederholung | je Sendeversuch eine UUID der Fassung 4; nach einem Netzfehler geht **derselbe** Schlüssel erneut mit | nach Erfolg ein **neuer** Schlüssel; **kein** Schlüssel im lokalen Speicher; Text bleibt bei Fehlschlag stehen |
| Erfolg (`201`, veröffentlicht) | Meldung „Dein Aushang steht jetzt in der Nachbarschaft.", Feld geleert, Verweis „Aushang öffnen" auf `/beitrag.html?id=<beitrag_id>` | kein Einfügen in die Pinnwand im Browser; keine zweite Anlage bei doppeltem Absenden; kein Erfolgssatz, wenn die Antwort `unveroeffentlicht` meldet |
| RWI-Ausfall (`503`) | „Dein Aushang ist gespeichert und erscheint, sobald der Finder wieder erreichbar ist.", Code `503` klein darunter, Feld geleert | der Aushang wird **nicht** als veröffentlicht gezeigt, kein Verweis „Aushang öffnen" auf einen noch unsichtbaren Beitrag |
| Kein Zustand des Wirts | ausgelieferte Dateien ohne `http://`/`https://`, ohne Betreiberangabe, ohne Katalog-Ortsnamen, ohne `innerHTML` mit Nutzertext | `GET /api/mys/v1/meta`, `/konto`, `/beitraege` unverändert; keine neue Tabelle, keine Schemaänderung |

**Ausgeschlossen:** kein Schreiben außer dem Aushang, kein Thema-Feld, kein Ortsfeld, keine
Zusage/Beitritt/privater Kontakt, kein Melden/Blockieren/Bearbeiten/Löschen, kein SignalR, keine
Echtzeit, keine Installation/PWA, keine Anmeldung (A1), keine neue Tabelle, keine Schema- oder
Migrationsänderung, keine Änderung an Endpunktdateien, keine Änderung an `README.md`,
`datastructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` oder
`docs/wp-06-pruefprotokoll.md`, keine Git-Befehle, keine fremden Server. Nur bei echt offener
fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 306 Prüffälle grün (von Hermes
reproduziert: 306 gesamt, 306 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel) folgt
gesammelt in WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
Bericht in `BERICHT.md` mit Kennung **MYS-06-10**, danach Stopp.
