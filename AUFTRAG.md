# Auftrag an Zoo Code

Kennung: MYS-12-19
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-19 · Termin ändern im eigenen Beitrag: Zeitraum korrigieren, ohne zweiten Weg

Rolle: **kein neuer Endpunkt, kein Schema, ein Lese-Feld, eine Oberfläche, Prüffälle, Doku.**
Grundlage: `uistructure.md` A11 (§ 14, Z. 704) und A3 § 5.4/§ 5.5; `datastructure.md` § 29;
`docs/01-mys-schnittstelle.md`; `docs/entscheidungen.md` **E-MYS-163** — `docs/entscheidungen.md`,
`AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (im Bericht mit Zeilen belegen)
1. Der Schreibweg ist fertig: `gruppe.MapPatch("/termine/{terminId:guid}", BearbeitenAsync)`
   (`src/Mys.Web/TerminEndpunkte.cs` Z. 89), Rechteprüfung „nur der Verfasser"
   (`src/Mys.Data/TerminAblaeufe.cs` Z. 273–276 → `TerminAblaufFehler.Verboten`), Ganztags-Regel
   zweifach geprüft (`TerminAblaeufe.cs` Z. 255 und `TerminEndpunkte.cs` Z. 196), Antwort ist
   `TerminAntwort` (`TerminEndpunkte.cs` Z. 43–60).
2. Die Oberfläche nutzt ihn nirgends: `grep -rn "termine/" src/Mys.Web/wwwroot/*.js` findet nur
   `/absagen`; `grep -n "bearbeiten" src/Mys.Web/wwwroot/termine.js` → kein Treffer.
3. `TerminBearbeitenAnfrage` (`TerminEndpunkte.cs` Z. 25–34) verlangt `titel`, `beginn_am`,
   `ende_am`, `zeitzone`, `sichtbarkeit`; `BeitragTerminKopf` (`src/Mys.Data/BeitragVerlaufAblaeufe.cs`
   Z. 35–45) trägt davon nur die Zeitpunkte, `ganztaegig`, `zeitzone`, `zustand`, `abgesagt_am`,
   `absage_grund`. Ohne `titel` und `sichtbarkeit` müsste die Oberfläche raten.
4. A11 sagt weiter „Kein Bearbeiten in A11." (`uistructure.md` Z. 704).

### Umsetzung
1. **Lese-Feld erweitern (keine Spalte, kein Endpunkt):** `BeitragTerminKopf` bekommt zusätzlich
   `titel`, `beschreibung`, `sichtbarkeit`; gefüllt in `BeitragVerlaufAblaeufe.VerlaufLesenAsync`
   aus demselben `TerminEintrag` wie die übrigen Felder.
2. **Beitragsseite (`beitrag.html`, `beitrag.js`):** im Termin-Block erscheint bei
   `beitrag.eigener_beitrag === true` **und** `termin.zustand !== 'abgesagt'` der Knopf
   „Termin ändern"; er öffnet ein Feld „Titel" (vorbelegt mit `termin.titel`), „Beginn" und „Ende"
   als `datetime-local` (Ortszeit, Muster `Mys.isoZuLokal` aus `beitrag.js`) und den Schalter
   „Ganztägig". Beim Einschalten werden Beginn und Ende auf Mitternacht und Mitternacht des
   Folgetags in Ortszeit gesetzt — Muster `terminKoerperBauen`
   (`src/Mys.Web/wwwroot/schreiben.js` Z. 401–439) übernehmen, nicht neu erfinden.
3. **Senden:** `PATCH /api/mys/v1/termine/{termin_id}` mit `titel`, `beschreibung` (= `beitrag.text`),
   `beginn_am`, `ende_am`, `zeitzone` (**die im Termin gespeicherte `termin.zeitzone`, nicht die des
   Geräts**), `ganztaegig`, `sichtbarkeit` (= `termin.sichtbarkeit`). `200` lädt den Beitrag neu
   (vorhandenes Laden wiederverwenden), die Zeile zeigt den neuen Zeitraum; `400`/`403`/`404` zeigt
   den `detail`-Text mit Code klein darunter (Muster `bearbeitenFehlerText`/`bearbeitenFehlerCode`,
   `beitrag.js`). Gäste und fremde Verfasser sehen keinen Knopf.
4. **A11 (`uistructure.md` Z. 704) fortschreiben:** „Lesen; Anlegen im Composer, Ändern und Absagen
   im eigenen Beitrag." — **kein** zweiter Bearbeitungsweg in A11.
5. **`sw.js`:** `FASSUNG = 'v20'`; alle Fassungsprüfungen mitziehen
   (`tests/Mys.Tests/OberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs`,
   `VerlaufOberflaecheTests.cs`, `TerminGanztagsTests.cs`, `TerminAbsageTests.cs`). Gegenprobe:
   `grep -rn "v19" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` muss leer sein.
6. **Doku:** `docs/01-mys-schnittstelle.md` (Antwortfelder `termin` um `titel`, `beschreibung`,
   `sichtbarkeit`; `PATCH` benutzt vom Beitrag), `datastructure.md` § 29 (der Verlaufskopf trägt
   Titel, Beschreibung, Sichtbarkeit; keine neue Spalte), `uistructure.md` A11/A3 + UI-02
   (Prüfsummen der geänderten Oberflächendateien selbst rechnen), `README.md` § 1.8 (Satz zu
   `MYS-12-18` um „Ändern im eigenen Beitrag, gebaut mit `MYS-12-19`" ergänzen; Paketliste um
   12-19). Fassungen fortschreiben.

### Prüffälle (neue Datei `tests/Mys.Tests/TerminBearbeitenTests.cs`, Muster `TerminAbsageTests.cs`)
(a) Verfasser ändert Beginn und Ende eines nicht ganztägigen Termins → `200`; erneutes
    `GET /beitraege/{id}` zeigt den neuen Zeitraum, `ganztaegig = false`, `zustand = 'geplant'`.
(b) Fremdes Konto ruft `PATCH …/termine/{id}` → `403`; Gast → `401`; unbekannte `termin_id` → `404`.
(c) Verfasser macht den Termin ganztägig (Mitternacht bis Mitternacht Ortszeit) → `200`,
    `ganztaegig = true`, `ende_am` = Folgetag 00:00 Ortszeit.
(d) Verfasser sendet `ganztaegig = true` mit 10:00–12:00 → `400` (die Mitternachts-Regel greift).
(e) Nach einer Änderung sagt der Verfasser ab → `200`; `zustand = 'abgesagt'`, der geänderte
    Zeitraum bleibt erhalten (kein `500`, kein Rückfall auf die alten Zeiten).
**Nachtrag aus E-MYS-162 (im bestehenden Fall, keine neue Datei):** in
`tests/Mys.Tests/TerminGanztagsTests.cs` prüft der Herbstumstellungs-Fall (25 Stunden) zusätzlich
den gespeicherten `ende_am` (Folgetag 00:00 Ortszeit), so wie es der Frühjahrsfall schon tut.
Die neue Prüfdatei benutzt dasselbe Aufräum-Muster (`SchemaAnwendenAsync`, `DROP … CASCADE`) wie
`TerminAbsageTests.cs`; eine neue Tabelle entsteht nicht, die vorhandenen Aufräum-Blöcke bleiben
unverändert.

### Abnahme
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank: **482 gesamt, 0 fehlgeschlagen** (477 + 5 neue
  Fälle; der Nachtrag erweitert einen bestehenden Fall und zählt nicht mit).
- Belege im Bericht mit Zeilennummern: neue Felder in `BeitragTerminKopf`, Knopf in `beitrag.html`,
  `PATCH`-Aufruf in `beitrag.js`, `FASSUNG = 'v20'`, Gegenprobe auf `v19`.
- Kein neuer Endpunkt, keine Tabelle, keine Spalte, keine Änderung unter `src/Mys.Core/Rwi/`,
  kein RWI-Aufruf, kein `scripts/`-Eingriff.

### Grenzen
- Löschen eines Termins bleibt beim Löschen des Beitrags — kein eigener Löschweg.
- Kein Verschieben per Drag&Drop, keine Wiederholungstermine, keine Erinnerung, kein Push.
- Kein RWI-Verhältnis für Termine (E-MYS-151/153: der öffentliche Knoten ist der Beitrag,
  `beitrag_id` ist UNIQUE).
