# Auftrag an Zoo Code

Kennung: MYS-12-25
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-25 · Kontaktanfrage annehmen oder ablehnen — eigene Seite

Rolle: **eine Seite, ein Skript, ein Link in der Hinweiszeile, ein Knopf im Gesprächskopf, Prüffälle, Doku.** Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, kein RWI-Aufruf.
Grundlage: `src/Mys.Web/KontaktEndpunkte.cs` (Z. 78–86 Routen, `AnnehmenAsync` liefert `200 { kontaktanfrageId, gespraechId }`); `docs/01-mys-schnittstelle.md` Z. 40–44; `uistructure.md` § 19.9; `README.md` § 1.8; `docs/entscheidungen.md` **E-MYS-169**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. Die Wege sind fertig: `POST /api/mys/v1/kontaktanfragen/{id}/annehmen` → `200 { kontaktanfrageId, gespraechId }`, `…/ablehnen` und `…/zurueckziehen` → `200`, alle drei nur für die berechtigte Seite; `GET /api/mys/v1/kontaktanfragen` → `200` mit den eigenen offenen Anfragen samt `gegenueberAnzeigename`; alle vier verlangen bestätigte Ortszugehörigkeit (`403 nicht_bestaetigt`).
2. In der Oberfläche fehlt der Weg vollständig — Nachweis: `grep -rin "kontaktanfrage" src/Mys.Web/wwwroot/*.html src/Mys.Web/wwwroot/*.js` findet nichts. Wer angeschrieben wird, sieht „Neue Kontaktanfragen (1)" im Hinweisbalken (MYS-12-24) und kann nichts tun; es entsteht kein Gespräch.
3. Muster für eine Seite: `gespraeche.html`/`gespraeche.js` und `konto.html`/`konto.js` (Alpine `x-data`, `fetch` mit `credentials: 'same-origin'`, Zustände lädt/leer/fehler/gefuellt, Rückweg `./`). Die eigene Konto-Kennung liefert `GET /api/mys/v1/konto` im Feld `konto_id`.

### Umsetzung
1. **Neue Seite** `src/Mys.Web/wwwroot/kontaktanfragen.html`: Aufbau wie `gespraeche.html` (gleicher Kopf, Rückweg `./`, `h1` „Kontaktanfragen“), Alpine-Bereich mit drei Zuständen und zwei Listen:
   - **„An dich“** (eingehend): je Zeile `gegenueberAnzeigename` (leer → „Unbekannt“), `erstelltAm` in Ortszeit (`toLocaleString('de-DE')`), zwei Knöpfe **„Annehmen“** und **„Ablehnen“**.
   - **„Von dir“** (ausgehend): je Zeile Name, Zeit, ein Knopf **„Zurückziehen“**.
   - **Leer:** „Keine offenen Kontaktanfragen.“ **Fehler:** Satz mit „Erneut versuchen“. `401` → `./anmelden.html`, `403 nicht_bestaetigt` → Hinweis „Deine Ortszugehörigkeit ist noch nicht bestätigt.“ mit Link `./konto.html`.
   - **Kein freier Text, kein Eingabefeld** (E-MYS-65): vor der Annahme wird nichts geschrieben.
2. **Neues Skript** `src/Mys.Web/wwwroot/kontaktanfragen.js` (Muster `gespraeche.js`): lädt `GET /api/mys/v1/konto` (`konto_id`) und `GET /api/mys/v1/kontaktanfragen`, teilt nach `vonKontoId == konto_id` in ausgehend („Von dir“) und eingehend („An dich“), sortiert je Liste absteigend nach `erstelltAm`. Die Knöpfe senden `POST …/{id}/annehmen` bzw. `/ablehnen` bzw. `/zurueckziehen` mit leerem Rumpf, sind während des Aufrufs `disabled`; danach Liste neu laden. Bei `annehmen` mit `gespraechId` in der Antwort **direkt weiterleiten** auf `./gespraeche.html?gespraech=<gespraechId>` — der Chat ist das Ziel der Annahme. Bei `ablehnen`/`zurueckziehen` Meldung „Erledigt.“ und die Zeile verschwindet.
3. **`src/Mys.Web/wwwroot/index.html`:** in der Anfragen-`<template>` des Hinweisbalkens wird das `<span>` zu `<a class="link-primary" href="./kontaktanfragen.html" x-text="…" …>`; Text und Reihenfolge unverändert, **nur dieser eine Block**, keine andere Gruppe wird Link.
4. **`src/Mys.Web/wwwroot/gespraeche.html`:** im Kopf neben dem `h1` ein kleiner Knopf „Kontaktanfragen“ auf `./kontaktanfragen.html` (Rückweg zu offenen Anfragen auch ohne Hinweiszeile). `gespraeche.js` bleibt unberührt.
5. **`src/Mys.Web/wwwroot/sw.js`:** `kontaktanfragen.js` in `POSITIVLISTE` aufnehmen (alphabetisch nach `konto.js`) und `FASSUNG` von `v20` auf **`v21`** erhöhen (E-MYS-127). `kontaktanfragen.html` wird **nicht** gelistet (keine Ansichtsseiten).
6. **Doku:** `uistructure.md` neue Untersektion **§ 19.10 Kontaktanfragen** (Zweck, Zugriff, Reihenfolge, Zustände, Rechte: nur der Empfänger nimmt an, nur der Absender zieht zurück, kein freier Text) und UI-02-Eintrag „eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-25)“ mit `sha256sum` von `kontaktanfragen.html`, `kontaktanfragen.js`, `index.html`, `gespraeche.html` und `sw.js` Fassung `v21`; `docs/01-mys-schnittstelle.md` Z. 40–44 um den Oberflächenweg `kontaktanfragen.html` ergänzen (kein Feld geändert); `README.md` § 1.8 Paketliste `12-25` („eine Kontaktanfrage lässt sich annehmen oder ablehnen“), Fassungen der drei Dokumente fortschreiben; **`datastructure.md` bleibt unverändert** (keine Datenänderung) — das im Bericht ausdrücklich festhalten.

### Prüffälle (`tests/Mys.Tests/OberflaecheTests.cs`, Muster dort; keine neue Tabelle, Aufräum-Blöcke unverändert)
(a) `GET /kontaktanfragen.html` → `200`, enthält „Kontaktanfragen“, „Annehmen“, „Ablehnen“, „Zurückziehen“, „Keine offenen Kontaktanfragen“.
(b) `GET /kontaktanfragen.js` → `200`; `GET /sw.js` enthält `kontaktanfragen.js` und `FASSUNG = 'v21'`.
(c) `index.html` und `gespraeche.html` enthalten den Link `./kontaktanfragen.html`.

### Abnahme
- `dotnet build Mys.slnx -c Release` ohne Warnung und Fehler.
- Voller Prüflauf mit **frischer eigener** Prüfdatenbank (Port 5435), Zahl im Bericht; die neuen Fälle grün.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.
- Im Bericht: Zeilenangaben zu Seite, Skript, beiden Links, `sw.js` und Doku; die selbst gerechneten `sha256sum`-Werte.
