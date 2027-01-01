# Auftrag an Zoo Code

Kennung: MYS-13-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-03 · Thementreffpunkt — `GET /api/mys/v1/themen/{tag}`, Seite `/thema/<tag>`, anklickbare Hashtags

Rolle: **Code (Dienst, Oberfläche, Prüfungen, Doku).** Keine Änderung an `~/webprojects/rwi` — dessen
Schnittstelle wird in diesem Paket nicht gebraucht. **Keine Datenbankänderung:** `hashtag` und
`beitrag_hashtag` stehen seit `MYS-13-02` (`datastructure.md` § 59.2); keine Spalte an `beitrag`, kein
`ueberschrift`, keine `beitrag_lesung`-Nutzung (Lesungen kommen mit `13-05`), keine KI-Hashtags
(`quelle = 'ki'` bleibt ungenutzt), keine Kartenansicht, kein neues NuGet-Paket, keine neue Bibliothek.
Keine Rückfrage an den Betreiber; wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht als
`[ENT]` mit Begründung nennen.
Grundlage: `uistructure.md` § 22 / A15, `datastructure.md` § 59.2, E-MYS-179/184, Bernds Papier
„Sichtbarkeit der Beiträge" Abschnitt „Hashtags" („Groß/Kleinschreibung und Sonderzeichen werden bei
Hashtags ignoriert").

`MYS-13-02A` ist abgenommen (562 Prüfungen grün, RWI 2.5). In diesem Paket geht es **nur** um den
Thementreffpunkt: eine Normierung, ein Leseendpunkt, eine Seite und anklickbare Hashtags.

## 1. Normierung im Kern (`src/Mys.Core/HashtagRegeln.cs`)

`HashtagRegeln.AusText` bleibt in der Wirkung unverändert (höchstens fünf Tags, Reihenfolge des Textes).
Ergänze eine reine Funktion `Normiere(string? wert)`: alle Zeichen außer Buchstaben und Ziffern werden
entfernt (nicht als Trenner benutzt), das Ergebnis ist klein geschrieben; leerer Rest oder mehr als
50 Zeichen gilt als unbrauchbar (Rückgabe `null`). `AusText` und `Normiere` müssen dieselbe
Zeichenregel benutzen (`char.IsLetterOrDigit`, `char.ToLowerInvariant`) — keine zweite Rechnung.
Prüffälle: `#Hilfe` und `HILFE` ergeben `hilfe`, `Hil-fe` ergibt `hilfe`, `###` ergibt `null`.

## 2. Leseendpunkt (`src/Mys.Web/BeitragEndpunkte.cs`)

`GET /api/mys/v1/themen/{tag}` — öffentlich lesbar wie `GET /api/mys/v1/beitraege` (eine vorhandene
gültige Sitzung verstärkt nur den Sperrfilter, ist aber nicht Pflicht; E-MYS-51). Abfrageparameter:

- `ort_id` (optional, GUID): Ort, in dem gesucht wird.
- `ueberall` (`true`/`false`, Vorgabe `false`): ortsübergreifend. Ist `ueberall=true`, wird `ort_id`
  nicht ausgewertet; sind beide gesetzt, gilt `ueberall` (im Bericht nennen).
- `limit` 1–50, Vorgabe 20 (wie `GET /beitraege`).
- Keyset `vor_veroeffentlicht_am` und `vor_beitrag_id`, nur gemeinsam gültig (wie `GET /beitraege`).

Regeln:

- Unbrauchbarer Tag (nach `Normiere` `null`) → **400** „tag fehlt oder ist ungueltig".
- Ein gültiger, aber unbekannter Tag → **200** mit leerer Liste, kein 404: „noch keine Beiträge" ist der
  ehrliche Zustand, und die Oberfläche erklärt ihn.
- `ueberall=false` ohne brauchbares `ort_id` → **400** wie bei `GET /beitraege` („ort_id fehlt oder ist
  ungueltig").
- Gleiche Sichtbarkeitsregeln wie der Ortstreffpunkt: nur veröffentlichte Beiträge, aktive
  Moderationsentscheidung `ausblenden`, Sperre (blockierter Verfasser aus Sicht des aufrufenden Kontos),
  bei gesetztem `ort_id` die Reichweite nach E-MYS-158 (fremder Ort nur `nachbarschaft`). Bei
  `ueberall=true` entfällt nur der Ortsfilter, **nicht** Ausblendung und Sperre.
- Antwortzeilen in derselben Form wie `GET /beitraege` (gleiche Felder, gleiche Reihenfolge), zusätzlich
  `tag` (normiert) und `hatMehr` wie dort. Kein neues Antwortfeld an der Beitragszeile.
- Nur Lesen: kein Schreibvorgang in einem GET, kein SignalR, kein RWI-Aufruf, kein Zugriff auf
  `beitrag_hashtag.quelle = 'ki'`-Sonderfälle (beide Quellen zählen gleich).

## 3. Oberfläche

### 3.1 Neue Seite `thema.html` + `thema.js` (`src/Mys.Web/wwwroot/`)

Muster `beitrag.html`/`beitrag.js` (Alpine für die Bindungen, eigenes JS für Laden und Zustand); keine
neue Bibliothek, kein `innerHTML` mit fremdem Text.

1. **Kopf:** „Thema #<tag>" · Zustand („mys/RWI" wie auf den anderen Seiten) · Hell/Dunkel.
2. **Umschalter „nur mein Ort / überall":** „nur mein Ort" sendet das `ort_id` des angezeigten Ortes
   (derselbe Ortsspeicher wie A2: `localStorage`, bei gültiger Sitzung der Heim-Ort aus `GET /konto`),
   „überall" sendet `ueberall=true`. Ohne bekannten Ort wird der Umschalter **ausgeblendet** und
   ortsübergreifend geladen (A15, Zustand „Kein Ort").
3. **Liste:** gleiche Zeilen wie der Ortstreffpunkt (Art-Abzeichen nur bei `art ≠ nicht_bestimmt`, Zeit,
   Anzeigename, Textanfang, Verweis `/beitrag.html?id=…`), „Ältere laden" über das Keyset.
4. **Zustände:** leer → „Zu diesem Thema gibt es noch keine Beiträge."; Gast → Liste lesbar, kein Zwang
   zu einem Konto; Fehler → Satz in einfacher Sprache mit Vorschlag und „Erneut versuchen".

### 3.2 Hashtags im Text anklickbar (`app.js`, `beitrag.js`)

Die Textanzeige der Beitragsliste (`app.js`) und des Einzelbeitrags samt Antworten (`beitrag.js`) bildet
`#wort` als Verweis auf `/thema/<normiertes wort>` ab. Der Text wird **als Textknoten** eingesetzt und die
Verweise als Elemente daneben gehängt — kein `innerHTML` mit Beitragstext (XSS). Ein `#` mitten im Wort
(z. B. `a#b`) bleibt Text; ein Tag beginnt nur am Textanfang oder nach Leerraum bzw. einem der Zeichen
`, . ; : ! ? ( ) [ ] { } " ' „ “ – —`. Die Normierung im Browser muss dieselbe Wirkung haben wie
`HashtagRegeln.Normiere`; die Fünf-Tags-Grenze gilt nur beim Speichern, nicht beim Anzeigen.

### 3.3 Ablage

`sw.js`: `FASSUNG` erhöhen und `thema.html`/`thema.js` in die Positivliste aufnehmen. Ohne erhöhte
Fassung erreicht die Korrektur den Nutzer nie (Skill-Wissen, schon zweimal aufgetreten).

## 4. Prüfungen

- Neu `tests/Mys.Tests/ThemenEndpunktTests.cs` (Muster `PinnwandEndpunktTests.cs`, echte Sitzung über
  `RegistriereUeberEndpunktAsync`/`MitCookie`): `#Hilfe` und `#hilfe` liefern dieselbe Liste; unbekannter
  Tag → 200 leer; `###` → 400; kein `ort_id` ohne `ueberall` → 400; `limit` 0/51 → 400; Keyset nur
  gemeinsam; Ausblendung, Sperre und Reichweite wirken; Gast ohne Sitzung liest; `hatMehr` stimmt.
- Oberflächenprüfung (Muster `OberflaecheTests.cs`): `thema.html`/`thema.js` in der `sw.js`-Positivliste,
  Fassung erhöht, sichtbarer Text des Umschalters, leere Meldung, Linkbildung `#wort` → `/thema/wort`
  und `a#b` bleibt Text.
- **Keine neue Tabelle** → die Aufräum-Blöcke bleiben 59 Dateien; zähle vorher/nachher und nenne beide
  Zahlen. Die Tabellen `hashtag`/`beitrag_hashtag` stehen seit `MYS-13-02` in allen Blöcken.

## 5. Doku (Pflicht, E-MYS-142)

- `uistructure.md`: A15 (Zeile 1179) sagt „Umgesetzt in `MYS-13-05`" — **richtigstellen auf `MYS-13-03`**,
  `[VOR]` in der Überschrift entfernen, Bedienteile/Abnahmepunkte an das Gebaute anpassen (Seite
  `/thema/<tag>`, Umschalter, Linkbildung), Fassungszeile.
- `datastructure.md` § 59.2: Herkunft ergänzen („gelesen von `GET /api/mys/v1/themen/{tag}`"), im Kopf von
  § 59 `13-03` als gebaut nennen; Fassungszeile.
- `docs/01-mys-schnittstelle.md` § 10: neuer Endpunkt mit Parametern, Antwortform, Fehlerfällen (400/200
  leer) und dem Hinweis, dass Sperre/Ausblendung immer gelten; Fassungszeile.
- `README.md`: § 1.8 und § 7.3 Paketliste um `13-03` (gebaut) ergänzen; Fassungszeile und
  Änderungsprotokoll.

## 6. Grenzen

Nicht in diesem Paket: Lesungen/Relevanz (13-05), persönlicher Treffpunkt und Ortstreffpunkt (13-04),
Gruppen (13-06), Kontakte (13-07), `ueberschrift`, KI-Hashtags, Kartenansicht, Änderungen an
`~/webprojects/rwi`, Änderungen an `db/mys-schema.sql` (nichts Neues nötig).

## 7. Abnahme

`dotnet build Mys.slnx` **0 Warnungen, 0 Fehler**; voller Lauf gegen eine **frische eigene** Prüfdatenbank
(Port 5435, Passwort vorher per `ALTER USER` aus `~/.mys-db-pw`, je Lauf neue Datenbank, kein
`DROP DATABASE`). Der Bericht nennt: Aufräum-Blöcke vorher/nachher (59/59), Prüfungen
gesamt/fehlgeschlagen/übersprungen, jede geänderte Datei mit drei Sätzen, die Belegzeilen für
`HashtagRegeln.Normiere`, den Endpunkt, die Seite und die Linkbildung, und ausdrücklich, dass
`~/webprojects/rwi` sowie `db/mys-schema.sql` unberührt sind.
