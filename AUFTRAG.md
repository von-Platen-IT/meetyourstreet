# Auftrag an Zoo Code

Kennung: MYS-12-27
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-27 · Reichweite nachträglich ändern — der Kreis im Bearbeiten-Formular

Rolle: **ein optionales Feld im vorhandenen PATCH, zwei Knöpfe im vorhandenen Formular, Prüffälle, Doku.** Keine neue Spalte, keine Tabelle, keine Migration, kein RWI-Aufruf, kein `scripts/`-Eingriff.
Grundlage: `src/Mys.Web/BeitragEndpunkte.cs` Z. 42–46 (`BeitragBearbeitenAnfrage` trägt nur `text`, `art`, `ort`, `zeitpunktAm`), `BearbeitenAsync` Z. 325–500 (Muster E-MYS-139: `JsonElement`, Feld fehlt = unverändert), `src/Mys.Data/BeitragRepository.cs` Z. 815–850 (`UPDATE beitrag SET text, art, ort_nennung, geo_lat, geo_lon, zeitpunkt_am, bearbeitet_am`), `db/mys-schema.sql` Z. 262 (`beitrag.kreis text NOT NULL DEFAULT 'nachbarschaft' CHECK (kreis IN ('heimatort','nachbarschaft'))`), `src/Mys.Web/wwwroot/beitrag.html` Z. 314 ff. (Formular „Beitrag bearbeiten“), Z. 165 (Reichweite-Text), `beitrag.js` Z. 257 (`kreisText()`), Z. 1010–1035 (PATCH-Aufruf), `schreiben.html` Z. 139 (ehrliche Zeile), `docs/entscheidungen.md` **E-MYS-171**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. Der Kreis ist beim Anlegen schon echt: `BeitragRepository.HerkunftKreisAsync` (Z. 165–180) liest `konto_voreinstellung.empfaengerkreis`, `AnlegenAsync` (Z. 148) schreibt `kreis`, die Lesewege filtern (`BeitragRepository` Z. 498/544/622, `TerminRepository` Z. 206).
2. Das Bearbeiten-Formular ändert Text und Art (und optional Ort/Zeit), **nicht** den Kreis. Wer sich verklickt, muss löschen und neu schreiben — und verliert Antworten, Adresse und RWI-Verhältnis.
3. Muster für optionale Felder: `BearbeitenAsync` Z. 340–440 — `anfrage.Art.ValueKind != JsonValueKind.Undefined` = gesetzt; sonst unverändert.

### Umsetzung
1. **Anfrage:** `BeitragBearbeitenAnfrage` bekommt das Feld `[property: JsonPropertyName("kreis")] JsonElement Kreis` (als **letztes** Feld, Muster wie `Art`/`Ort`/`ZeitpunktAm`). Der JSON-Konstruktor der Tests, der die Anfrage direkt baut, ist mitzuziehen (falls vorhanden: `new BeitragBearbeitenAnfrage(...)` um `default` ergänzen).
2. **Endpunkt `BearbeitenAsync`:** nach dem Muster von `art` — `kreisGesetzt = anfrage is not null && anfrage.Kreis.ValueKind != JsonValueKind.Undefined`; ist es gesetzt, muss es ein Text mit genau `heimatort` oder `nachbarschaft` sein, **sonst** `400` `ProblemHelfer.Fehler(http, 400, "eingabe", "Ungueltige Eingabe", "kreis muss heimatort oder nachbarschaft sein.")` — auch `null` und `""` werden abgelehnt (der Kreis ist Pflichtfeld mit Vorgabe; `null` heißt **nicht** „unverändert“). Fehlt das Feld, wird `null` an den Ablauf gegeben (= unverändert).
3. **Ablauf und Ablage:** `BeitragAblaeufe.BearbeitenAsync` (Z. 469 ff.) bekommt den Parameter `string? kreis` und reicht ihn an `BeitragRepository.BearbeitenAsync` weiter; dort ebenfalls neuer Parameter `string? kreis` und im `UPDATE` die Zeile `kreis = COALESCE(@Kreis, kreis),` (Reihenfolge der übrigen Zuweisungen unverändert). `bearbeitet_am`/`zuletzt_geaendert_am`, die Prüfung `verfasser_konto_id` und der Ausschluss `widerrufen`/`geloescht` bleiben, wie sie sind. **Kein** RWI-Aufruf, kein Widerruf, `rwi_kennung` bleibt unverändert (der Beitrag bleibt öffentlich; der Kreis entscheidet nur, in welchen Feeds er erscheint).
4. **Oberfläche A3** (`beitrag.html`, Formular Z. 314 ff.): unter „Art“ ein Feld **„Reichweite“** mit zwei Auswahlknöpfen (Radioknöpfe oder Knopfgruppe, gleiche Bauart wie die Art-Auswahl daneben) „Mein Ort“ (`heimatort`) und „Nachbarschaft“ (`nachbarschaft`), `x-model="bearbeitenKreis"`; darunter die ehrliche Zeile aus `schreiben.html` Z. 139: „Öffentlich — mit der Adresse auch außerhalb lesbar.“ `beitrag.js`: Zustand `bearbeitenKreis: 'nachbarschaft'`, beim Öffnen aus `this.beitrag.kreis` vorbelegen (`bearbeitenOeffnen()`), im PATCH-Körper `kreis: this.bearbeitenKreis` mitsenden (Z. 1010–1025). Nach `200` lädt `verlaufLaden(true)` bereits neu — der Reichweite-Text (Z. 165, `kreisText()`) zeigt danach den neuen Wert; das ist im Bericht zu belegen.
5. **Service Worker:** `src/Mys.Web/wwwroot/sw.js` — `FASSUNG = 'v23'` (`beitrag.js` steht schon in der `POSITIVLISTE`, `beitrag.html` bleibt draußen, E-MYS-101/102).
6. **Prüffälle** (keine neue Tabelle, also kein neuer Aufräum-Block):
   - `tests/Mys.Tests/BeitragBearbeitenEndpunktTests.cs`: (a) Beitrag mit `kreis = nachbarschaft` anlegen, `PATCH {kreis:"heimatort"}` → `200`, danach `GET /beitraege/{id}` liefert `kreis = heimatort` und `bearbeitet_am` ist gesetzt; (b) `PATCH` **ohne** `kreis` (nur `text`) lässt `kreis` unverändert; (c) `PATCH {kreis:"heimatort-x"}` und `PATCH {kreis:null}` → je `400`, der gespeicherte Kreis bleibt; (d) fremder Verfasser → `403` (bestehendes Muster), der Kreis bleibt.
   - `tests/Mys.Tests/BeitragTests.cs` (Ablage/Ablauf): `BeitragRepository.BearbeitenAsync` mit `kreis = null` lässt die Spalte unverändert, mit `heimatort` setzt sie; `BeitragAblaeufe.BearbeitenAsync` reicht den Wert durch.
   - `tests/Mys.Tests/OberflaecheTests.cs`: `sw.js` trägt `v23` (die bestehenden `v22`-Erwartungen mit anpassen), `beitrag.html` enthält `bearbeitenKreis` und den Satz „Öffentlich — mit der Adresse auch außerhalb lesbar.“, `beitrag.js` sendet `kreis`.
7. **Doku:** `docs/01-mys-schnittstelle.md` Z. 29 (Zeile **Bearbeiten**) — Feldliste um „optional `kreis` (`heimatort`|`nachbarschaft`; Feld fehlt = unverändert, `null`/ungültig → `400`)“ ergänzen. `uistructure.md` — A3-Zeile/Bearbeiten-Abschnitt (§ 12 bzw. die Stelle mit „Nur der Verfasser darf seinen Beitrag bearbeiten.“, Z. 267) um das Feld „Reichweite“ und die ehrliche Zeile ergänzen; UI-02 um `beitrag.html`/`beitrag.js`-Prüfsummen und `sw.js` Fassung `v23` hochziehen. `datastructure.md` § 26 (`beitrag`) — beim Bearbeiten-Schreibweg `kreis` nennen (**keine** Schemaänderung; die Spalte steht schon). `README.md` § 1.8 — Paket **12-27** als gebaut eintragen.

### Abnahme
- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in einer eigenen, frischen Prüfdatenbank; die Zusammenfassung („gesamt / fehlgeschlagen“) in den Bericht.
- Im Bericht: Zeilenangaben für Anfragefeld, Endpunktprüfung, Ablauf, `UPDATE`, Formularfeld, PATCH-Körper, `sw.js`-Fassung; `sha256sum` der geänderten Oberflächendateien; die Zahl der neuen Prüffälle und die Rechnung von der alten auf die neue Gesamtzahl.
- Nicht im Paket: Änderungen unter `src/Mys.Core/Rwi/`, an `db/mys-schema.sql`, an `scripts/`, an `docs/entscheidungen.md`, an `AUFTRAG.md`/`BERICHT.md`.
