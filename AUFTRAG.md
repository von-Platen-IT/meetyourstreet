# Auftrag an Zoo Code

Kennung: MYS-06-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 2: Pinnwand filtern nach Art und Zeitraum (M12, M13; A2)

Rolle: Daten + Web. Teil 1 (Pinnwand lesen, MYS-06-01) ist abgenommen. Jetzt kommen die beiden
Filter der Ansicht A2 dazu: **Art (Mehrfachauswahl, M13)** und **Zeitachse (M12)**. Beide Suchwege
sind im Datenmodell bereits vorgesehen und mit Indexen hinterlegt
(`beitrag(ort_id, veroeffentlicht_am, beitrag_id)` und `beitrag(ort_id, art, veroeffentlicht_am,
beitrag_id)`; `datastructure.md` § 31, `db/mys-schema.sql`) — es ist **keine** Schema- oder
Migrationsänderung und **keine** neue Tabelle nötig. Die Zeitachse „heute / letzte 7 Tage / freier
Zeitraum / älter“ bildet die Oberfläche auf einen Zeitraum ab; der Dienst wertet nur den übergebenen
Zeitraum (Entscheidung **E-MYS-52**, in `docs/entscheidungen.md` bereits protokolliert).

**Kein** SignalR, **keine** Oberfläche/Vorlage, **keine** neue Tabelle (daher **keine** Änderung an
`db/mys-schema.sql` und **keine** Änderung an den Aufräum-Blöcken der Tests), **keine** Migration beim
Start, **keine** Veröffentlichung im Netz, **keine** Änderung am RWI, **kein** RWI-Aufruf, **keine**
Änderung an `uistructure.md`, `README.md` oder `abbildung-rwi.md`.

**Vorab — genau lesen:**

- `src/Mys.Data/BeitragRepository.cs` — `PinnwandAsync(Guid ortId, DateTimeOffset?
  vorVeroeffentlichtAm, Guid? vorBeitragId, int limit, Guid? leserKontoId = null)`: veröffentlichte
  Beiträge des Ortes, `ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC`, Keyset-Grenze
  `(b.veroeffentlicht_am, b.beitrag_id) < (@VorAm, @VorId)`, moderative Ausblendung und — nur wenn
  `leserKontoId` gesetzt — Sperrfilter. **Diese eine Abfrage erweitern**, keine zweite Pinnwandabfrage
  schreiben.
- `src/Mys.Data/PinnwandAblaeufe.cs` — der Ablauf aus Teil 1 (`PinnwandLesenAsync`, Anzeigename über
  `KontoRepository.LadenAsync`, Keyset des letzten Eintrags).
- `src/Mys.Web/BeitragEndpunkte.cs` — der Handler `PinnwandAsync` und `OptionaleKontoIdAsync` aus
  Teil 1; nur diesen Handler ergänzen.
- `src/Mys.Core/BeitragRegeln.cs` — Zustandskonstanten (die Sichtbarkeitsregel steckt schon in der
  Abfrage).
- `datastructure.md` § 31 (Suchwege, Sortierung, Keyset) und § 26 (`art` ist freier Text; die genaue
  Artenliste ist offen, E11/BEITRAG-03).
- `tests/Mys.Tests/PinnwandEndpunktTests.cs` — das Prüfmuster aus Teil 1.
- `docs/entscheidungen.md` — **E-MYS-52** (nicht neu anlegen, nicht ändern).

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Data/BeitragRepository.cs` — `PinnwandAsync` **additiv** erweitern: drei optionale
   Parameter `IReadOnlyList<string>? arten = null`, `DateTimeOffset? von = null`,
   `DateTimeOffset? bis = null` (hinter `leserKontoId`, alle mit Vorgabewert, damit jeder vorhandene
   Aufruf unverändert übersetzt). Wirkung im SQL: `b.art = ANY(@Arten)`, wenn `arten` nicht leer ist;
   `b.veroeffentlicht_am >= @Von`, wenn `von` gesetzt ist; `b.veroeffentlicht_am < @Bis`, wenn `bis`
   gesetzt ist (halboffen). Die bestehenden Bedingungen (nur veröffentlicht, moderative Ausblendung,
   Sperrfilter) sowie Sortierung und Keyset-Grenze bleiben unverändert. Kein zweiter Pinnwandweg.
2. `src/Mys.Data/PinnwandAblaeufe.cs` — `PinnwandLesenAsync` um dieselben optionalen Parameter
   erweitern und unverändert an die Abfrage durchreichen; `ArgumentOutOfRangeException` weiterhin nur
   für `limit` (größer 0, höchstens 50). Der Anzeigename-Ablauf bleibt.
3. `src/Mys.Web/BeitragEndpunkte.cs` — der vorhandene Handler `PinnwandAsync` liest zusätzlich:
   - `art` aus **allen** Werten der Abfrage (`http.Request.Query["art"]`, Mehrfachauswahl). Ein leerer
     Wert, mehr als 20 Werte oder ein Wert länger als 64 Zeichen → `ProblemHelfer.Fehler(http, 400,
     "eingabe", …)`. **Keine** feste Artenliste erfinden (E11 offen).
   - `von` und `bis` je optional über `DateTimeOffset.TryParse(..., InvariantCulture,
     RoundtripKind)`; unparsebar → `400`; `bis <= von` → `400`. Beide sind **unabhängig** optional
     (nur `bis` deckt „älter“ ab, nur `von` „ab …“).
   - Die geprüften Werte an den Ablauf durchreichen. Antwortform `{beitraege, vor}` und die
     `200`-Antwort bleiben unverändert. Die vorhandenen Endpunkte, Handler und Hilfsmethoden bleiben
     unberührt.
4. `docs/01-mys-schnittstelle.md` — **nur** in der Zeile „Pinnwand lesen“ die Eingabe-Spalte ergänzen
   um `art` (mehrfach), `von` und `bis` (halboffen). Alle übrigen Zeilen unverändert.
5. `tests/Mys.Tests/PinnwandFilterEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
   `WebApplicationFactory<Program>` (Muster `PinnwandEndpunktTests.cs`): Schema-Anwendung, Ort/Konten/
   Beiträge über die vorhandenen Abläufe, RWI-Ersatz. Fälle:
   - **Art (M13):** mehrere Arten veröffentlicht; `art=<eine>` liefert nur diese, zwei `art`-Werte
     liefern beide; unbekannter Wert → `200` mit leerer Liste und `vor = null`.
   - **Zeitraum (M12):** `von`/`bis` halboffen — ein Beitrag genau auf `von` erscheint, einer genau auf
     `bis` nicht; nur `von` und nur `bis` sind gültig.
   - **Zusammen:** Art und Zeitraum wirken als UND.
   - **Ältere laden:** zweiter Aufruf mit dem gelieferten `vor` **und demselben Filter** → keine
     Doppeleinträge, keine Lücke; Summe über beide Seiten = gefilterte Gesamtzahl.
   - **Unverändert:** ohne Filter wie Teil 1 (neueste zuerst); unveröffentlichter/widerrufener Beitrag
     und ein per Moderationsentscheidung ausgeblendeter Beitrag fehlen auch mit Filter; die Sperre
     wirkt mit Sitzung, für den Gast nicht.
   - **Gegenbeispiele:** `art=` (leer) → `400`; `von=keine-zeit` → `400`; `bis` vor `von` → `400`;
     mehr als 20 `art`-Werte → `400`.
   - **Abgrenzung:** kein RWI-Aufruf (der RWI-Ersatz meldet keine Aufrufe) und kein SignalR (kein Typ
     der Web-Assembly mit Namensende `Hub`).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Art | eine Art filtert (M13) | unbekannte Art → `200`, leer, `vor = null` |
| Mehrfachauswahl | zwei Arten zusammen | leerer `art`-Wert → `400` |
| Zeitraum | `von`/`bis` halboffen (M12) | `von` unparsebar oder `bis <= von` → `400` |
| Zusammen | Art + Zeitraum als UND | — |
| Ältere laden | Keyset mit Filter ohne Dublette | Summe ≠ gefilterte Gesamtzahl |
| Unverändert | Teil-1-Verhalten ohne Filter | unveröffentlichter/ausgeblendeter Beitrag fehlt |
| Öffentlichkeit | Gast liest gefiltert | kein RWI-Aufruf, kein SignalR |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine neue Tabelle, keine Schema- oder
Migrationsänderung, kein `GET /api/mys/v1/meta`, keine Ortssuche/„Orte in der Nähe“, keine Änderung an
`uistructure.md`, `README.md` oder `abbildung-rwi.md`, keine Änderung an anderen Endpunktdateien als
`BeitragEndpunkte.cs`, kein zweiter Pinnwandweg, keine Änderung an `docs/entscheidungen.md`
(E-MYS-52 steht schon), keine Git-Befehle. Nur bei echt offener fachlicher Frage selbst entscheiden und
in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein
nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden
(`Host=127.0.0.1;Port=5435;Database=mys_test;Username=mys;Password=<wert>`). Scheitert das
Sammelkommando an der Handshake-Stufe, die Testassembly direkt ausführen
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll -noColor`) und beide Ausgaben melden.
Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-02**, danach Stopp.
