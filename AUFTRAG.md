# Auftrag an Zoo Code

Kennung: MYS-06-32
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06b · Teil 1: SignalR-Browserdatei örtlich und der Echtzeitanschluss im Browser (M43–M45; README §§ 3.8–3.9; U7; T-01, T-03, T-04)

**Voraussetzung:** MYS-06-30 ist abgenommen (Bau 0 Warnungen/0 Fehler, Prüflauf 355 grün — von Hermes
selbst nachgerechnet, siehe `docs/wp-06a-pruefprotokoll.md`). Der Dienstkanal ist fertig und wird **nicht**
angefasst: `src/Mys.Web/Realtime/*`, `DependencyInjection.cs` und alle Endpunktdateien unter `src/Mys.Web/`
bleiben unverändert. Dieser Auftrag ist **nur Oberfläche** (statische Dateien unter `wwwroot/`).

Maßgeblich: `plans/06-echtzeit-pwa.md` (Abschnitt WP-06b), README §§ 3.8–3.9 und die Zeilen M43–M45.
Teil 2 (die Bereiche `calendar` und `poll` in A10/A10-Terminwahl/A11 sowie der Rechtewechsel T-05) folgt
als eigener Auftrag. **Zielpfade aus dem Plan sind verbindlich:** Bibliothek unter `wwwroot/lib/`,
Browserskript unter `wwwroot/js/`.

**Entscheidungen E-MYS-95, E-MYS-96 und E-MYS-97 (gelten, nicht neu verhandeln; stehen in `docs/entscheidungen.md`):**
Der Agent hat MYS-06-31 zu Recht blockiert: `@microsoft/signalr` **10.0.12 ist nicht veröffentlicht** (letzte
10.0.x ist 10.0.11; NuGet `Microsoft.AspNetCore.SignalR.Client` 10.0.12 gibt es dagegen wohl — zwei getrennte
Veröffentlichungen). **E-MYS-97 legt die Fassung auf 10.0.11 fest** (letzte 10.0.x, gleiche Hauptfassung wie
der net10.0-Dienst; auf unpkg nachweislich abrufbar, 47.668 Byte). Keine neue Frage: mit 10.0.11 unverändert
umsetzen. Die SignalR-Browserdatei liegt als `wwwroot/lib/signalr/signalr.min.js` in Fassung **10.0.11** und ist wie
Bootstrap/Alpine frei von `http://`/`https://` (Funktion unverändert), Fassung und SHA-256 in `uistructure.md`
**UI-02**. Der Anschluss steckt im eigenen Skript `wwwroot/js/echtzeit.js`, eine Verbindung je Fenster, nur
bei vorhandener Sitzung; Hinweise erreichen die Ansichten als Dokumentereignis `mys:hinweis` mit
`detail = { bereich }` (ohne Inhalte, ohne Kennungen), Abgleich als `mys:abgleich`.

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Web/wwwroot/lib/signalr/signalr.min.js` (neu)
- `src/Mys.Web/wwwroot/js/echtzeit.js` (neu)
- `src/Mys.Web/wwwroot/index.html`, `src/Mys.Web/wwwroot/beitrag.html`, `src/Mys.Web/wwwroot/gespraeche.html`
  (nur die beiden `<script>`-Verweise ergänzen)
- `src/Mys.Web/wwwroot/app.js`, `src/Mys.Web/wwwroot/beitrag.js`, `src/Mys.Web/wwwroot/gespraeche.js`
  (Zuhörer und Abgleich; keine neuen Fachwege)
- `uistructure.md` (**nur** die Zeile UI-02: Fassung und SHA-256 der neuen Datei ergänzen)
- `tests/Mys.Tests/OberflaecheTests.cs` (Pfadlisten erweitern) — oder eine neue
  `tests/Mys.Tests/EchtzeitOberflaecheTests.cs` im gleichen Muster; nicht beides nötig
- `BERICHT.md`

**Ausgeschlossen:** keine Änderung unter `src/Mys.Web/Realtime/`, an `DependencyInjection.cs`, an
Endpunktdateien oder an anderen `wwwroot/`-Skripten als den drei genannten; keine Änderung an
`datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, `AGENTS.md`, `VORAB-PLAN.md`,
`HERMES-ZOOCODE.md`, `plans/`, `docs/` (außer den Nachweisen unten), `AUFTRAG.md`; keine Änderung unter
`scripts/`; keine neue Tabelle, keine Migration, kein neues NuGet-Paket, keine neue Baukette, kein
RWI-Aufruf; keine Änderung außerhalb des Projektordners; keine Git-Befehle; keine fremden Server; keine
Ausgabe von Zugangsdaten.

### 1. Örtliche SignalR-Browserdatei

Die offizielle Browserdatei der SignalR-JavaScript-Clientbibliothek **@microsoft/signalr 10.0.11**
(`dist/browser/signalr.min.js`) nach `src/Mys.Web/wwwroot/lib/signalr/signalr.min.js` legen. Wie bei
Bootstrap und Alpine alle `http://`- und `https://`-Vorkommen entfernen (z. B. in Kommentaren); die
Funktion bleibt unverändert. Fassung und **SHA-256 der abgelegten** Datei in `uistructure.md` **UI-02**
eintragen. Die Datei enthält keinen Betreibernamen und keine Heimatadresse.

### 2. Der Echtzeitanschluss im Browser (`wwwroot/js/echtzeit.js`)

- Eine **einzige** Verbindung je Fenster, auch bei mehrfachem Laden des Skripts (Modul mit merkbarem
  Zustand). Aufbau nur, wenn eine Sitzung besteht: zuerst `GET /api/mys/v1/konto`; bei Erfolg verbinden,
  sonst nichts tun (Gast liest über REST, M45). Die Adresse ergibt sich aus der API-Basis
  (`/api/mys/v1/realtime`) und wird **relativ** gebildet, nie absolut.
- Die Ereignisbehandlung **vor** dem Start registrieren: `on("Changed", …)`, danach `start()`. Ein
  fehlgeschlagener **Erststart** wird wie ein Abbruch erneut versucht (die eingebaute automatische
  Wiederverbindung allein startet einen fehlgeschlagenen Erststart nicht neu).
- Wiederverbindung mit **wachsenden Abständen** (begrenzte Folge, genau **ein** Versuch gleichzeitig),
  danach erst manuell; „Erneut versuchen“ ist bedienbar. Kein dauerhaftes Abfragen aller Kanäle.
- Ruhiger Status bei unterbrochener Echtzeit („Neue Hinweise kommen gerade nicht an“); die Anwendung
  bleibt bedienbar, **REST bleibt maßgeblich** (M44). SignalR-Ausfall ist **nicht** Netzausfall.
- Ein `Changed` mit `bereich` löst ein Dokumentereignis **`mys:hinweis`** mit `detail = { bereich }` aus
  (keine Inhalte, keine Kennungen). Zusätzlich meldet das Skript **`mys:abgleich`** (ohne `detail`) nach
  erfolgreichem Start, nach Wiederkehr der Verbindung und bei Fokuswechsel (`visibilitychange` / `focus`).
- Beim Abmelden alle Wiederholungen abbrechen und die Verbindung schließen; keine privaten Inhalte im
  dauerhaften Speicher (es bleibt bei `mys.ort` und `mys.thema`). Doppelte oder schnell aufeinanderfolgende
  Hinweise bündeln: höchstens ein Nachziehen je Ansicht.

### 3. Ansichten dieses Teils

- **A2 (`index.html`/`app.js`):** `index.html` lädt `/lib/signalr/signalr.min.js` und `/js/echtzeit.js`.
  Bei `mys:hinweis { bereich: "board" }` erscheint der Streifen **„Neue Beiträge anzeigen“**, ohne die
  Leseposition zu verschieben (M43); erst der Griff lädt neu. Bei `mys:abgleich` lädt A2 neu (bündeln,
  keine doppelte parallele Ladung).
- **A3 (`beitrag.html`/`beitrag.js`):** lädt beide Skripte; bei `board`/`inbox` lädt sie die betroffenen
  Listen (Antworten, Zusagen) nach; bei `mys:abgleich` den aktuellen Stand.
- **A8 (`gespraeche.html`/`gespraeche.js`):** lädt beide Skripte; bei `inbox` lädt sie den offenen
  Gesprächsverlauf nach und führt ihn anhand stabiler Nachrichtenkennungen zusammen (keine Dublette,
  kein gelöschter Text, T-04).
- Keine Ansicht sendet Inhalte im Hinweis, kein Signal vor der Speicherung, keine Lesebestätigung.

### 4. Tests

Im Muster von `tests/Mys.Tests/OberflaecheTests.cs`:

- die neuen Pfade `/lib/signalr/signalr.min.js` und `/js/echtzeit.js` in die Pfadlisten aufnehmen, sodass
  der bestehende Auslieferungs- und der Adress-Test sie abdecken (200; kein `http://`/`https://`, kein
  Betreibername);
- `/js/echtzeit.js` enthält `mys:hinweis` und `mys:abgleich` und registriert die Behandlung vor dem Start;
  der Hinweis trägt keine Inhalte oder Kennungen;
- die drei Ansichtsdateien laden `/lib/signalr/signalr.min.js` und `/js/echtzeit.js`.

### 5. Nachweis, der im Bericht zu benennen ist

Was automatisiert nicht prüfbar ist (echte Wiederverbindung, Statusanzeige im Browser), im Bericht offen
benennen; die Browsernachweise T-01, T-03 und T-04 gehören in den Nachweis zu WP-06e (echtes Gerät), nicht
in diesen Auftrag. Sie hier **nicht** als bestanden behaupten.

**Abnahme:**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — kein Fehlschlag; Gesamtzahl nennen | kein Fall übersprungen; Zahlen selbst nennen |
| Bibliothek | `signalr.min.js` wird ausgeliefert; Fassung 10.0.11 und SHA-256 stehen in `uistructure.md` UI-02 und stimmen mit der abgelegten Datei | Datei enthält kein `http://`/`https://`, keinen Betreibernamen; kein CDN-Verweis |
| Anschluss | genau eine Verbindung je Fenster; Ereignisbehandlung vor `start()`; keine Verbindung ohne Sitzung | kein absoluter Adressaufbau; kein Nachladen der Bibliothek aus fremder Quelle |
| Status und Wiederanschluss | wachsende Abstände, begrenzte Folge, danach manuell; ruhiger Status; REST bleibt bedienbar | kein dauerhaftes Abfragen aller Kanäle; SignalR-Ausfall wird nicht als Netzausfall gezeigt |
| Abgleich | `board`/`inbox` ohne Neuladen; Abgleich nach Start, Wiederkehr und Fokus; doppelte Hinweise gebündelt | andere Bereiche `calendar`/`poll` werden hier **nicht** bedient (Teil 2); kein Signal vor der Speicherung |
| Umfang | nur die im Auftrag genannten Dateien geändert | keine Änderung an `src/Mys.Web/Realtime/`, `DependencyInjection.cs`, Endpunktdateien, `wwwroot/`-Skripten außer den drei; keine neue Tabelle, kein Paket, keine Baukette |

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf
selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht in
`BERICHT.md` mit Kennung **MYS-06-32**, danach Stopp.
