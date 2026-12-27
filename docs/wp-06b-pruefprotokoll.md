# Prüfprotokoll WP-06b · Browseranschluss

Abnahme durch Hermes (Federführung). Jeder Eintrag nennt Kennung, Umfang, eigene Nachrechnung und
Ergebnis.

## MYS-06-32 · WP-06b Teil 1: SignalR-Browserdatei und der Echtzeitanschluss im Browser (M43–M45; E-MYS-95, E-MYS-96, E-MYS-97) — abgenommen am 27.12.2026

- **Bericht:** `FERTIG`, keine blockierende Frage. Bericht nennt ehrlich, was automatisiert nicht prüfbar
  ist (echte Wiederverbindung, Statusanzeige); T-01/T-03/T-04 bleiben bei WP-06e.
- **Dateiumfang:** `find . -newermt '-6 hours' …` gegen die erlaubte Liste gehalten. Geändert/neu:
  `wwwroot/lib/signalr/signalr.min.js` (neu), `wwwroot/js/echtzeit.js` (neu), `index.html`, `beitrag.html`,
  `gespraeche.html` (nur die zwei Skriptverweise), `app.js`, `beitrag.js`, `gespraeche.js` (Zuhörer,
  Bündelung, Abgleich), `uistructure.md` (nur UI-02), `tests/Mys.Tests/OberflaecheTests.cs`, `BERICHT.md`.
  Keine Änderung an `Realtime/`, `DependencyInjection.cs`, Endpunktdateien, weiteren `wwwroot/`-Dateien,
  `scripts/`. Die Hermes-eigenen Dateien (`AUFTRAG.md`, `docs/entscheidungen.md`,
  `docs/wp-06a-pruefprotokoll.md`) sind abgezogen.
- **Bibliothek:** `sha256sum src/Mys.Web/wwwroot/lib/signalr/signalr.min.js` =
  `bca54a930782788f62971d90b75328dceffbbe061c09de4f1f31b20e45b5aa5e` — stimmt mit UI-02 und dem Bericht.
  `grep -c 'http://'` = 0, `grep -c 'https://'` = 0. Fassung 10.0.11 gemäß E-MYS-97.
- **Anschluss (`echtzeit.js`):** eine Verbindung je Fenster (Wächter `window.MysEchtzeit.gestartet`);
  Aufbau nur nach `GET /api/mys/v1/konto` mit Erfolg, sonst nichts; Adresse relativ
  (`/api/mys/v1/realtime`); `on('Changed', …)` **vor** `start()`; fehlgeschlagener Erststart wird über
  `naechsterVersuch()` wiederholt; wachsende Abstände `[1000…16000]`, genau ein Versuch gleichzeitig;
  ruhiger Status mit „Erneut versuchen"; `mys:hinweis` mit `detail = { bereich }` (keine Inhalte,
  keine Kennungen) und `mys:abgleich` nach Start, Wiederkehr und Fokus; Bündelung je Bereich/Abgleich.
- **Ansichten A2/A3/A8:** `index.html`/`beitrag.html`/`gespraeche.html` laden beide Skripte;
  `app.js` zeigt bei `board` „Neue Beiträge anzeigen" ohne Positionssprung; `beitrag.js` und
  `gespraeche.js` ziehen gebündelt nach; `verlaufZusammenfuehren` entdoppelt über `nachrichtId`.
- **Tests (eigene Nachrechnung):** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler.
  `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435,
  Passwort vorab per `ALTER USER` gesetzt) — **358 gesamt, 358 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (5m 45s). Deckt sich mit dem Bericht.
- **Ergebnis:** abgenommen. Offene Gerätenachweise gehören zu WP-06e.
