# Auftrag an Zoo Code

Kennung: MYS-12-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-02 · Konto-Voreinstellungen (Datenstruktur zuerst) — mit Doku-Nachbesserung aus MYS-12-01

Rolle: **Datenhaltung, Schnittstelle, Oberfläche, Code.** Grundlage: Betreiberentscheidung
**E-MYS-144** (drei Grundsätze der Stufe 2), **E-MYS-146** (Paketnummerierung und Bündelung der
Nachbesserung), **E-MYS-141** (RWI führt Beziehungen, keine Inhalte), **E-MYS-139** (Art weich,
Standard `nicht_bestimmt`), **E-MYS-30** (E30: keine personenbezogene Kennung im RWI).
Keine Rückfrage an den Betreiber; fachliche Zweifel selbst entscheiden und im Bericht mit `[ENT]`
begründen. **Reihenfolge einhalten:** erst Abschnitt 0, dann Daten, dann SQL, dann Schnittstelle,
dann Code, dann Tests.

### 0. Doku-Nachbesserung aus `MYS-12-01` (klein, zuerst)

Nach der Prüfung von `MYS-12-01` sind vier Stellen offen geblieben. Jede Änderung mit Abschnitt und
Zeile im Bericht nennen.

1. **`README.md` § 1.8, Ende des Abschnitts (Z. 219–221).** Dort steht „Die Stufe-2-Pakete sind
   **12-01 … 12-05** (Konto-Voreinstellungen, …)" — `12-01` war aber das Dokumentenpaket selbst.
   Ersetzen durch die verbindliche Nummerierung (E-MYS-146): **12-01** Leitbild-Dokument (erledigt),
   **12-02** Konto-Voreinstellungen, **12-03** Eingabe wie Chat-Client, **12-04** Start „Für dich"
   mit Benachrichtigungs-Reihenfolge, **12-05** RWI-Anbindung Stufe 2.
2. **`uistructure.md` § 7.9 (Z. 432 und Z. 439)** nennt zweimal „Paket 12-01" für die
   Voreinstellungen → **12-02**. **§ 19 (Z. 977, Z. 983, Z. 1007)** nennt dreimal „Paket 12-02" für
   A12 „Für dich" → **12-04**. § 12.9 (Z. 583, „MYS-12-03") bleibt unverändert richtig.
3. **`README.md` § 1.7, Tabelle „Was in mys bleibt und was der RWI führt", Zeile
   „Gruppe/Teilnehmer, Nachricht | (private Verhältnisse werden **nicht** exportiert)".** Das
   widerspricht dem neuen § 7.5 und E-MYS-141. Fortschreiben: „**Inhalte** (Texte) bleiben in mys;
   die **Beziehungen** geschlossener Unterhaltungen (Teilnehmer, Bezug, Verlauf) führt der RWI als
   anwendungsinterne Knoten (`quelle=mys`, geschlossene Welt) — E-MYS-141, keine personenbezogene
   Kennung (E30)." `[ENT]`
4. **`README.md` § 5.3, Zeile „private Nachricht | — | **kein RWI-Objekt** (P1)".** Fortschreiben:
   „kein RWI-Knoten mit **Inhalt**; die Beziehungen der Unterhaltung führt der RWI als
   anwendungsinterne Knoten in der geschlossenen Welt (E-MYS-141); kein Text, keine personenbezogene
   Kennung (P1, E30)." `[ENT]`
5. **Fassungen erhöhen** (Stand jeweils `31.12.2026`): `README.md` 0.8 → **0.9**, `uistructure.md`
   0.25 → **0.26**, `docs/01-mys-schnittstelle.md` 0.20 → **0.21**, `datastructure.md` 0.8 → **0.9**.

### 1. `datastructure.md` — neue Tabelle `konto_voreinstellung`

Neuer Abschnitt **`## 53. Tabelle `konto_voreinstellung` (Stufe 2, E-MYS-144/146)`** am Ende der
Datei (nach § 52), Nummern davor nicht verschieben; **§ 2 Tabellenübersicht** um eine Zeile
ergänzen. Aufbau wie bei § 14/§ 26 (Zweck, Primärschlüssel, Spaltentabelle, Schlüssel, Löschfolge),
je Spalte eine Zeile mit fachlichem Typ, Schlüssel/Null und Regel:

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel |
|---|---|---|---|---|
| `konto_id` | UUIDv7 | Primärschlüssel, nicht leer | Konto der Voreinstellungen | Fremdverweis auf `konto`; **eine Zeile je Konto** |
| `art` | Text | nicht leer, Standard `nicht_bestimmt` | Vorauswahl der Art neuer Beiträge | weiche Liste wie `beitrag.art` (E11, E-MYS-139); der Dienst prüft keine feste Liste |
| `ort_id` | UUIDv7 | leer erlaubt | Vorauswahl des Ortes | Fremdverweis auf `ort`; leer = Heimatort des Kontos (`konto.ort_id`) |
| `empfaengerkreis` | Text | nicht leer, Standard `nachbarschaft` | Sichtbarkeitskreis neuer Beiträge | nur `heimatort` (nur eigener Ort) oder `nachbarschaft` (Heimatort und Nachbarorte) |
| `zeit_von` | Tageszeit | leer erlaubt; nur zusammen mit `zeit_bis` | übliche Uhrzeit ab | **Vorschlag**, nie Pflicht; leer = keine Vorbelegung |
| `zeit_bis` | Tageszeit | leer erlaubt; nur zusammen mit `zeit_von` | übliche Uhrzeit bis | `zeit_bis` ≥ `zeit_von`; über Mitternacht laufende Fenster sind **nicht** zulässig (dann leer lassen) |
| `erstellt_am` | Zeitpunkt | nicht leer | Anlage | UTC |
| `zuletzt_geaendert_am` | Zeitpunkt | nicht leer | letzte Änderung | UTC; für Abgleich |

**Schlüssel und Eindeutigkeit:** `konto_id` ist Primärschlüssel; mehr als eine Zeile je Konto ist
ausgeschlossen. **Rechte:** nur das eigene Konto liest und ändert; es gibt **keinen** Kontoparameter
im Pfad. **Löschfolge:** Bei Kontolöschung wird die Zeile mit dem Konto gelöscht (keine Reste, keine
personenbezogenen Angaben in anderen Tabellen). **Abgrenzung:** private Empfängerkreise und
Gespräche gehören zu A8/`gespraech`, nicht hierher; die Zeit eines Beitrags bleibt
`beitrag.zeitpunkt_am`. Zusätzlich **`## 54. Abnahme und Gegenprobe (Stufe 2)`**: drei Sätze, welche
Gegenproben gelten (Vorgaben ohne Zeile, Änderung wirkt nur auf neue Beiträge, Kontolöschung räumt
ab).

### 2. `db/mys-schema.sql`

`CREATE TABLE konto_voreinstellung` passend zu § 53: `konto_id uuid PRIMARY KEY REFERENCES konto
(konto_id) ON DELETE CASCADE`, `art text NOT NULL DEFAULT 'nicht_bestimmt'`,
`ort_id uuid REFERENCES ort (ort_id)`, `empfaengerkreis text NOT NULL DEFAULT 'nachbarschaft'`
mit `CHECK (empfaengerkreis IN ('heimatort','nachbarschaft'))`, `zeit_von time`, `zeit_bis time`,
`CHECK ((zeit_von IS NULL) = (zeit_bis IS NULL))`, `CHECK (zeit_bis IS NULL OR zeit_bis >=
zeit_von)`, `erstellt_am timestamptz NOT NULL`, `zuletzt_geaendert_am timestamptz NOT NULL`.
Keine Spalte erfinden, die in § 53 fehlt; keine weglassen.

### 3. `docs/01-mys-schnittstelle.md` — Vorgang und Endpunkte

Neuer Abschnitt **`## 11. Konto-Voreinstellungen`** (nach § 10) und eine Zeile im Vorgangsverzeichnis
§ 2. Zwei Endpunkte, beide nur mit gültiger Sitzung (`mys_sitzung`), ohne Kontoparameter:

- **`GET /api/mys/v1/konto/voreinstellungen`** → `200` mit `art`, `ortId`, `ortName`,
  `empfaengerkreis`, `zeitVon`, `zeitBis`, `zuletztGeaendertAm`. Ohne gespeicherte Zeile liefert der
  Dienst die **Vorgaben** (`art: "nicht_bestimmt"`, `ortId` = Heimatort, `empfaengerkreis:
  "nachbarschaft"`, Zeiten `null`) — kein `404`.
- **`PATCH /api/mys/v1/konto/voreinstellungen`** → teilweise Änderung, `200` mit demselben Körper wie
  `GET`, idempotent. `400` bei unbekanntem Feld, bei `empfaengerkreis` außerhalb der zwei Werte, bei
  nur einer der beiden Zeiten und bei `zeitBis < zeitVon`. `401` ohne Sitzung.

Antwortfeldnamen genau so (camelCase wie die übrigen Konto-Endpunkte). Keine erfundene Versionierung,
kein neuer Präfix.

### 4. `uistructure.md` § 7.9 — Bindung nachziehen

Den Satz „Die Bindung an einen Konto-Endpunkt entsteht mit Paket 12-02; bis dahin bleibt der
Abschnitt `[VOR]`" ersetzen durch: Bindung an `GET/PATCH /api/mys/v1/konto/voreinstellungen`
(docs/01 § 11); die **Ansicht** folgt mit Paket 12-03, der Abschnitt bleibt bis dahin `[VOR]`.
Die Felder in § 7.9 auf § 53 angleichen: Zeit als „übliche Uhrzeit, freiwillig, nie Pflicht",
Empfängerkreis `heimatort`/`nachbarschaft`.

### 5. Code

- **`src/Mys.Data/VoreinstellungRepository.cs`** (neu): Laden und Speichern je `konto_id` per
  `UPSERT` (`INSERT … ON CONFLICT (konto_id) DO UPDATE`), Dapper wie in den Nachbardateien; Vorgaben
  aus `konto` (Heimatort) mitlesen, damit `GET` ohne Zeile vollständig antwortet.
- **`src/Mys.Web/VoreinstellungEndpunkte.cs`** (neu): die zwei Endpunkte, Sitzungsprüfung mit dem
  vorhandenen Helfer aus `src/Mys.Web/Sitzung.cs`, Fehler über `ProblemHelfer.cs`. Registrierung mit
  **einer** Zeile in `src/Mys.Web/Einbau.cs` neben den übrigen `Map…Endpunkte`-Aufrufen. Keine
  Änderung an `KontoEndpunkte.cs` nötig.
- **`tests/Mys.Tests/VoreinstellungEndpunkteTests.cs`** (neu), Muster aus
  `tests/Mys.Tests/KontoEndpunkteTests.cs` (`RegistriereUeberEndpunktAsync`, `MitCookie`). Fälle:
  (1) `GET` ohne Zeile liefert Vorgaben und `200`; (2) `PATCH` `art` + `empfaengerkreis`, danach
  `GET` zeigt beides, zweiter gleicher `PATCH` bleibt `200` (idempotent); (3) unbekanntes Feld `400`;
  (4) `empfaengerkreis: "quatsch"` `400`; (5) nur `zeitVon` ohne `zeitBis` `400`; (6) ohne Sitzung
  `401`; (7) Kontolöschung entfernt die Zeile (Abfrage im Prüffall).
- **Neue Tabelle in jedem Aufräum-Block:** `DROP TABLE IF EXISTS konto_voreinstellung CASCADE` in
  **allen** `tests/Mys.Tests/*.cs`, die Aufräum-Blöcke enthalten (Stand: 53 Dateien). Die Listen sind
  dupliziert; fehlt ein Eintrag, scheitert der nächste Lauf am doppelten `CREATE TABLE`. Beleg:
  `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` muss gleich
  `grep -l "DROP[[:space:]]*TABLE IF EXISTS.*konto_voreinstellung" tests/Mys.Tests/*.cs | wc -l` sein.
- **Keine Änderung an `src/Mys.Web/wwwroot/`** — also **keine** Erhöhung von `FASSUNG` in `sw.js`
  nötig. Wird doch eine Oberflächendatei angefasst, `FASSUNG` erhöhen und im Bericht nennen.

### 6. Prüfung/Nachweise im Bericht

`git diff --stat` (je Datei Abschnitt + Zeile); `dotnet build Mys.slnx`; Tests mit eigener
Prüfdatenbank `mys_test` (Container `mys-mys-db-1`, Port 5435, Passwort vorher selbst per
`ALTER USER mys PASSWORD …` setzen) — `dotnet test --solution Mys.slnx`; bei „Handshake failures /
gesamt: 0" die Einheit direkt fahren. `grep`-Belege für die vier Doku-Korrekturen, für
`konto_voreinstellung` in `datastructure.md`, `db/mys-schema.sql` und den Aufräum-Blöcken; Beleg,
dass `wwwroot/` unberührt ist. Alles Neue ist `[ENT]`/`[VOR]` gekennzeichnet. Status `FERTIG` oder
`BLOCKIERT`, höchstens acht Zeilen.
