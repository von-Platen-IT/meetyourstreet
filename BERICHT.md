# Rueckmeldung von Zoo Code

Kennung: MYS-12-33
Status: BLOCKIERT

## Auftrag

WP-12-33 · Fähigkeiten und Leihangebote, Teil 3: Anzeige am Beitrag

Der vollstaendige Auftrag steht in AUFTRAG.md (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in docs/entscheidungen.md als E-MYS-177.

## Hermes · Prüfergebnis und Haltegrund (01.01.2027)

**Angenommen.** Paket selbst geprüft und nachgefahren: `dotnet build -c Release Mys.slnx`
fehlerfrei (0 Warnungen, 0 Fehler); `dotnet test --solution Mys.slnx --no-build -c Release`
in frischer Prüf-DB `mys_test_h1645` (Port 5435): **548 gesamt, 548 erfolgreich,
0 fehlgeschlagen**. Stichproben bestätigt: `LesenJeBeitragAsync` filtert auf `stand`;
`BeitragVerlaufKopf.leihangebot` nur mit `leserKontoId` gefüllt (Gast wie Antworten `null`);
`BeitragLeihangebotKopf` ohne Konto-Kennung; Anzeige-Block und Knopf „Leihangebot zurückziehen“
nur bei `eigenerBeitrag() && beitrag.leihangebot`; `sw.js` `FASSUNG = 'v26'` samt Nachzug in den
drei Oberflächenprüfungen; kein RWI-Aufruf, keine neue Tabelle.

**Haltegrund (gewollt, kein Fehler):** Der mys-Faden dieser Runde ist damit beendet — es wird in
mys **keine neue Kennung** vergeben (Plan ab 01.01.2027, 16:00; Bernds Papier „Sichtbarkeit der
Beiträge“). Die Arbeit geht im RWI weiter: dort liegt `RWI-12-1` (Vertrag 2.5, nur Dokumente)
bereits mit `Freigabe: BEREIT` / `Auto-Weiter: JA` / `Status: AUSSTEHEND` in `AUFTRAG.md` und
`BERICHT.md`.

**Was Bernd tun muss:** in VS Code den Ordner wechseln auf `/home/bernd/webprojects/rwi`
(im selben Fenster, Zoo-Code-Panel offen). Der RWI-Wächter startet die Aufgabe dann selbst;
Beleg `tail -3 ~/rwi-ipc/auto.log`. Nach `RWI-12-2` kommt mys mit `MYS-13-01` (Doku Treffpunkte
und Sichtbarkeit) wieder an die Reihe.

## Ergebnis

Umgesetzt wie beauftragt; keine neue Tabelle, keine Migration, kein neuer Endpunkt, kein RWI-Aufruf.

### Ausgangslage (belegt)
- `src/Mys.Data/BeitragVerlaufAblaeufe.cs`: Feld `termin` im Kopf (Z. 29), `BeitragTerminKopf` (Z. 35–46), Konstruktor mit fuenf Repositories (Z. 86–98), Nachladen des Termins ueber `TerminRepository.LesenJeBeitragAsync` (Z. 137–156) — als Muster uebernommen.
- `src/Mys.Data/LeihangebotRepository.cs`: `LesenAsync` (Z. 91), `OffeneListeAsync` (Z. 132); ein Lesen je Beitrag fehlte.
- `db/mys-schema.sql` Z. 574–588: `leihangebot` mit `beitrag_id uuid NOT NULL UNIQUE`, `art`, `gegenstand`, `stand`, `angeboten_am`.
- `src/Mys.Web/wwwroot/beitrag.html` Z. 90–102 Terminblock, Z. 182–228 Aktionsknöpfe; `beitrag.js` Z. 110–123 `init()`, Z. 189 `verlaufLaden()`, Z. 231 `erneutVersuchen()`, Z. 278 `eigenerBeitrag()`.
- `docs/01-mys-schnittstelle.md` Z. 94–96 Leihangebot-Endpunkte; Zeile 28 (Einzelbeitrag) fuehrte `leihangebot` noch nicht.

### Aenderungen
- `src/Mys.Data/LeihangebotRepository.cs` Z. 103: `LesenJeBeitragAsync(Guid beitragId)` — `SELECT * FROM leihangebot WHERE beitrag_id = @BeitragId AND stand = @Stand` mit Parametern; zurueckgezogene Angebote liefern `null`.
- `src/Mys.Data/BeitragVerlaufAblaeufe.cs`: neuer Record `BeitragLeihangebotKopf` (Z. 53) mit `leihangebot_id`, `art`, `gegenstand`, `angeboten_am` (Text ueber `Zeitpunkt.AlsUtcText`), keine Konto-Kennung; `BeitragVerlaufKopf` am Ende um `leihangebot` (Default `null`, Z. 30) erweitert; Konstruktor um `LeihangebotRepository` als sechsten Parameter (Z. 96/111); Ablauf Z. 172–185 fuellt `Leihangebot` nur bei gesetztem `leserKontoId` (Gast `null`), Antworten ergeben von selbst `null`.
- `src/Mys.Data/DependencyInjection.cs` Z. 28: `services.AddSingleton<LeihangebotRepository>();`.
- `src/Mys.Web/wwwroot/beitrag.html` Z. 102–109: Block im Kopf (`x-show="beitrag && beitrag.leihangebot"`) mit Abzeichen „Fähigkeit“/„Leihe“, Gegenstand kraeftig, „angeboten <Zeit>“ ueber `zeitText`; Z. 235–239 Knopf „Leihangebot zurückziehen“ nur bei `eigenerBeitrag() && beitrag.leihangebot`; Z. 241–246 Fehleranzeige mit `detail`-Text und Code klein darunter.
- `src/Mys.Web/wwwroot/beitrag.js` Z. 107–109 Zustand `leihangebotLaeuft`/`leihangebotFehlerText`/`leihangebotFehlerCode`; Z. 1120–1152 `leihangebotZurueckziehen()`: `DELETE /api/mys/v1/leihangebote/<leihangebot_id>` mit `credentials: 'same-origin'`, `204` laedt den Verlauf neu (`verlaufLaden(true)`), `401` bleibt still, sonst `detail`-Text mit Code, kein zweiter Versuch, kein `ausfall`-Zustand.
- `src/Mys.Web/wwwroot/sw.js` Z. 9: `FASSUNG = 'v26'`.
- `uistructure.md`: § 5.4 neue Zeile 12 „Leihangebot zurückziehen“; § 5.5 neuer Punkt „Leihangebot“; § 19.5 (A12) um „Teil 3 mit `MYS-12-33` (Anzeige am Beitrag)“ ergaenzt; UI-02 um Pruefsummen fuer `beitrag.html` (`30046bb2…`), `beitrag.js` (`c707770d…`), `sw.js` Fassung `v26` (`1adbcd9f…`) erweitert.
- `README.md` § 1.8 Z. 237: Eintrag `**12-33** eine Fähigkeit oder ein Leihangebot ist am Beitrag zu sehen (gebaut)` angehaengt.
- `docs/01-mys-schnittstelle.md` Z. 28: Feld `leihangebot` (`leihangebot_id`, `art`, `gegenstand`, `angeboten_am`) oder `null`, nur fuer angemeldete Konten, keine Konto-Kennung (E-MYS-177).
- `docs/entscheidungen.md` unveraendert.

### Pruefungen
- `tests/Mys.Tests/LeihangebotEndpunktTests.cs` Z. 500 `AnzeigeAmBeitrag`: (a) offenes Angebot mit Sitzung traegt `leihangebot` mit `gegenstand`/`art`/`angeboten_am` und ohne Konto-Kennung; (b) Beitrag ohne Angebot `leihangebot: null`; (c) nach `DELETE` wieder `null`; (d) Gast ohne Sitzung `null`.
- `tests/Mys.Tests/OberflaecheTests.cs` Z. 1666 `LeihangebotAmBeitragAnzeigenUndZurueckziehen`: Block in `beitrag.html`, `@click="leihangebotZurueckziehen()"`, `'Fähigkeit' : 'Leihe'`, Methode und `'/leihangebote/'` mit `credentials: 'same-origin'` in `beitrag.js`.
- Fassung `v26` nachgezogen in `OberflaecheTests.cs` (Z. 1225, 1574, 1606, 1626), `VerlaufOberflaecheTests.cs` Z. 154 und `KontoVoreinstellungenOberflaecheTests.cs` Z. 144 (beide pruefen `sw.js` ebenfalls).
- `DROP … CASCADE`-Listen unveraendert; keine neue Tabelle.
- `dotnet build -c Release Mys.slnx`: **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx -c Release` in frischer Pruefdatenbank `mys_test_zoo1233` (Port 5435, Passwort per `ALTER USER` aus `~/.mys-db-pw`): **548 gesamt, 548 erfolgreich, 0 fehlgeschlagen, 0 uebersprungen** (10 m 31 s). Bisher 546, dazu die zwei neuen Faelle.

### Abnahmepunkte
- Doku geaendert und widerspruchsfrei; `leihangebot` erscheint nirgends mit Konto-Kennung.
- Kein Ranking, kein Zaehler, keine Verfuegbarkeit, keine Anschrift.
- Gast sieht den Block nicht und die API liefert ihm `null`.
- Nach dem Zurueckziehen liefert die Abfrage `null` (nicht nur ausgeblendet).

### Fehlende Nachweise
- Keine.
