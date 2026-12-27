# Auftrag an Zoo Code

Kennung: MYS-06-11
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 11: A1 Ankommen bauen (M02–M04; A1) und zwei kleine Korrekturen an A4

Rolle: Oberfläche. Teil 10 (MYS-06-10) ist abgenommen: A4 `/schreiben.html` schreibt über den
**vorhandenen** Endpunkt `POST /api/mys/v1/beitraege`, 307 Prüffälle grün (von Hermes selbst
reproduziert). Jetzt entsteht die Ansicht **A1 „Ankommen"** als neue statische Seite
`/anmelden.html` mit `anmelden.js` — der Einstieg in ein Konto. Die Konto-Endpunkte sind
**vorhanden** (`src/Mys.Web/KontoEndpunkte.cs`, MYS-03-03) und werden **nicht** geändert. Dazu
zwei kleine Korrekturen an A4 aus der Abnahme (Punkt 5 der erlaubten Änderungen).

Die fachlichen Festlegungen stehen in **neu E-MYS-62** in `docs/entscheidungen.md` — dort bereits
protokolliert, **nicht** ändern. Die Ansicht selbst ist in `uistructure.md` § 6 vollständig
beschrieben; § 6.5 nennt die Endpunkte und Feldnamen, § 6.7 die Zustände.

**Kein** weiteres Schreiben: **keine** Ansicht A6 „Mein Konto", kein Anzeigename ändern, kein
Wohnort wechseln, keine Ortsbestätigung, keine Sitzungsliste, keine Kontolöschung, keine
Bereichsleiste, kein Melden/Blockieren/Bearbeiten/Löschen, **kein** SignalR, **keine** Echtzeit,
**keine** Installation/PWA (M46 folgt in WP-06c), **keine** neue Tabelle, **keine** Schema- oder
Migrationsänderung, **keine** Änderung an bestehenden Endpunkten oder Antwortfeldern, **kein**
RWI-Aufruf, **keine** Änderung am RWI, **keine** Git-Befehle.

**Vorab — genau lesen:**

- `uistructure.md` § 2.3, § 2.4, § 3 (Zeile A1), § 6.1–§ 6.8, § 8, § 10, § 11.
- `docs/entscheidungen.md` E-MYS-06, E-MYS-56, E-MYS-58, E-MYS-59, **E-MYS-62**.
- `docs/01-mys-schnittstelle.md` § 2, Zeilen „Konto anlegen", „E-Mail bestätigen", „Passwort
  zurücksetzen", „Anmelden", „Abmelden", „Eigenes Konto lesen".
- `src/Mys.Web/KontoEndpunkte.cs` — die Anfrage- und Antwort-Datensätze sowie `RegistrierungAsync`,
  `BestaetigungAsync`, `AnmeldungAsync`, `AbmeldungAsync`, `PasswortResetAnfordernAsync`,
  `PasswortResetBestaetigenAsync`; `src/Mys.Web/Sitzung.cs` (`SitzungFilter` → `401`).
- `src/Mys.Web/wwwroot/index.html`, `app.js` (Helfer unter `window.Mys`), `schreiben.html`,
  `schreiben.js` (Muster), `beitrag.html` (Kopfmuster).
- `tests/Mys.Tests/OberflaecheTests.cs`.
- README § 7.2 M02–M04, § 6.2 (A1), § 3.6 (Adressregeln A1–A5), § 3.9 (private Antworten nicht
  zwischenspeichern), § 6.1 U0/U2/U3/U7.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), nur in § 3 und § 6; § 10 bleibt unverändert:
   - § 3 Zeile A1 um „(Detail in § 6)" ergänzen (wie bei A4).
   - § 6.2 Punkt 8 und § 6.4 Punkt 7: „Abmelden" steht in A1, solange A6 fehlt (E-MYS-62).
   - § 6.3: der Rückweg nach erfolgreicher Anmeldung ist `/anmelden.html?weiter=<pfad>` mit der
     Vorgabe `/`; nur Pfade der eigenen Anwendung werden angenommen.
   - § 6.4 Punkt 4 und § 6.5: „Angemeldet bleiben" sendet **nur** die Gerätekennung
     (`geraeteKennung`); die Sitzungsdauer setzt der Dienst fest, der Browser verlängert nichts.
     Ergänze die **ausgelieferten Feldnamen** der Anfragen (`email`, `passwort`, `anzeigename`,
     `ortId`, `geraeteKennung`, `token`, `neuesPasswort`) und den Hinweis, dass der Kopfzustand nach
     Erfolg über `GET /api/mys/v1/konto` gelesen wird (E-MYS-56), nicht aus der Anmeldeantwort.
   - § 6.7 bleibt **wie es ist** — die Seite zeigt den Platzhalter „Einen Moment …" und den Knopf
     „Erneut versuchen"; passe stattdessen die Seite an.
2. `src/Mys.Web/wwwroot/anmelden.html` (neu) — Kopf wie A2/A4 (Rückweg zur Nachbarschaft, Ort aus dem
   gemerkten Ort bzw. `GET /api/mys/v1/konto`, Zustand mys/RWI, Hell/Dunkel; **kein** Ortsname im
   Quelltext); drei Wege als Reiter „Anmelden", „Konto anlegen", „Passwort vergessen" mit sichtbarem
   gewähltem Weg; Formulare nach § 6.2 (Anmelden: E-Mail, Passwort, Schalter „Angemeldet bleiben",
   Knopf „Anmelden", Verweis „Passwort vergessen?"; Konto anlegen: E-Mail, Passwort, Anzeigename,
   Ort über die Ortssuche, Knopf „Konto anlegen"; E-Mail bestätigen: Hinweis „Wir haben dir eine
   E-Mail geschickt" und Feld für den Bestätigungs-Token, Knopf „Bestätigen"; Passwort vergessen:
   E-Mail, Knopf „Link anfordern", neutrale Rückmeldung; neues Passwort: Token, neues Passwort, Knopf
   „Passwort speichern"); Zustand „Angemeldet als …" mit Knopf „Abmelden"; Meldungen mit technischem
   Code klein darunter (M16); während eines Aufrufs Platzhalter „Einen Moment …" und gesperrter
   Knopf; im Fehlerzustand Knopf „Erneut versuchen"; lädt `app.js` und `anmelden.js`.
3. `src/Mys.Web/wwwroot/anmelden.js` (neu) — nur `POST` auf `/konto/registrierung`,
   `/konto/bestaetigung`, `/konto/anmeldung`, `/konto/passwort-reset`,
   `/konto/passwort-reset/bestaetigen`, `/konto/abmeldung` und `GET` auf `/konto` sowie
   `/orte?land=DE&plz=` / `?land=DE&name=`; Anfragefeldnamen genau wie ausgeliefert (`email`,
   `passwort`, `anzeigename`, `ortId`, `geraeteKennung`, `token`, `neuesPasswort`); `geraeteKennung`
   nur bei gesetztem Schalter (lokal gehalten), **nie** Passwort oder Token im lokalen Speicher;
   nach `200` beim Anmelden `GET /konto` lesen und den Kopf daraus setzen, dann nach `?weiter=`
   zurückführen (Vorgabe `/`, kein fremder Ursprung); Nutzertexte **nicht** als Auszeichnung
   (U3: `x-text`/`x-model`, **kein** `innerHTML` mit Fremdtext); **kein** `http://`/`https://` außer
   dem eigenen Ursprung; keine Fachlogik im Browser (U2).
4. `src/Mys.Web/wwwroot/index.html` — im Kopf ein bedienbarer Verweis „Anmelden" auf
   `/anmelden.html`, sichtbar **nur** ohne Sitzung; sonst nichts (Bereichsleiste, Leerzustand und
   der Verweis „Schreiben" bleiben unverändert).
5. **Kleine Korrektur aus der Abnahme von MYS-06-10** (nur diese zwei Dateien):
   `src/Mys.Web/wwwroot/schreiben.html` und `schreiben.js` — während `laeuft` den Platzhalter
   „Aushang wird gesendet …" zeigen und im Fehlerzustand einen Knopf „Erneut versuchen" anbieten
   (§ 12.7); Erfolgs-, `503`- und Gastverhalten bleiben unverändert.
6. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an
   den Aufräum-Blöcken der übrigen Testdateien): `/anmelden.html` und `/anmelden.js` in
   `EigenePfade` aufnehmen (damit sie die Prüfungen „ohne Adresse, ohne Betreiberangabe, ohne
   `innerHTML`" mitlaufen); `GET /anmelden.html` → `200` `text/html` mit „Anmelden", „Konto
   anlegen", „Passwort vergessen", „E-Mail", „Anzeigename" und „Abmelden"; `anmelden.js` trägt
   `/konto/anmeldung` und `/konto/registrierung` und weiterhin kein `http://`/`https://`;
   `index.html` trägt den Verweis `/anmelden.html`; `POST /api/mys/v1/konto/anmeldung` mit leerem
   Inhalt → `400`; `POST /api/mys/v1/konto/abmeldung` ohne Sitzung → `401`.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Seite ausgeliefert | `GET /anmelden.html` → `200` `text/html` mit den drei Wegen „Anmelden", „Konto anlegen", „Passwort vergessen", den Feldern E-Mail/Passwort/Anzeigename, der Ortssuche und dem Knopf „Abmelden" | unbekannte Datei weiterhin `404`; kein zweiter Anmeldeweg aus A2 heraus |
| Knopf auf A2 | `index.html` trägt einen bedienbaren Verweis „Anmelden" auf `/anmelden.html`, sichtbar nur ohne Sitzung | die Bereiche der Bereichsleiste bleiben abgeschaltet; der Leerzustand „Schreib den ersten Aushang." bleibt Text |
| Nur die vorhandenen Wege | `anmelden.js` spricht ausschließlich `/konto/registrierung`, `/konto/bestaetigung`, `/konto/anmeldung`, `/konto/passwort-reset`, `/konto/passwort-reset/bestaetigen`, `/konto/abmeldung`, `GET /konto` und `GET /orte` an | kein PATCH, kein DELETE außer keinem, kein RWI-Aufruf, keine Änderung an `KontoEndpunkte.cs` oder an Antwortfeldern |
| Anmelden | `200` → Sitzung im httpOnly-Cookie, Kopf über `GET /konto` gesetzt, Rückweg nach `?weiter=<pfad>` (Vorgabe `/`) | `401` → allgemeiner Satz „E-Mail oder Passwort ist falsch, oder das Konto ist gesperrt." mit Code `401`; kein Zurücklegen von Zugangsdaten, keine Auskunft über den Kontobestand |
| Konto anlegen | `201` → Hinweis „Wir haben dir eine E-Mail geschickt" und Feld für den Bestätigungs-Token; Ort über die Ortssuche gewählt (`land=DE`) | `409` → Hinweis auf ein bestehendes Konto mit Code `409`; ohne Ort kein Absenden (`400`); **kein** Token in der Antwort oder Anzeige, **kein** Passwort im Klartext |
| Passwort vergessen | `POST /konto/passwort-reset` → neutrale Rückmeldung ohne Auskunft, ob die E-Mail zu einem Konto gehört; danach Feld für Token und neues Passwort | keine Unterscheidung „Konto vorhanden / nicht vorhanden" in Text, technischem Code oder Anzeigedauer; kein Token in der Antwort |
| Angemeldet bleiben | Schalter gesetzt → `geraeteKennung` geht mit; die Sitzungsdauer bleibt wie vom Dienst gesetzt | Schalter aus → keine Gerätekennung; **keine** Verlängerung der Sitzung behauptet, kein eigenes Ablaufdatum im Browser gesetzt |
| Abmelden | `POST /konto/abmeldung` → `204`, Kopf ohne Namen, Formular wieder bedienbar, Rückkehr zur Nachbarschaft | nach dem Abmelden keine alten Kontodaten, kein Verweis auf A6, kein weiterlaufender Aufruf; ein `401` des Dienstes lässt die Seite sauber stehen |
| Zustände der Seite | während eines Aufrufs Platzhalter „Einen Moment …" und gesperrter Knopf; Fehler mit Satz, technischem Code klein darunter und Knopf „Erneut versuchen" | kein leerer Bildschirm, keine Ausnahme in der Konsole, kein Erfolgssatz bei Fehlschlag |
| A4-Korrektur | beim Senden erscheint „Aushang wird gesendet …"; im Fehlerzustand steht ein Knopf „Erneut versuchen" | Erfolgs- und `503`-Fall bleiben wie abgenommen; kein zweiter Schreibweg, kein neuer Schlüssel beim Wiederholen |
| Kein Zustand des Wirts | ausgelieferte Dateien ohne `http://`/`https://`, ohne Betreiberangabe, ohne Katalog-Ortsnamen, ohne `innerHTML` mit Nutzertext | `GET /api/mys/v1/meta`, `/konto`, `/beitraege` unverändert; keine neue Tabelle, keine Schemaänderung |

**Ausgeschlossen:** keine Ansicht A6, kein Anzeigename ändern, kein Wohnort wechseln, keine
Ortsbestätigung, keine Sitzungsliste, keine Kontolöschung, kein Schreiben außer dem Aushang, keine
Bereichsleiste, kein Melden/Blockieren/Bearbeiten/Löschen, kein SignalR, keine Echtzeit, keine
Installation/PWA, keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`, keine Git-Befehle, keine fremden
Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md`
protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 307 Prüffälle grün (von Hermes
reproduziert: 307 gesamt, 307 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel) folgt
gesammelt in WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
Bericht in `BERICHT.md` mit Kennung **MYS-06-11**, danach Stopp.
