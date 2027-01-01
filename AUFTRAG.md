# Auftrag an Zoo Code

Kennung: MYS-13-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-02 · Daten und Dienst: Treffpunktart, Hashtags, Lesungen — Grundgerüst Teil 1

Rolle: **Code (Schema und Dienst).** Keine Oberfläche: `src/Mys.Web/wwwroot/**` bleibt unberührt (kein
`sw.js`, keine HTML-/JS-Datei), keine neue Seite, keine Migration im RWI. Keine Rückfrage an den Betreiber;
wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht als `[ENT]` mit Begründung nennen.
Grundlage: `datastructure.md` § 59 (Vertrag, dort noch `[VOR]`), E-MYS-178 … 185 in `docs/entscheidungen.md`,
Plan `http://100.123.74.18:8080/mys-treffpunkte-plan.html`.

Der RWI steht auf Vertrag 2.5 (129 Prüfungen grün, `meta.schema` 2.5, 23 Bezugsarten, `verbindungen` im
Knotenabruf). **Dieses Paket schreibt noch keine RWI-Verhältnisse** — `verfasser`, `standort_von` und `thema`
folgen als **MYS-13-02A** (eigener Lauf, eigene Prüfungen, eigene Doku). Wer hier RWI-Aufrufe einbaut, hat den
Umfang überschritten.

### 1. Schema (`db/mys-schema.sql`, dazu `datastructure.md` § 59)

- `beitrag.treffpunktart text NOT NULL DEFAULT 'persoenlich_und_ort' CHECK (treffpunktart IN
  ('persoenlich_und_ort','nur_ort'))` — `nur_ort` ist die Verlautbarung (E-MYS-183); die Wirkung auf die
  Listen kommt erst mit `MYS-13-04`/`13-05`. Bestehende Zeilen fallen auf den Standard.
- `hashtag(hashtag_id uuid PRIMARY KEY DEFAULT uuidv7(), tag text NOT NULL UNIQUE, angelegt_am timestamptz NOT NULL)`
  — `tag` normiert (Abschnitt 2), ohne `#`.
- `beitrag_hashtag(beitrag_id uuid NOT NULL REFERENCES beitrag (beitrag_id) ON DELETE CASCADE,
  hashtag_id uuid NOT NULL REFERENCES hashtag (hashtag_id), quelle text NOT NULL CHECK (quelle IN ('user','ki')),
  PRIMARY KEY (beitrag_id, hashtag_id))` und Index `ix_beitrag_hashtag_hashtag` auf `(hashtag_id)`.
- `beitrag_lesung(beitrag_id uuid NOT NULL REFERENCES beitrag (beitrag_id) ON DELETE CASCADE,
  konto_id uuid NOT NULL REFERENCES konto (konto_id) ON DELETE CASCADE, gelesen_am timestamptz NOT NULL,
  PRIMARY KEY (beitrag_id, konto_id))` und Index `ix_beitrag_lesung_beitrag` auf `(beitrag_id)`.
- **Keine Zählspalte** (E-MYS-180): der Zähler ist `COUNT(*)`.
- `beitrag.ueberschrift` wird **nicht** in diesem Paket angelegt — sie gehört zur Anzeige (`MYS-13-04`), `[ENT]`.
- Die drei neuen Tabellen in **jeden** Aufräum-Block der Prüfungen eintragen. Vorher zählen:
  `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` (Stand 01.01.2027: **57**);
  nachher muss dieselbe Zahl mit je drei Zeilen mehr belegt werden. Reihenfolge der `DROP`-Zeilen so, dass
  Fremdschlüssel aufgehen (`beitrag_hashtag`, `beitrag_lesung` **vor** `hashtag` und `beitrag`).
- `db/mys-schema.sql` ist Startbestand **und** Nachziehstelle: neuer Abschnitt mit Kommentar „WP-13-02" und
  durchgehend `IF NOT EXISTS`, damit ein erneutes Einspielen eine bestehende `mys_demo` nachzieht (die
  Spalte per `ALTER TABLE … ADD COLUMN IF NOT EXISTS`, damit die Datei wiederholbar bleibt).

### 2. Hashtag-Regel (eine Stelle, reine Funktion mit Prüffällen)

- Beim Anlegen **und** Bearbeiten eines Beitrags `#wort` im Text suchen. Normierung: führendes `#` weg,
  `ToLowerInvariant`, nur Buchstaben und Ziffern behalten (`char.IsLetterOrDigit`), jedes andere Zeichen
  trennt das Wort; leerer Tag fällt weg; höchstens **fünf** Tags je Beitrag (E-MYS-184). Weitere Tags
  werden stillschweigend ignoriert (kein Fehler, keine Meldung).
- `quelle = 'user'` für alle aus dem Text gelesenen Tags; `quelle = 'ki'` sieht das Schema vor, wird hier
  **nie** gesetzt (KI ist Platzhalter, E-MYS-184).

### 3. Dienst

- `POST /api/mys/v1/beitraege` nimmt zusätzlich `treffpunktart` (optional, Standard `persoenlich_und_ort`),
  prüft den Wert (`400` bei Unfug) und gibt ihn in der Antwort zurück; die Hashtag-Zeilen werden in derselben
  Transaktion geschrieben.
- Bearbeiten (bestehender Weg) schreibt die Hashtag-Zeilen neu: alte Zeilen des Beitrags löschen, neue
  einfügen — idempotent, keine Dubletten, keine verwaisten `hashtag`-Zeilen (die bleiben stehen, sie sind
  der Katalog).
- **Lesung:** `POST /api/mys/v1/beitraege/{beitragId:guid}/lesung` → `204`. Angemeldete Sitzung Pflicht
  (Gast `401`); Beitrag muss `zustand = 'veroeffentlicht'` haben (sonst `404`); der **eigene** Beitrag zählt
  nicht (`204`, keine Zeile, E-MYS-180); Wiederholung `204` ohne zweite Zeile (`ON CONFLICT DO NOTHING`).
  Der Weg ist dem `POST /gespraeche/{id}/gelesen` (E-MYS-148) nachgebaut — kein Schreiben in einem `GET`.
- **Leseantworten:** `PinnwandZeile` (Liste **und** Suche) und `BeitragVerlaufKopf` bekommen
  `treffpunktart`, `hashtags` (Liste der normierten Tags, ohne `#`) und `lesungen` (Zahl). Die Zahl in der
  Abfrage mitzählen (Unterabfrage/`LEFT JOIN LATERAL`), **kein N+1** je Zeile.
- **Kein RWI-Aufruf** in diesem Paket. `VerhaeltnisKennung`, `IRwiVerhaeltnisse`, `rwi_nachhol`,
  `src/Mys.Web/Rwi/**` bleiben unverändert.

### 4. Prüfungen (`tests/Mys.Tests`, neue Datei `TreffpunkteDatenTests.cs`)

Mindestens diese Fälle, je mit Sitzung wie in `KontoEndpunkteTests.cs` (`RegistriereUeberEndpunktAsync`,
`MeldeAnAsync(geraet:)`, `MitCookie`):
1. `treffpunktart`: Standard `persoenlich_und_ort`, `nur_ort` gespeichert und in der Antwort, ungültiger Wert `400`.
2. Hashtag-Normierung: `#Hilfe` = `#hilfe`; `#Hilfe!` = `#hilfe`; zweimal derselbe Tag im Text = eine Zeile;
   sechs Tags = fünf Zeilen; Umlaute bleiben Buchstaben (`#grün` = `grün`).
3. `POST …/lesung`: Gast `401`; fremder Beitrag `204` und genau eine Zeile; Wiederholung weiterhin eine Zeile;
   eigener Beitrag `204` und **keine** Zeile; nicht veröffentlichter Beitrag `404`.
4. `lesungen` in `PinnwandZeile` (Liste und Suche) und im Verlaufskopf stimmt mit den Zeilen überein.
5. Schema: Spalte und drei Tabellen vorhanden; `db/mys-schema.sql` zweimal einspielbar (Wiederholbarkeit).

### 5. Doku

- `datastructure.md` § 59: 59.1 (ohne `ueberschrift`), 59.2, 59.3 auf „gebaut mit `MYS-13-02`" ziehen,
  Fassungszeile erhöhen; 59.4/59.5 bleiben `[VOR]`.
- `docs/01-mys-schnittstelle.md`: neuer Vorgang `POST /beitraege/{id}/lesung` (204/401/404), neue
  Antwortfelder `treffpunktart`, `hashtags`, `lesungen`, Fassungszeile.
- `README.md` § 1.8: Paketliste `13-02` (gebaut), Fassungszeile.
- `uistructure.md` bleibt unberührt (keine Oberfläche).

### 6. Abnahme

`dotnet build Mys.slnx` **0 Warnungen, 0 Fehler**; voller Lauf gegen eine **frische eigene** Prüfdatenbank
(Port 5435, Passwort vorher per `ALTER USER` aus `~/.mys-db-pw`, je Lauf neue Datenbank, kein `DROP DATABASE`).
Der Bericht nennt: Aufräum-Blöcke vorher/nachher, Prüfungen gesamt/fehlgeschlagen/übersprungen, jede geänderte
Datei mit drei Sätzen, die Belegzeilen für Spalte, Tabellen, Endpunkt und Antwortfelder — und ausdrücklich,
dass `src/Mys.Web/wwwroot/**` und `src/Mys.Web/Rwi/**` unberührt sind.
