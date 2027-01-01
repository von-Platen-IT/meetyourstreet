# Auftrag an Zoo Code

Kennung: MYS-12-18
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-18 · Termin im Beitrag: Zeitraum sichtbar, Absage durch den Verfasser

Rolle: **keine Schemaänderung, ein Lese-Feld, eine Oberfläche, Prüffälle, Doku.**
Grundlage: `uistructure.md` A11 (§ 14, Z. 704 „Nur lesend") und A3; `datastructure.md` § 29;
`docs/01-mys-schnittstelle.md`; `docs/entscheidungen.md` **E-MYS-162** — `docs/entscheidungen.md`,
`AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (im Bericht mit Zeilen belegen)
1. `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js` kennen den Termin nicht
   (`grep -n "termin" src/Mys.Web/wwwroot/beitrag.js` → kein Treffer). Ein Termin aus dem Composer
   (`MYS-12-17`) führt über „Termin öffnen" (`termine.html` Z. 150–160) auf eine Beitragsseite ohne
   Beginn, Ende, „Ganztägig" und ohne Zustand — der Nutzer sieht die Zeit seines eigenen Termins nirgends.
2. `BeitragVerlaufKopf` (`src/Mys.Data/BeitragVerlaufAblaeufe.cs` Z. 10–28) trägt `eigener_beitrag`
   (Z. 20), aber kein Terminfeld; `GET /api/mys/v1/beitraege/{beitrag_id}` (`BeitragEndpunkte.cs`
   Z. 722) gibt genau diesen Kopf zurück.
3. Der Lese-Baustein ist vorhanden: `TerminRepository.LesenJeBeitragAsync(Guid beitragId)`
   (`src/Mys.Data/TerminRepository.cs` Z. 160).
4. Absagen ist dienstseitig fertig: `POST /api/mys/v1/termine/{termin_id}/absagen`
   (`TerminEndpunkte.cs` Z. 91; „Nur der Verfasser darf den Termin absagen." Z. 333), Antwort ist
   `TerminAntwort` mit `zustand`, `abgesagt_am`, `absage_grund`.
5. Die Oberfläche kann es nicht: A11 ist „Nur lesend: kein Anlegen, Bearbeiten oder Absagen von
   Terminen." (`uistructure.md` Z. 704); es gibt keinen Knopf und außer dem Abzeichen in der Liste
   (`termine.html` Z. 154 `istAbgesagt(t)`) keine Anzeige des Zustands.

### Umsetzung
1. **Lese-Feld, kein neuer Endpunkt, keine Schemaänderung:** `BeitragVerlaufKopf` bekommt ein
   nullable Feld `termin` (JSON `termin`, `null` bei allen anderen Arten) mit `termin_id`,
   `beginn_am`, `ende_am`, `ganztaegig`, `zeitzone`, `zustand`, `abgesagt_am`, `absage_grund`.
   Gefüllt in `BeitragVerlaufAblaeufe.VerlaufLesenAsync` über `TerminRepository.LesenJeBeitragAsync`,
   nur wenn `art = 'Termin'`; `TerminRepository` dafür in den Ablauf geben (Verdrahtung in
   `src/Mys.Web/DependencyInjection.cs` prüfen). `Zeitpunkt.AlsUtcText` für die Zeitpunkte verwenden.
2. **Beitragsseite (`beitrag.html`, `beitrag.js`):** bei gesetztem `beitrag.termin` eine Zeile
   „Termin" mit (a) „Ganztägig" oder „<Beginn> bis <Ende>" in Ortszeit — Muster `zeitraumText(t)`
   aus `src/Mys.Web/wwwroot/termine.js` Z. 280–286 übernehmen, nicht neu erfinden —, (b) bei
   `zustand = 'abgesagt'` das Abzeichen „Abgesagt" und „Absagegrund: <grund>".
3. **Absage durch den Verfasser:** nur wenn `beitrag.eigener_beitrag === true` **und**
   `termin.zustand !== 'abgesagt'`, erscheint ein Knopf „Termin absagen"; er öffnet ein Feld
   „Grund (freiwillig)" und sendet `POST /api/mys/v1/termine/{termin_id}/absagen` mit
   `{ "absage_grund": <Text> }`. Erfolg (`200`) lädt den Beitrag neu (vorhandenes Laden
   wiederverwenden), die Zeile zeigt danach „Abgesagt" samt Grund. `400`/`403`/`404` zeigt den
   `detail`-Text mit Code klein darunter (Muster `bearbeitenFehlerText`, `beitrag.js` Z. 835).
   Gäste und fremde Verfasser sehen keinen Knopf.
4. **A11 (`uistructure.md` Z. 704) fortschreiben:** „Lesen; Anlegen im Composer, Absagen im eigenen
   Beitrag" — das Wort „Nur lesend" ohne Zusatz wäre danach falsch. In `termine.html` unter der
   Liste der Satz „Eigene Termine lassen sich im Beitrag absagen." — **kein** zweiter Absageweg,
   **keine** Bearbeitung in A11.
5. **`sw.js`:** `FASSUNG = 'v19'`; alle Fassungsprüfungen mitziehen, in denen `v18` steht
   (`tests/Mys.Tests/OberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs`,
   `VerlaufOberflaecheTests.cs`, `TerminGanztagsTests.cs`). Gegenprobe:
   `grep -rn "v18" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` muss leer sein.
6. **Doku:** `docs/01-mys-schnittstelle.md` (Antwortfelder von `GET /beitraege/{beitrag_id}`: `termin`;
   Absage im Beitrag), `datastructure.md` § 29 (der Verlaufskopf trägt den Termin, keine neue Spalte),
   `uistructure.md` A11/A3 + UI-02 (Prüfsummen der geänderten Oberflächendateien selbst rechnen),
   `README.md` § 1.8 (Satz zu `MYS-12-17` ergänzen: im Beitrag sichtbar, Absage durch den Verfasser —
   gebaut mit `MYS-12-18`; Paketliste um 12-18). Fassungen fortschreiben.

### Prüffälle (neue Datei `tests/Mys.Tests/TerminAbsageTests.cs`, Muster `TerminGanztagsTests.cs`)
(a) `GET /beitraege/{id}` eines Termins trägt `termin` mit `beginn_am`, `ende_am`, `ganztaegig`,
    `zustand = 'geplant'`; bei einem Beitrag anderer Art ist `termin` `null`.
(b) `eigener_beitrag` ist für den Verfasser `true`, für ein zweites Konto `false`, für den Gast `false`.
(c) Fremdes Konto ruft `POST …/absagen` → `403`; Gast → `401`.
(d) Verfasser sagt ab → `200`, `zustand = 'abgesagt'`, `absage_grund` gesetzt; erneutes
    `GET /beitraege/{id}` zeigt `abgesagt` und den Grund.
(e) Zweite Absage → `200` idempotent, Zustand bleibt `abgesagt`, kein `500`.
(f) Ganztägiger Termin: Verlaufskopf trägt `ganztaegig = true` und denselben `ende_am` wie
    `GET /termine` (Ortszeit unverändert).
Die neue Prüfdatei benutzt dasselbe Aufräum-Muster (`SchemaAnwendenAsync`, `DROP … CASCADE`) wie
`TerminGanztagsTests.cs`; eine neue Tabelle entsteht nicht, die vorhandenen Aufräum-Blöcke bleiben
unverändert.

### Abnahme
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank: **477 gesamt, 0 fehlgeschlagen** (471 + 6 neue).
- Belege im Bericht mit Zeilennummern: `termin` in `BeitragVerlaufAblaeufe.cs`, Feld in
  `beitrag.html`, `POST …/absagen` in `beitrag.js`, `FASSUNG = 'v19'`, Gegenprobe auf `v18`.
- Kein neuer Endpunkt, keine Tabelle, keine Spalte, keine Änderung unter `src/Mys.Core/Rwi/`,
  kein RWI-Aufruf, kein `scripts/`-Eingriff.

### Grenzen
- Bearbeiten eines Termins (`PATCH /termine/{id}`) bleibt außen vor — eigener Lauf.
- Keine Erinnerung, kein Push, kein RWI-Verhältnis für Termine (E-MYS-151/153: der öffentliche
  Knoten ist der Beitrag, `beitrag_id` ist UNIQUE).
