# Auftrag an Zoo Code

Kennung: MYS-06-09
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 9: A3 Antwort anlegen (M08 schreibend, M16; A3)

Rolle: Oberfläche. Teil 8 (A3 lesen, MYS-06-08) ist abgenommen: `GET /beitrag.html?id=<beitrag_id>`
zeigt Beitrag und Verlauf, die schreibenden Aktionen erscheinen sichtbar-abgeschaltet. Jetzt wird
**genau eine** dieser Aktionen bedienbar: „Antworten" (M08 schreibend) über den **vorhandenen**
Endpunkt `POST /api/mys/v1/beitraege/{beitrag_id}/antworten`.

Die fachlichen Festlegungen stehen in **E-MYS-37** (Antwort, Vererbung von Art und Ort), **E-MYS-55**
(Verlauf), **E-MYS-59** (Adresse und Dateiaufteilung) und **neu E-MYS-60** (Schlüssel und
Rückmeldung) in `docs/entscheidungen.md` — dort bereits protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: keine Hauptaktion, keine Zusage, kein Beitritt, kein privater Kontakt,
kein Melden/Blockieren, kein Bearbeiten/Löschen, kein „Danke". **Kein** SignalR, **keine** Echtzeit,
**keine** Installation/PWA, **keine** Anmeldung (A1), **keine** neue Tabelle, **keine** Schema- oder
Migrationsänderung, **keine** Änderung an bestehenden Endpunkten oder Antwortfeldern, **kein**
RWI-Aufruf, **keine** Änderung am RWI, **keine** Git-Befehle.

**Vorab — genau lesen:**

- `uistructure.md` § 5.2 (Punkte 4, 6, 7), § 5.4, § 5.5, § 5.6, § 5.7, § 2.3, § 8, § 10 (UI-01).
- `docs/entscheidungen.md` E-MYS-37, E-MYS-55, E-MYS-59, **E-MYS-60**.
- `docs/01-mys-schnittstelle.md` § 1 (wiederholte Aufträge) und § 2, Zeile „Antworten".
- `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js`, `app.js`; `src/Mys.Web/BeitragEndpunkte.cs`
  (`AntwortenAsync`), `src/Mys.Core/KontoRegeln.cs` (`DarfSchreiben`).
- README § 7.2 M08, § 6.2 (A3), § 3.5 (E29).

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/wwwroot/beitrag.html` — Antwortformular **unter** dem Verlauf, nur im Zustand
   „gefüllt": mehrzeiliges Textfeld (10–2.000 Zeichen) mit Beschriftung, Anzeige des
   Empfängerkreises „Öffentlich für alle", Knopf „Antwort senden"; daneben die Meldungen für Erfolg,
   RWI-Ausfall und Fehler nach E-MYS-60, der technische Code klein darunter (M16). Der Knopf
   „Antworten" in der Aktionsleiste wird bedienbar und führt zum Feld; alle übrigen Aktionen bleiben
   sichtbar-abgeschaltet mit „folgt".
2. `src/Mys.Web/wwwroot/beitrag.js` — `antwortSenden()`: Schlüssel je Sendeversuch nach E-MYS-60
   (`crypto.randomUUID()`, Rückfall über `crypto.getRandomValues`; bei Netzfehler derselbe Schlüssel
   erneut, nach Erfolg verworfen), `POST /api/mys/v1/beitraege/{id}/antworten` mit `text` und
   `idempotenz_schluessel`, Behandlung von `201`, `400`, `401`, `403`, `404`, `409`, `503` und
   Netzfehler, Verlauf nach Erfolg über `GET /api/mys/v1/beitraege/{id}` neu lesen. Nutzertexte
   **nicht** als Auszeichnung einfügen (U3: Bindung/`textContent`, **kein** `innerHTML` mit
   Fremdtext); **kein** `http://`/`https://` außer dem eigenen Ursprung; keine Fachlogik im Browser
   (U2) — die Vorprüfung auf bestätigte Ortszugehörigkeit dient nur der Anzeige.
3. `uistructure.md` — **Nachtrag** (U0, **als erstes**): in § 5.2 Punkt 7 und im Satz unter § 5.4
   „Antworten" aus der Liste der noch abgeschalteten Aktionen herausnehmen und die Ziffernfolge
   anpassen; in § 5.2 Punkt 4 und § 5.5 das Antwortformular samt
   `POST /api/mys/v1/beitraege/{beitrag_id}/antworten`, Empfängerkreis „Öffentlich für alle" und
   Schlüsselbindung festhalten; in § 5.7 den Erfolgs- und den RWI-Ausfallzustand des Antwortens
   ergänzen; in § 10 **nur** UI-01 auf `[ENT]` setzen mit Fundstelle `docs/01-mys-schnittstelle.md`
   § 2 (Pinnwand, Beitrag und Antworten sind bestätigt und gebaut). Sonst nichts ändern.
4. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an
   den Aufräum-Blöcken der übrigen Testdateien): `GET /beitrag.html` trägt Textfeld,
   „Öffentlich für alle" und „Antwort senden"; `beitrag.js` trägt `crypto.randomUUID` und den Pfad
   `/antworten` und weiterhin kein `http://`/`https://`; `POST /api/mys/v1/beitraege/<zufällige UUID>`
   ohne Sitzung → `401`; `GET /beitrag.html` und `/beitrag.js` bleiben in der Liste der Dateien ohne
   Adresse, ohne Betreiberangabe und ohne `innerHTML`.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Formular ausgeliefert | `GET /beitrag.html` → `200` `text/html` mit Textfeld, „Öffentlich für alle" und „Antwort senden" | Gast ohne Sitzung: Formular sichtbar-abgeschaltet mit Hinweis auf Konto und bestätigten Ort — kein Aufruf, keine Ausnahme in der Konsole |
| Genau ein Schreibweg | `beitrag.js` ruft ausschließlich `POST /api/mys/v1/beitraege/{id}/antworten` mit `text` und `idempotenz_schluessel` auf | **kein** zweiter Schreibweg, kein PATCH/DELETE, kein RWI-Aufruf, keine Änderung an Endpunkten oder Antwortfeldern |
| Schlüssel und Wiederholung | je Sendeversuch eine UUID der Fassung 4; nach einem Netzfehler geht **derselbe** Schlüssel erneut mit | nach Erfolg ein **neuer** Schlüssel; **kein** Schlüssel im lokalen Speicher; Text bleibt bei Fehlschlag stehen |
| RWI-Ausfall (`503`) | „Deine Antwort ist gespeichert und erscheint, sobald der Finder wieder erreichbar ist.", Code `503` klein darunter, Feld geleert | die Antwort wird **nicht** als veröffentlicht gezeigt, der Verlauf **nicht** als neu geladen vorgetäuscht; Kopfhinweis „RWI nicht erreichbar" bleibt |
| Erfolg (`201`) | Verlauf wird neu gelesen; die eigene Antwort erscheint chronologisch am Ende | kein Einfügen im Browser ohne Neulesen; keine zweite Antwort bei doppeltem Absenden |
| Kein Zustand des Wirts | ausgelieferte Dateien ohne `http://`/`https://`, ohne Betreiberangabe, ohne Katalog-Ortsnamen, ohne `innerHTML` mit Nutzertext | `GET /api/mys/v1/meta`, `/konto`, `/beitraege/{id}` unverändert; keine neue Tabelle, keine Schemaänderung |

**Ausgeschlossen:** kein Schreiben außer der Antwort, keine Zusage/Beitritt/privater Kontakt, kein
Melden/Blockieren/Bearbeiten/Löschen, kein SignalR, keine Echtzeit, keine Installation/PWA, keine
Anmeldung (A1), keine neue Tabelle, keine Schema- oder Migrationsänderung, keine Änderung an
Endpunktdateien, keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`, keine Git-Befehle, keine fremden
Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md`
protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 305 Prüffälle grün (von Hermes
reproduziert: 305 gesamt, 305 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene
Tests getrennt melden. Die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur,
Hell/Dunkel) folgt gesammelt in WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
Bericht in `BERICHT.md` mit Kennung **MYS-06-09**, danach Stopp.
