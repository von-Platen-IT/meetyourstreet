# Auftrag an Zoo Code

Kennung: MYS-12-23
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-23 · Eine Antwort auf deinen Beitrag — „Neue Antworten auf deine Beiträge“

Rolle: **eine Abfrage, ein Antwortfeld, eine Anzeige, Prüffälle, Doku.** Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration.
Grundlage: `db/mys-schema.sql` (`beitrag` Z. 257 ff., Felder `elternbeitrag_id`, `zustand`, `veroeffentlicht_am`); `datastructure.md` § 29/31; `uistructure.md` § 19.9; `docs/01-mys-schnittstelle.md` (`GET /benachrichtigungen`, Z. 46); `README.md` § 1.8; `docs/entscheidungen.md` **E-MYS-167**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `BenachrichtigungAblaeufe.BenachrichtigungenLesenAsync` (`src/Mys.Data/BenachrichtigungAblaeufe.cs`) berechnet nach `MYS-12-22` vier Gruppen in fester Reihenfolge: `nachrichten`, `erinnerungen`, `absagen`, `neuigkeiten`. Schwelle ist `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am`. Datensätze `BenachrichtigungZeile` (`art`, `anzahl`, `titel`, `zeit`) und `BenachrichtigungListe`.
2. Antworten auf einen Beitrag sind **keine eigene Tabelle**: sie stehen in `beitrag` mit `elternbeitrag_id` auf den Elternbeitrag (`db/mys-schema.sql` Z. 269; Index `ix_beitrag_antworten` Z. 308). `PinnwandAblaeufe` und `BeitragVerlaufAblaeufe` lesen sie bereits so.
3. Wer auf einen eigenen Beitrag antwortet, erfährt es heute **nicht** gezielt: die Antwort erscheint höchstens als eine von vielen unter „Neue Beiträge in deiner Nachbarschaft“. Wer nicht täglich die eigene Beitragsseite öffnet, verpasst die Antwort auf seine Frage.

### Umsetzung
1. **Abfrage (`src/Mys.Data/BenachrichtigungAblaeufe.cs`):** in `BenachrichtigungenLesenAsync` eine fünfte, **berechnete** Gruppe `antworten` ermitteln, **nach** `nachrichten` und **vor** `erinnerungen`:
   `SELECT a.beitrag_id, a.veroeffentlicht_am FROM beitrag a JOIN beitrag e ON e.beitrag_id = a.elternbeitrag_id WHERE e.verfasser_konto_id = @KontoId AND a.verfasser_konto_id IS NOT NULL AND a.verfasser_konto_id <> @KontoId AND a.zustand = 'veroeffentlicht' AND a.veroeffentlicht_am > @Schwelle AND e.zustand = 'veroeffentlicht' AND NOT EXISTS (…ausblenden wie in `PinnwandAsync`/`Absagen`, bezogen auf **a**.beitrag_id…) ORDER BY a.veroeffentlicht_am DESC`.
   `@Schwelle` = vorhandene Schwelle. Verdichtung zu **höchstens einer** Zeile: `art = "antwort"`, `titel = "Neue Antworten auf deine Beiträge"`, `anzahl` = Anzahl der Treffer, `zeit` = **jüngste** Antwort (`treffer[0].VeroeffentlichtAm`). Eigene kleine Hilfsklasse `AntwortTreffer` (`BeitragId`, `VeroeffentlichtAm`) neben `ErinnerungTreffer`. Eine eigene Abfrage, kein Umbau der vier vorhandenen Gruppen. **Kein** Filter auf `sperre`, Reichweite oder `kreis`: die Antwort steht unter dem eigenen Beitrag (gleiche Begründung wie E-MYS-165/166); Lesbarkeit (`veroeffentlicht`, nicht ausgeblendet) bleibt Bedingung. Antworten auf Antworten (tiefere Ebenen) zählen **nicht** — nur die direkte Antwort auf den eigenen Beitrag.
2. **Antwortform:** `BenachrichtigungListe` bekommt das Feld `antworten` (JsonPropertyName `"antworten"`) **zwischen** `nachrichten` und `erinnerungen`; `gesamt` = Summe der `anzahl` aller fünf Listen; der leere Rückweg (Konto unbekannt) bleibt fünf Listen. `gesehen_am`, `nachrichten`, `erinnerungen`, `absagen`, `neuigkeiten` unverändert.
3. **Anzeige (`src/Mys.Web/wwwroot/index.html`, Hinweisbalken):** ein weiteres `<template x-if="hinweise.antworten.length > 0">` **zwischen** dem Nachrichten- und dem Erinnerungen-Template, Text nach dem vorhandenen Muster (`titel + ' (' + anzahl + ')'`). Nur `index.html`; `app.js` bleibt unberührt. `index.html` steht **nicht** in der Positivliste `sw.js` — bleibt `FASSUNG = 'v20'`. Wird doch eine gelistete Datei geändert, `FASSUNG` erhöhen (E-MYS-127).
4. **Doku:** `uistructure.md` § 19.9 (feste Reihenfolge: Nachrichten, **Antworten**, Erinnerungen, Absagen, Neuigkeiten; Antworten sieht nur, wessen eigener Beitrag beantwortet wurde, seit dem Lesestand), `docs/01-mys-schnittstelle.md` Z. 46 (Feld `antworten`, `art = "antwort"`, `gesamt` über fünf Listen), `datastructure.md` § 29 (ein Satz: die Antwortgruppe ist berechnet, kein Schreibweg; Grundlage `beitrag.elternbeitrag_id`, Lesestand als Schwelle), `README.md` § 1.8 (Paketliste `12-23`, Satz „eine Antwort auf den eigenen Beitrag wird gemeldet“).
5. **Doku-Häppchen (im selben Paket):** in `uistructure.md` UI-02 einen Eintrag „eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-23)“ mit `sha256sum` von `index.html` **nach** dieser Änderung und dem Stand `sw.js` Fassung `v20` samt Prüfsumme. Fassungen der vier Dokumente fortschreiben.

### Prüffälle (in `tests/Mys.Tests/BenachrichtigungTests.cs` ergänzen, Muster dort; keine neue Tabelle, die Aufräum-Blöcke bleiben unverändert)
(a) Antwort eines anderen Kontos auf meinen Beitrag, veröffentlicht **nach** der Schwelle → `antworten` enthält genau eine Zeile mit `art = "antwort"`, `anzahl = 1`, `titel = "Neue Antworten auf deine Beiträge"`, und `gesamt` zählt sie mit.
(b) Meine **eigene** Antwort auf meinen Beitrag → keine Antwortzeile.
(c) Antwort **vor** der Schwelle (`veroeffentlicht_am` älter als `benachrichtigungen_gesehen_am`) → keine Antwortzeile.
(d) Antwort auf einen **fremden** Beitrag → keine Antwortzeile.
(e) Antwort **ausgeblendet** (Moderationsentscheidung `ausblenden`) **oder** Elternteil nicht `veroeffentlicht` → keine Antwortzeile.
(f) Zwei Antworten verschiedener Konten auf zwei eigene Beiträge → **eine** Zeile mit `anzahl = 2`, `zeit` = jüngste Antwort.
(g) `ReihenfolgeNachrichtenAbsagenNeuigkeiten` erweitern: `nachrichten` < `antworten` < `erinnerungen` < `absagen` < `neuigkeiten` (Rohreihenfolge der JSON-Felder).
Hilfsmittel: `BeitragAnlegenAsync` um einen optionalen Parameter `Guid? elternbeitragId = null` erweitern (das Feld `ElternbeitragId` trägt `BeitragEintrag` bereits); bestehende Aufrufe bleiben gültig.

### Abnahme
- `dotnet build Mys.slnx -c Release` ohne Warnung und Fehler.
- Voller Prüflauf mit **frischer eigener** Prüfdatenbank (Port 5435), Zahl im Bericht; die neuen Fälle müssen grün sein.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.
- Im Bericht: Zeilenangaben zu Abfrage, Antwortform, Template, Doku und Prüffällen; die selbst gerechneten `sha256sum`-Werte.
