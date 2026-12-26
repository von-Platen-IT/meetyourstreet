# Auftrag an Zoo Code

Kennung: MYS-06-08
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 8: A3 Beitrag lesen (M07, M08 lesend, M16, M10; A3)

Rolle: Oberfläche. Teil 7 (Oberflächengerüst und Pinnwand lesen, MYS-06-07) ist abgenommen: die
statische Auslieferung steht (E-MYS-58), A2 liest `GET /beitraege`, `GET /orte`,
`GET /orte/{id}/nachbarn`, `GET /meta`, `GET /konto`. Jetzt entsteht die **zweite Browseransicht**:
A3 „Beitrag" unter der **festen Adresse** `/beitrag.html?id=<beitrag_id>` (M07) samt
**Antwortverlauf** (M08, nur lesend). A2 verweist bereits auf diese Adresse.

Die fachlichen Festlegungen stehen in **E-MYS-55** (Verlaufsantwort), **E-MYS-56**, **E-MYS-57**,
**E-MYS-58** und **E-MYS-59** (`docs/entscheidungen.md`, dort bereits protokolliert — **nicht**
ändern).

**Kein** Schreiben, **keine** Antwort anlegen (M08 schreibend folgt), **keine** Zusage, kein
Beitritt, kein privater Kontakt, kein Melden/Blockieren, kein Bearbeiten/Löschen, **kein**
SignalR, **keine** Echtzeit, **keine** Installation/PWA, **keine** Anmeldung (A1), **keine** neue
Tabelle, **keine** Schema- oder Migrationsänderung, **keine** Änderung an bestehenden Endpunkten
oder Antwortfeldern, **kein** RWI-Aufruf, **keine** Änderung am RWI.

**Vorab — genau lesen:**

- `uistructure.md` § 5 (5.1–5.8), § 2.1–2.5, § 3 (A3-Zeile), § 4.2 (nur zum Vergleich), § 8,
  § 9.1/9.2/9.4.
- `docs/entscheidungen.md` E-MYS-55, E-MYS-56, E-MYS-57, E-MYS-58, **E-MYS-59**.
- `src/Mys.Web/wwwroot/app.js` (gemeinsame Helfer, A2-Komponente), `index.html`, `app.css`,
  `src/Mys.Web/Oberflaeche.cs`.
- `src/Mys.Data/BeitragVerlaufAblaeufe.cs` (Felder von Kopf und Antworten),
  `src/Mys.Web/BeitragEndpunkte.cs` (`GET /beitraege/{beitrag_id}`), `docs/01-mys-schnittstelle.md` § 2.
- README § 7.2 M07, M08 (nur lesend), M10 (Herkunft), M16; § 3.6 (ZM8), § 3.9; § 6.2 (A3), § 6.3.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/wwwroot/beitrag.html` — **neu**: A3 unter `/beitrag.html?id=…`. Kopf: „Zurück zur
   Nachbarschaft" (Verweis auf `/`), Ort, Zustand (mys/RWI), Knopf „Weiterempfehlen". Beitrag: Art,
   Zeit, Anzeigename, Text, Ort; bei fremdem Ort die Herkunft („aus <Ortsname>"); bei gesetztem
   `bearbeitet_am` der Hinweis „bearbeitet". Antworten: chronologisch, je Antwort Anzeigename und
   Text; ein Aushang ohne Antworten wird **erklärt** (uistructure § 5.7). Die schreibenden
   Aktionen aus § 5.2/§ 5.4 (Antworten, Hauptaktion, Beitritt, privater Kontakt, Melden,
   Blockieren, Bearbeiten, Löschen, „Danke") erscheinen **sichtbar, aber abgeschaltet** mit dem
   Zusatz „folgt" — ohne Ziel und ohne Aufruf, wie die inaktiven Bereiche in A2. Nur
   „Weiterempfehlen" ist bedienbar: es kopiert die eigene Adresse und zeigt sie zusätzlich in einem
   auswählbaren Feld, falls das Kopieren nicht erlaubt ist. Vier Zustände (leer/lädt/Fehler/
   gefüllt, U4) und der Zustand „Beitrag unbekannt". Fußbereich wie A2 (ohne Betreiberangaben,
   ohne fremde Verweise).
2. `src/Mys.Web/wwwroot/beitrag.js` — **neu**: Alpine-Komponente für A3. Liest **nur** den
   Abfrageparameter `id` aus der Adresse (kein Pfadsegment), ruft `GET /api/mys/v1/beitraege/{id}`
   sowie `/api/mys/v1/meta` und bei gültiger Sitzung `/api/mys/v1/konto`. Nutzt die gemeinsamen
   Helfer aus `app.js` (E-MYS-59). **Keine** Fachlogik im Browser (U2); Nutzertexte **nicht** als
   Auszeichnung einfügen (U3: Bindung/`textContent`, **kein** `innerHTML` mit Fremdtext); **kein**
   `http://`/`https://` außer dem eigenen Ursprung. Fehlende, unbekannte oder ungültige `id` und
   die Antwort `404` ergeben einen Satz in einfacher Sprache mit dem technischen Code klein darunter
   (M16) und den Rückweg zu A2 — kein leerer Bildschirm.
3. `src/Mys.Web/wwwroot/app.js` — **nur** die gemeinsamen Helfer (gemerkter Ort lesen/speichern,
   Thema, Zeit- und Textformat, Fehlertext aus einer Antwort, API-Basis) in ein Namensraum-Objekt
   `window.Mys` heben und die A2-Komponente darauf umstellen. Verhalten, Adressen und Antwortfelder
   von A2 bleiben **unverändert**.
4. `uistructure.md` — **Nachtrag** (U0, **als erstes**): in § 5.5 die feste Adresse
   `/beitrag.html?id=<beitrag_id>` und die Dateiaufteilung nach E-MYS-59 festhalten; in § 5.2/§ 5.4
   ergänzen, dass die schreibenden Aktionen bis zu ihren Paketen **sichtbar-abgeschaltet** erscheinen;
   in § 4.2 Punkt 7 den Hinweis bei fremdem Ort samt „Zurück zu meinem Ort" ergänzen (M10, bereits
   gebaut, bisher nicht beschrieben); in § 10 nur eine Kennung ändern, die dieser Auftrag
   tatsächlich entscheidet und prüft. Sonst nichts ändern.
5. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an
   den Aufräum-Blöcken der übrigen Testdateien): `GET /beitrag.html` → `200` `text/html` mit
   „Beitrag" und dem Rückweg; `GET /beitrag.js` → `200`; `/beitrag.html` und `/beitrag.js` in die
   Liste der Dateien aufnehmen, die **kein** `http://`/`https://`, **keine** Betreiberangabe und
   **kein** `innerHTML` tragen; `GET /api/mys/v1/beitraege/<zufällige UUID>` → `404` unverändert.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Auslieferung A3 | `GET /beitrag.html` → `200` `text/html` mit „Beitrag", Rückweg und Antwortbereich | `GET /beitrag.html?id=nonsens` liefert die Seite, die Ansicht meldet „Beitrag unbekannt" mit technischem Code (M16) — kein leerer Bildschirm, keine Ausnahme in der Konsole |
| Feste Adresse | `GET /beitrag.html?id=<beitrag_id>` zeigt denselben Verlauf wie `GET /api/mys/v1/beitraege/<beitrag_id>`; der Verweis aus A2 bleibt unverändert gültig | die Kennung einer **Antwort** zeigt denselben Verlauf (Kopf plus alle Antworten); **keine** zweite Ansicht, kein Pfadsegment |
| Lesend begrenzt | schreibende Aktionen sind sichtbar und **abgeschaltet**; nur „Weiterempfehlen" wirkt | **kein** POST/PATCH/DELETE aus A3, kein Schreibweg, kein RWI-Aufruf |
| Gast und Ort | ohne Sitzung kein Anzeigename; Ort aus dem gemerkten Ort bzw. Zustand „Ort wählen" (E-MYS-57) | mit Sitzung Anzeigename und Heim-Ort aus `GET /api/mys/v1/konto` (E-MYS-56) |
| Kein Zustand des Wirts | ausgelieferte Dateien ohne `http://`/`https://`, ohne Betreiberangabe, ohne Katalog-Ortsnamen, ohne `innerHTML` mit Nutzertext | `GET /api/mys/v1/meta`, `/konto`, `/beitraege` unverändert; keine neue Tabelle, keine Änderung an Endpunkten oder Antwortfeldern |

**Ausgeschlossen:** kein Schreiben, keine Antwort anlegen, keine Zusage/Beitritt/privater Kontakt,
kein Melden/Blockieren/Bearbeiten/Löschen, kein SignalR, keine Echtzeit, keine Installation/PWA,
keine Anmeldung (A1), keine neue Tabelle, keine Schema- oder Migrationsänderung, keine Änderung an
Endpunktdateien, keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md` oder
`docs/entscheidungen.md`, keine Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher
Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 304 Prüffälle grün (von Hermes
reproduziert: 304 gesamt, 304 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene
Tests getrennt melden. Die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur,
Hell/Dunkel) folgt gesammelt in WP-06e (`plans/06-echtzeit-pwa.md`, T-06) — hier zählt die
ausgelieferte Seite und ihre Bindungen.
Bericht in `BERICHT.md` mit Kennung **MYS-06-08**, danach Stopp.
