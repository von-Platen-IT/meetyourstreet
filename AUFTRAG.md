# Auftrag an Zoo Code

Kennung: MYS-06-33
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06b · Teil 2: die Bereiche `calendar` und `poll` in A10, A10-Terminwahl und A11; Rechtewechsel im Browser (M43–M45; README § 3.8; U7; API-05; T-02/T-04/T-05)

**Voraussetzung:** MYS-06-32 ist abgenommen (Bau 0 Warnungen/0 Fehler, Prüflauf 358 grün — von Hermes
selbst nachgerechnet, siehe `docs/wp-06b-pruefprotokoll.md`). Der Browseranschluss
`src/Mys.Web/wwwroot/js/echtzeit.js` und die örtliche SignalR-Bibliothek
`src/Mys.Web/wwwroot/lib/signalr/signalr.min.js` sind fertig und werden **nicht** angefasst — sie werden
von den neuen Ansichten nur geladen. Ebenfalls unverändert: der Dienstkanal `src/Mys.Web/Realtime/*`,
`DependencyInjection.cs`, alle Endpunktdateien und die bereits angeschlossenen Ansichten A2, A3, A8.

Maßgeblich: `plans/06-echtzeit-pwa.md` (Abschnitt WP-06b), README § 3.8 (Zeilen M43–M45) und
`uistructure.md` §§ 14 (A11), 17 (A10) und 18 (A10-Terminwahl). Dies ist der **letzte** Teil von WP-06b;
WP-06c (Installation, M46) folgt als eigener Auftrag.

**Entscheidungen E-MYS-98 und E-MYS-99 (gelten, nicht neu verhandeln; stehen in `docs/entscheidungen.md`):**
- **E-MYS-98:** A11 lauscht auf `calendar`; die Terminwahl auf `calendar` und `poll`; A10 auf `board`.
  Jede Ansicht ruft bei `mys:hinweis` **und** bei `mys:abgleich` ihre **vorhandene** Ladefunktion erneut
  auf, gebündelt (höchstens ein Nachziehen je Ansicht, Muster `echtzeitLaeuft`/`echtzeitAusstehend` aus
  `beitrag.js`). Alle drei laden `/lib/signalr/signalr.min.js` und `/js/echtzeit.js`.
- **E-MYS-99:** Rechtewechsel ohne neue Speicherung — der Abgleich über `mys:abgleich` (Start, Wiederkehr,
  Fokus) liest neu; eine `401`/`403`-Antwort der Ladefunktion leert den gezeigten Stand und leitet nach
  `/anmelden.html` bzw. zeigt den Satz aus § 14.7/§ 18.7.

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Web/wwwroot/initiative.html`, `src/Mys.Web/wwwroot/initiative.js` (A10)
- `src/Mys.Web/wwwroot/termine.html`, `src/Mys.Web/wwwroot/termine.js` (A11)
- `src/Mys.Web/wwwroot/terminwahl.html`, `src/Mys.Web/wwwroot/terminwahl.js` (A10-Terminwahl)
- `uistructure.md` (**nur** die neue Zeile UI-10 in § 10, Wortlaut in Punkt 4)
- `tests/Mys.Tests/OberflaecheTests.cs` (Pfadlisten und neue Tests) — oder eine neue
  `tests/Mys.Tests/EchtzeitOberflaecheTests.cs` im gleichen Muster; nicht beides nötig
- `BERICHT.md`

**Ausgeschlossen:** keine Änderung an `src/Mys.Web/wwwroot/js/echtzeit.js`, an
`src/Mys.Web/wwwroot/lib/signalr/signalr.min.js`, unter `src/Mys.Web/Realtime/`, an
`DependencyInjection.cs`, an Endpunktdateien oder an anderen `wwwroot/`-Dateien als den sechs genannten;
keine Änderung an `datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, `AGENTS.md`,
`VORAB-PLAN.md`, `HERMES-ZOOCODE.md`, `plans/`, `docs/` (außer den Nachweisen unten), `AUFTRAG.md`;
keine Änderung unter `scripts/`; keine neue Tabelle, keine Migration, kein neues NuGet-Paket, keine neue
Baukette, kein RWI-Aufruf; keine Änderung außerhalb des Projektordners; keine Git-Befehle; keine fremden
Server; keine Ausgabe von Zugangsdaten.

### 1. Anschluss der drei Ansichten

In `initiative.html`, `termine.html` und `terminwahl.html` je die beiden Verweise ergänzen, genau wie in
`index.html` (Zeilen 231–232), vor den Bootstrap-/Alpine-Verweisen:

```html
<script src="/lib/signalr/signalr.min.js" defer></script>
<script src="/js/echtzeit.js" defer></script>
```

### 2. Reaktion je Ansicht (E-MYS-98)

- **A11 (`termine.js`):** lauscht auf `mys:hinweis` mit `detail.bereich === 'calendar'` und auf
  `mys:abgleich`; ruft die vorhandene Ladefunktion der Terminliste (`datenLaden`) erneut auf, gebündelt
  nach dem Muster aus `beitrag.js` (`echtzeitLaeuft`/`echtzeitAusstehend`, höchstens ein Nachziehen).
- **A10-Terminwahl (`terminwahl.js`):** lauscht auf `mys:hinweis` mit `calendar` **oder** `poll`; lädt die
  Wahl neu (`wahlLaden`); bei `mys:abgleich` die Seite neu lesen (`initiativeLaden` und `wahlLaden`),
  gebündelt.
- **A10 (`initiative.js`):** lauscht auf `mys:hinweis` mit `board` und auf `mys:abgleich`; liest die
  Initiativseite neu (`initiativeLaden`), gebündelt.
- Keine Ansicht sendet Inhalte oder Kennungen im Hinweis, kein Signal vor der Speicherung, keine
  Lesebestätigung. Kein `localStorage`, kein `innerHTML`, keine absolute Adresse; Helfer aus `app.js`
  (`window.Mys`) benutzen. Der Zuhörer enthält **keine** Fachlogik und **keinen** neuen Schreibweg.

### 3. Rechtewechsel (E-MYS-99; M45)

- Eine `401`/`403`-Antwort aus der eigenen Ladefunktion führt wie bisher zur Weiterleitung nach
  `/anmelden.html` bzw. zum passenden Satz (§ 14.7, § 18.7); der zuvor angezeigte Stand wird **geleert**,
  bevor weitergeleitet wird, damit nach Sitzungsende keine alten Inhalte stehen bleiben.
- Der Abgleich über `mys:abgleich` (Start, Wiederkehr, Fokus/`visibilitychange`) deckt den
  Kontowechsel-Fall über Zurücknavigation ab, ohne neue Speicherung.

### 4. UI-10 (Wortlaut, in `uistructure.md` § 10 als neue Zeile einfügen)

```text
| UI-10 | Echtzeitanschluss der Ansichten | `[ENT]` | A2, A3, A8, A10, A10-Terminwahl und A11 laden `/lib/signalr/signalr.min.js` und `/js/echtzeit.js` (E-MYS-96). A2: `board`; A3: `board`/`inbox`; A8: `inbox`; A10: `board`; A10-Terminwahl: `calendar`/`poll`; A11: `calendar`; bei `mys:abgleich` liest jede Ansicht ihren Stand neu, höchstens ein Nachziehen je Ansicht (E-MYS-98, E-MYS-99). Fassung und Prüfsumme siehe UI-02 | — |
```

### 5. Tests

Im Muster von `tests/Mys.Tests/OberflaecheTests.cs`:

- Vor dem Ergänzen der Pfadlisten prüfen, ob `/lib/signalr/signalr.min.js` und `/js/echtzeit.js` sowie
  `/termine.js`, `/terminwahl.js`, `/initiative.js` aus MYS-06-32 bereits in den Listen stehen — nichts
  doppelt eintragen.
- neue Tests: jede der drei HTML-Dateien (`/initiative.html`, `/termine.html`, `/terminwahl.html`) lädt
  `/lib/signalr/signalr.min.js` und `/js/echtzeit.js`;
- jedes der drei Skripte (`/initiative.js`, `/termine.js`, `/terminwahl.js`) enthält
  `document.addEventListener('mys:hinweis'` und `mys:abgleich` und den erwarteten Bereich
  (`termine.js`: `calendar`; `terminwahl.js`: `calendar` und `poll`; `initiative.js`: `board`);
- die drei Skripte enthalten kein `http://`/`https://`, kein `innerHTML`, keine absolute Adresse.

### 6. Nachweis, der im Bericht zu benennen ist

Was automatisiert nicht prüfbar ist (echte Wiederverbindung, Statusanzeige, Mehrfenster-Abgleich),
offen benennen; die Browsernachweise T-02, T-04 und T-05 gehören in den Nachweis zu WP-06e (echtes
Gerät), nicht in diesen Auftrag. Sie hier **nicht** als bestanden behaupten.

**Abnahme:**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — kein Fehlschlag; Gesamtzahl nennen | kein Fall übersprungen; Zahlen selbst nennen |
| Anschluss | A10, A10-Terminwahl und A11 laden beide Skripte; je Ansicht höchstens ein Nachziehen | kein eigenes Verbinden in einer Ansicht; keine zweite Verbindung; kein Nachladen der Bibliothek aus fremder Quelle |
| Bereiche | A11 ← `calendar`; Terminwahl ← `calendar`/`poll`; A10 ← `board` (E-MYS-98) | Hinweis trägt keine Inhalte und keine Kennungen; kein Signal vor der Speicherung |
| Rechtewechsel | `401`/`403` leert die Anzeige und führt zu A1 bzw. zum Satz; Abgleich bei Fokus (E-MYS-99) | alte Inhalte bleiben nach Sitzungsende nicht stehen; keine Rechte im Browser gespeichert |
| Umfang | nur die im Auftrag genannten Dateien geändert | keine Änderung an `echtzeit.js`, `signalr.min.js`, `Realtime/`, `DependencyInjection.cs`, Endpunktdateien, anderen `wwwroot/`-Dateien; keine neue Tabelle, kein Paket, keine Baukette |

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf
selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht in
`BERICHT.md` mit Kennung **MYS-06-33**, danach Stopp.
