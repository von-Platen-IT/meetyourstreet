# Auftrag an Zoo Code

Kennung: MYS-06-35
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06d · Netzausfall und Versionswechsel (M47; README § 3.9; T-08/T-09; E-MYS-101, E-MYS-102)

**Voraussetzung:** MYS-06-34 ist abgenommen (Bau 0 Warnungen/0 Fehler, Prüflauf 368 grün — von Hermes
selbst nachgerechnet, siehe `docs/wp-06c-pruefprotokoll.md`). WP-06c ist damit vollständig. Dieser
Auftrag baut den Netzausfall- und Versionswechsel-Teil. Der Fremdeinbau unter abweichendem Unterpfad
(M48, `/_content/`, T-10/T-11) gehört zu WP-06e und ist **hier ausdrücklich nicht** zu bauen.

Maßgeblich: `plans/06-echtzeit-pwa.md` (Abschnitt WP-06d), `README.md` § 3.9 (Zeilen „Ohne Netz",
„Vertrauliche Daten", „Aktualisierung"), `uistructure.md` § 10 (neue Zeile UI-12). Die Entscheidungen
**E-MYS-101** und **E-MYS-102** stehen in `docs/entscheidungen.md` und gelten — nicht neu verhandeln.

**Entscheidung E-MYS-101 (Umfang und Speicherfreigabe — umzusetzen, nicht zu verhandeln):**

- `sw.js` liegt im Anwendungsstamm `src/Mys.Web/wwwroot/sw.js` und wird unter dem Anwendungspfad
  ausgeliefert (**nicht** unter `/_content/`).
- Registrierung **relativ** in `js/pwa.js`: `navigator.serviceWorker.register('sw.js')` — keine
  absolute Adresse, kein `/_content/`-Pfad. Nur bei sicherem Ursprung
  (`window.isSecureContext` bzw. HTTPS oder `localhost`) registrieren; Fehler nur als Konsolen-Notiz,
  die Seite bleibt ohne Registrierung voll benutzbar.
- **Speicherfreigabe als Positivliste** (nie nach Dateiendung, nie „alle erfolgreichen Antworten"):
  `offline.html`, `app.css`, `lib/bootstrap/bootstrap.min.css`, `lib/bootstrap/bootstrap.bundle.min.js`,
  `lib/alpinejs/alpine.min.js`, `lib/signalr/signalr.min.js`, `app.js`, `js/echtzeit.js`, `js/pwa.js`,
  `icons/icon-192.png`, `icons/icon-512.png`, `icons/maskable-192.png`, `icons/maskable-512.png`,
  `icons/apple-touch-icon.png`, `manifest.webmanifest`, `anmelden.js`, `beitrag.js`, `gespraeche.js`,
  `initiative.js`, `konto.js`, `moderation.js`, `schreiben.js`, `termine.js`, `terminwahl.js`,
  `thema.js`.
- **Nicht speichern:** jede HTML-Ansichtsseite, jede Antwort unter `/api/…`, jede SignalR-Aushandlung,
  jede Anmeldeantwort, alles außerhalb der eigenen Auslieferung, jede Antwort mit `Cache-Control:
  no-store`.
- **Behandlung:** Navigationsabrufe (`request.mode === 'navigate'`) zuerst ans Netz; nur bei echtem
  Netzfehler (`TypeError`, nicht bei HTTP 4xx/5xx) `offline.html` mit „Erneut versuchen". Ein
  HTTP-500 bleibt als Serverfehler sichtbar und wird **nicht** durch die Ersatzseite maskiert.
  Freigegebene eigene Dateien aus dem Speicher; alles Übrige unverändert ans Netz durchreichen und
  nie aus dem Speicher bedienen.

**Entscheidung E-MYS-102 (Versionswechsel und Abschaltung — umzusetzen, nicht zu verhandeln):**

- Je Fassung ein eigener Speicher mit Präfix `mys-app-` und Versionsnummer (`mys-app-v1`).
- `install`: nur die Positivliste vorladen; **kein** `skipWaiting`.
- `activate`: ausschließlich eigene alte Speicher mit dem Präfix `mys-app-` löschen
  (`caches.delete`), fremde Speicher unangetastet; danach `clients.claim()`.
- Neue Fassung: der neue Dienst bleibt **wartend**. `js/pwa.js` erkennt den wartenden Dienst
  (`registration.waiting` und/oder `updatefound`/`statechange`) und zeigt einen **schließbaren**
  Hinweis „Neue Fassung verfügbar" mit Knopf „Aktualisieren"; erst auf Klick `skipWaiting` senden und
  nach `controllerchange` neu laden. **Kein erzwungenes Neuladen**, kein Verlust ungesendeten Textes.
- Abschaltung: eine kleine, dokumentierte Hilfsroutine im selben `pwa.js` entfernt die **eigene**
  Registrierung (`registration.unregister()`) und die **eigenen** `mys-app-`-Speicher; fremde
  Registrierungen und Speicher bleiben unberührt.

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Web/wwwroot/sw.js` (neu)
- `src/Mys.Web/wwwroot/offline.html` (neu)
- `src/Mys.Web/wwwroot/js/pwa.js` (ergänzen: Registrierung, Fassungshinweis, Abschalt-Hilfsroutine)
- `uistructure.md` (**nur** die neue Zeile UI-12 in § 10, Wortlaut in Punkt 4)
- `tests/Mys.Tests/PwaOfflineTests.cs` (neu) — oder Ergänzung in `tests/Mys.Tests/PwaTests.cs`; nicht
  beides nötig
- `BERICHT.md`

**Ausgeschlossen:** keine Änderung an `src/Mys.Web/wwwroot/*.html` (der Kopfblock aus E-MYS-100 trägt
bereits `js/pwa.js`; die Registrierung kommt dort hinein), an `lib/**`, `js/echtzeit.js`,
`app.js`/`beitrag.js`/`gespraeche.js`/`initiative.js`/`termine.js`/`terminwahl.js`/`anmelden.js`/
`konto.js`/`moderation.js`/`schreiben.js`/`thema.js`, `app.css`, den Symbolen, dem Manifest, an
`src/Mys.Web/Realtime/**`, `DependencyInjection.cs`, Endpunktdateien, an `datastructure.md`,
`README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, `AGENTS.md`, `VORAB-PLAN.md`,
`HERMES-ZOOCODE.md`, `plans/`, `docs/` (außer den Nachweisen unten), `AUFTRAG.md`; keine Änderung
unter `scripts/`; keine neue Tabelle, keine Migration, kein neues NuGet-Paket, keine neue Baukette,
kein RWI-Aufruf; **keine Systemmeldungen, kein Web-Push, keine Hintergrundsynchronisation, keine
Gerätebenachrichtigungen** (E28 bleibt außerhalb von Stufe 1); keine Änderung außerhalb des
Projektordners; keine Git-Befehle; keine fremden Server; keine Ausgabe von Zugangsdaten.

### 1. Auslieferung und Registrierung

`sw.js` so ablegen, dass mys es unter dem Anwendungspfad ausliefert (relativ erreichbar als `sw.js`
neben den Seiten). Die Registrierung gehört in `js/pwa.js`, relativ, nur bei sicherem Ursprung,
fehlertolerant. Die Seite bleibt ohne Registrierung voll benutzbar.

### 2. `sw.js` (M47)

Nach E-MYS-101: Positivliste vorladen, Navigationsabrufe netz-zuerst mit Ersatzseite nur bei echtem
Netzfehler, freigegebene Dateien aus dem Speicher, alles Übrige durchreichen. Kein Zugriff auf fremde
Dienste oder Speicher. Keine Speicherung nach Dateiendung, keine Speicherung von `/api/…`, SignalR
oder Anmeldeantworten, keine Antwort mit `Cache-Control: no-store`.

### 3. `offline.html` (M47)

Neutrale Ersatzseite **ohne externe Abhängigkeit** (kein Bootstrap, kein CDN, keine fremde Adresse;
schlichtes eigenes CSS im Dokument, relative Adressen). Kurzer Text „Keine Verbindung", Knopf
„Erneut versuchen" (relativ, z. B. Verweis auf `./` bzw. `location.reload()`). Keine Kontokennung,
keine Sitzungsdaten, keine privaten Inhalte; funktioniert später auch unter einem Unterpfad.

### 4. UI-12 (Wortlaut, in `uistructure.md` § 10 als neue Zeile einfügen)

```text
| UI-12 | Netzausfall und Versionswechsel | `[ENT]` | `sw.js` im Anwendungsstamm, relative Registrierung in `js/pwa.js` (sicherer Ursprung); Speicherfreigabe als Positivliste eigener Programmdateien und `offline.html`; Navigation netz-zuerst, Ersatzseite nur bei echtem Netzfehler (kein Ersatz bei HTTP 4xx/5xx); keine HTML-Ansichtsseiten, keine `/api/…`-, SignalR- oder Anmeldeantworten im Speicher; getrennte Fassungsspeicher `mys-app-<n>`, beim Übernehmen nur eigene alte löschen; neue Fassung wartend mit schließbarem „Aktualisieren"-Hinweis, kein erzwungenes Neuladen (E-MYS-101, E-MYS-102) | — |
```

### 5. Tests

Im Muster von `tests/Mys.Tests/PwaTests.cs` (neu `tests/Mys.Tests/PwaOfflineTests.cs` oder dort
ergänzt):

- `GET /sw.js` → `200`; enthält `offline.html`, den Speichernamen mit Präfix `mys-app-`; enthält kein
  `http://`/`https://`, kein `/_content/`, keinen Eintrag `'/api/` in der Vorladeliste.
- `GET /offline.html` → `200`; enthält „Erneut versuchen"; keine Angabe `http://`/`https://`, kein
  Bootstrap-/Alpine-Verweis.
- `js/pwa.js` enthält `serviceWorker.register`, die relative Adresse `'sw.js'` und **nicht**
  `/_content/`; die Registrierung ist an einen sicheren Ursprung gebunden (`isSecureContext` o. ä.).
- `js/pwa.js` enthält den Fassungshinweis (`waiting`/`updatefound` und „Aktualisieren") und die
  Abschalt-Hilfsroutine (`unregister`); enthält kein `http://`/`https://`, kein `innerHTML`.
- Gegenprobe: keine Ansicht registriert den Dienst selbsttätig und keine Ansicht erzwingt ein
  Neuladen (kein `skipWaiting`/`location.reload` in den HTML-Seiten); der Ersatzweg löst nur bei
  Netzfehler aus (im `sw.js` steht die Ersatzseite nicht als Antwort auf einen Serverfehler-Status).

### 6. Nachweis, der im Bericht zu benennen ist

Was automatisiert nicht prüfbar ist (echtes Trennen des Netzes mit laufendem Hintergrunddienst,
Serverfehler 500 im echten Betrieb, Wechsel der Fassung ohne Textverlust) offen benennen. Die
Gerätefälle T-08/T-09 gehören zur Einbauprobe WP-06e und hier **nicht** als bestanden behaupten.

**Abnahme:**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — kein Fehlschlag; Gesamtzahl selbst nennen | kein Fall übersprungen |
| Registrierung | `sw.js` unter dem Anwendungspfad abrufbar; `js/pwa.js` registriert relativ und nur bei sicherem Ursprung | keine `/_content/`-Adresse, keine absolute Registrierung |
| Speicherliste | Positivliste im `sw.js`; enthält `offline.html` | kein `/api/`, kein SignalR, keine Anmeldeantwort, kein HTML-Ansichtsblatt im Speicher |
| Navigation | Netz zuerst; echte Netzfehler zeigen `offline.html` mit „Erneut versuchen" | HTTP 4xx/5xx bleiben als Serverfehler sichtbar, keine Ersatzseite |
| Fassungswechsel | getrennte `mys-app-`-Speicher; neue Fassung wartend mit schließbarem „Aktualisieren" | kein erzwungenes Neuladen, kein Verlust ungesendeten Textes |
| Umfang | nur die im Auftrag genannten Dateien geändert | keine Änderung an `wwwroot/*.html`, `lib/`, `echtzeit.js`, den Ansichtsskripten, `Realtime/`; kein Web-Push, keine Systemmeldung, keine Hintergrundsynchronisation, keine neue Tabelle, kein Paket |

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort —
vor dem Lauf selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht
in `BERICHT.md` mit Kennung **MYS-06-35**, danach Stopp.
