# Auftrag an Zoo Code

Kennung: MYS-12-33
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-33 · Fähigkeiten und Leihangebote, Teil 3: Anzeige am Beitrag

Rolle: **Daten, Dienst, Oberfläche und Prüfungen** — aber nur für die Anzeige des Leihangebots am
Einzelbeitrag. Kein neuer Endpunkt, keine neue Tabelle, keine Migration, kein RWI-Aufruf.
Nicht Teil des Pakets: `src/Mys.Web/LeihangeboteEndpunkte.cs`, `src/Mys.Web/BeitragEndpunkte.cs`,
`src/Mys.Web/DependencyInjection.cs`, `src/Mys.Data/BeitragRepository.cs`, `db/mys-schema.sql`,
`src/Mys.Core/**`, `scripts/`, `docs/entscheidungen.md`, `AUFTRAG.md`, `BERICHT.md`.
Grundlage: M40 (README § 7.3), Teil 1 mit `MYS-12-31` (Tabelle und Dienst), Teil 2 mit `MYS-12-32`
(Liste und Eingabe), Entscheidung `docs/entscheidungen.md` **E-MYS-177**.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `src/Mys.Data/BeitragVerlaufAblaeufe.cs`: Z. 19–29 Feld `termin` im `BeitragVerlaufKopf`,
   Z. 35–44 `BeitragTerminKopf`, Z. 78–100 Konstruktor (fünf Repositories), Z. 137–156 das Nachladen
   des Termins über `TerminRepository.LesenJeBeitragAsync`, danach der Aufbau des Kopfes.
   **Das ist das Muster für diesen Auftrag.**
2. `src/Mys.Data/LeihangebotRepository.cs`: Z. 91 `LesenAsync(leihangebotId)`, Z. 132
   `OffeneListeAsync` — ein Lesen **je Beitrag** fehlt.
3. `db/mys-schema.sql` Z. 574–588: Tabelle `leihangebot`, `beitrag_id uuid NOT NULL UNIQUE`,
   `art` (`faehigkeit`/`leihe`), `gegenstand` (3–80), `stand` (`angeboten`/`zurueckgezogen`),
   `angeboten_am`. Ein Beitrag hat also höchstens **ein** Angebot.
4. `src/Mys.Web/wwwroot/beitrag.html` Z. 90–102 (Terminblock im Kopf, `x-show="beitrag && beitrag.termin"`)
   und die Aktionsknöpfe darunter; `src/Mys.Web/wwwroot/beitrag.js` Z. 110–124 `init()`,
   Z. 189 `verlaufLaden()`, Z. 231 `erneutVersuchen()`, Z. 278 `eigenerBeitrag()`.
5. `docs/01-mys-schnittstelle.md` Z. 94–96 (Leihangebot-Endpunkte) und die Tabellenzeile für
   `GET /api/mys/v1/beitraege/{beitrag_id}` — dort fehlt `leihangebot`.

### Umsetzung

**1. Lesen je Beitrag — `src/Mys.Data/LeihangebotRepository.cs`**
Neue Methode `public async Task<LeihangebotEintrag?> LesenJeBeitragAsync(Guid beitragId)`:
dieselben Spalten wie `LesenAsync` (Z. 91), Bedingung `beitrag_id = @beitrag_id AND stand = 'angeboten'`,
Parameter statt Zeichenkettenaufbau. Zurückgezogene Angebote liefern `null`.

**2. Kopf des Einzelbeitrags — `src/Mys.Data/BeitragVerlaufAblaeufe.cs`**
- Neuer Record `BeitragLeihangebotKopf` mit `[JsonPropertyName]`-Namen **in der Schreibweise der
  bestehenden Records**: `leihangebot_id`, `art`, `gegenstand`, `angeboten_am` (Text über
  `Zeitpunkt.AlsUtcText`, wie beim Termin). **Keine** Konto-Kennung.
- `BeitragVerlaufKopf` bekommt am **Ende** (nach `termin`) das Feld
  `[property: JsonPropertyName("leihangebot")] BeitragLeihangebotKopf? Leihangebot = null`.
  Bestehende Felder nicht umsortieren, keinen bestehenden Namen ändern.
- Konstruktor um `LeihangebotRepository leihangebote` als **sechsten** Parameter erweitern.
- Im Ablauf: `Leihangebot` nur füllen, wenn `leserKontoId` gesetzt ist (angemeldetes Konto) —
  für Gäste bleibt es `null`, so wie `GET /api/mys/v1/leihangebote` eine Sitzung verlangt
  (E-MYS-177). Für Antworten (`elternbeitrag_id` gesetzt) ergibt die Abfrage von selbst `null`;
  kein Sonderfall nötig.

**3. Registrierung — `src/Mys.Data/DependencyInjection.cs`**
`services.AddSingleton<LeihangebotRepository>();` bei den übrigen Repositories (Z. 20–28) ergänzen.
`BeitragVerlaufAblaeufe` bleibt Singleton; `src/Mys.Web/DependencyInjection.cs` bleibt unberührt.

**4. Oberfläche A3 — `beitrag.html` und `beitrag.js`**
- Block im Kopf (unter dem Terminblock, Muster Z. 90–102), `x-show="beitrag && beitrag.leihangebot"`:
  Abzeichen „Fähigkeit" bzw. „Leihe", der Gegenstand als kräftiger Text, darunter klein
  „angeboten <Zeit>" über die vorhandene Zeitfunktion aus `app.js` (`window.Mys`), keine Zahl,
  keine Verfügbarkeit, kein „verliehen".
- Nur beim eigenen Beitrag (`eigenerBeitrag()`) ein Knopf **„Leihangebot zurückziehen"**
  mit `@click="leihangebotZurueckziehen()"`. Neue Methode in `beitrag.js` neben den übrigen
  Aktionen: `DELETE /api/mys/v1/leihangebote/<leihangebot_id>` mit `credentials: 'same-origin'`;
  bei `204` den Verlauf neu laden (wie `erneutVersuchen()`, Z. 231); bei `401` still bleiben;
  bei Fehler den `detail`-Text aus der Antwort mit Code klein darunter zeigen, **kein** zweiter
  Versuch und **kein** `ausfall`-Zustand.
- Kein Kontaktweg, kein neuer Knopf für Fremde: Kontakt bleibt M23 (Hauptaktion).

**5. Ablage und Doku**
- `src/Mys.Web/wwwroot/sw.js` Z. 9: `FASSUNG = 'v26'`.
- `uistructure.md`: § 5.4 (A3, Tabelle) neue Zeile **12** „Leihangebot zurückziehen" mit Wirkung
  (`DELETE /api/mys/v1/leihangebote/{leihangebot_id}`, `204` lädt den Beitrag neu, nur eigener
  Aushang), § 5.5 (Datenbindungen) ein neuer Aufzählungspunkt **„Leihangebot"** (Feld
  `leihangebot` am Einzelbeitrag, Inhalt, nur für angemeldete Konten, sonst `null`; Muster wie
  „Termin"), Z. 1023 (A12) um „Teil 3 mit `MYS-12-33` (Anzeige am Beitrag)" ergänzen,
  Prüfsummen in UI-02 für `beitrag.html`, `beitrag.js`, `sw.js` neu bilden.
- `README.md` § 1.8 Z. 237: nach `**12-32** …` den Eintrag
  `**12-33** eine Fähigkeit oder ein Leihangebot ist am Beitrag zu sehen (gebaut)` anhängen.
- `docs/01-mys-schnittstelle.md`: in der Zeile des Einzelbeitrags (und in der Antwortbeschreibung)
  das Feld `leihangebot` nennen: `{ leihangebot_id, art, gegenstand, angeboten_am }` oder `null`;
  nur für angemeldete Konten; keine Konto-Kennung.
- `docs/entscheidungen.md` **nicht** ändern.

### Prüfungen (im Bericht mit Methodennamen und Zeilen belegen)
- `tests/Mys.Tests/LeihangebotEndpunktTests.cs`: vier Fälle — (a) Beitrag mit offenem Angebot,
  `GET /beitraege/{id}` mit Sitzung trägt `leihangebot` mit `gegenstand` und `art`; (b) Beitrag
  ohne Angebot trägt `leihangebot: null`; (c) nach `DELETE /leihangebote/{id}` ist es wieder `null`;
  (d) ohne Sitzung (Gast) ist es `null`.
- `tests/Mys.Tests/OberflaecheTests.cs`: Fassung `v26` an den vorhandenen Prüfstellen nachziehen
  (Z. 1225, 1574, 1606, 1626 sind die bisherigen) und eine Methode, die den neuen Block in
  `beitrag.html` und die Methode `leihangebotZurueckziehen` in `beitrag.js` prüft.
- Keine neue Tabelle: die `DROP … CASCADE`-Listen in `tests/Mys.Tests/*.cs` bleiben unverändert.
- Selbst fahren: `dotnet build -c Release Mys.slnx` (0 Warnungen, 0 Fehler) und
  `dotnet test --solution Mys.slnx -c Release` in einer **frischen** Prüfdatenbank
  (Port 5435, Passwort vorher per `ALTER USER` aus `~/.mys-db-pw`). Die Zahl nennen:
  bisher 546, dazu die neuen Fälle.

### Abnahmepunkte
- Doku geändert und widerspruchsfrei? Ein `leihangebot` erscheint **nirgends** mit Konto-Kennung.
- Kein Ranking, kein Zähler, keine Verfügbarkeit, keine Anschrift (M40).
- Der Gast sieht den Block nicht und die API liefert ihm `null` — beide Wege gleich.
- Gilt eine Anzeige auch nach dem Zurückziehen nicht mehr (404/`null`), nicht nur „ausgeblendet".
