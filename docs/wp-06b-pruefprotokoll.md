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

## MYS-06-33 · WP-06b Teil 2: die Bereiche `calendar` und `poll` in A10-Terminwahl und A11, `board` in A10; Rechtewechsel im Browser (M43–M45; E-MYS-98, E-MYS-99) — abgenommen am 27.12.2026

- **Bericht:** `FERTIG`, keine blockierende Frage. Bericht nennt ehrlich, was automatisiert nicht
  prüfbar ist (echte Wiederverbindung, Statusanzeige, Mehrfenster-Abgleich); T-02/T-04/T-05 bleiben
  bei WP-06e.
- **Dateiumfang:** geändert/neu zur Auftragszeit 11:42 — `wwwroot/initiative.html`/`initiative.js`,
  `termine.html`/`termine.js`, `terminwahl.html`/`terminwahl.js`, `uistructure.md` (nur UI-10),
  `tests/Mys.Tests/OberflaecheTests.cs`, `BERICHT.md`. Keine Änderung an `js/echtzeit.js`,
  `lib/signalr/signalr.min.js`, `Realtime/`, `DependencyInjection.cs`, Endpunktdateien, weiteren
  `wwwroot/`-Dateien, `scripts/`. Die Hermes-eigenen Dateien (`AUFTRAG.md`, `docs/entscheidungen.md`,
  `docs/wp-06b-pruefprotokoll.md`) sind abgezogen.
- **UI-10:** Zeile in `uistructure.md` § 10 (Z. 455) stimmt wörtlich mit dem beauftragten Wortlaut
  überein (A2 `board`; A3 `board`/`inbox`; A8 `inbox`; A10 `board`; A10-Terminwahl
  `calendar`/`poll`; A11 `calendar`; `mys:abgleich` liest neu, höchstens ein Nachziehen).
- **Anschluss/Reaktion:** alle drei HTML laden `/lib/signalr/signalr.min.js` und `/js/echtzeit.js`
  (initiative.html 176–177, termine.html 173–174, terminwahl.html 212–213) **vor** den
  Bootstrap-/Alpine-Verweisen. Jede JS bündelt über `echtzeitLaeuft`/`echtzeitAusstehend` (ein
  Nachziehen), Hören auf `mys:hinweis` mit `detail.bereich` (A11 `calendar`, Terminwahl
  `calendar`/`poll`, A10 `board`) und auf `mys:abgleich`; kein `innerHTML`, kein `http://`/`https://`,
  keine absolute Adresse. Kein Signal vor der Speicherung, keine Lesebestätigung.
- **Rechtewechsel (E-MYS-99):** die Ladefunktionen behandeln `401` (Anzeige leeren + Weiterleitung
  bzw. Satz) und `403` (Anzeige leeren); `anzeigeLeeren()` setzt die jeweiligen Datenbindungen zurück
  (initiative.js Z. 101/148/153, termine.js Z. 80/102/171/176, terminwahl.js Z. 118/169/174).
- **Tests (eigene Nachrechnung):** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler.
  `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435,
  Passwort vorab per `ALTER USER` auf `mys_test_pw` gesetzt) — **359 gesamt, 359 erfolgreich,
  0 fehlgeschlagen, 0 übersprungen** (5m 15s). `--list-tests` bestätigt 359 ermittelte Tests
  (355 `[Fact]` + 1 `[Theory]` mit 4 `[InlineData]`). Der Bericht nannte 360 — eine reine Zählabweichung
  ohne Wirkung auf den Umfang, kein Mangel; im Folgeauftrag als Hinweis gebündelt.
- **Ergebnis:** abgenommen. WP-06b ist vollständig; offene Gerätenachweise T-02/T-04/T-05 gehören zu
  WP-06e. Nächster Schritt: WP-06c (Installation, M46) als MYS-06-34.
