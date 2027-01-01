# Auftrag an Zoo Code

Kennung: MYS-13-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-04 · Persönlicher Treffpunkt (A13) + Ortstreffpunkt (A14) + Verlautbarung

Rolle: **Code (Dienst, Oberfläche, Prüfungen, Doku).** Keine Änderung an `~/webprojects/rwi` — dieses
Paket löst keinen RWI-Aufruf aus. **Keine Datenbankänderung:** `beitrag.treffpunktart` steht seit
`MYS-13-02` (`datastructure.md` § 59.1), `treffpunktart` wird schon in `PinnwandZeile`
(`src/Mys.Data/PinnwandAblaeufe.cs:21`) und im Beitragskopf (`BeitragVerlaufAblaeufe.cs:29`) geliefert
und beim Anlegen geprüft (`BeitragRegeln.IstTreffpunktart`, `BeitragAblaeufe.cs:97`). Also: **keine
neue Tabelle, keine neue Spalte**, kein `ueberschrift` (`[VOR]`), keine `beitrag_lesung`-Nutzung
(Lesungen/Relevanz kommen mit `13-05`), keine KI-Hashtags, keine Gruppen, keine Kontakte, keine
Kartenansicht, kein neues NuGet-Paket, keine neue Bibliothek.
Keine Rückfrage an den Betreiber; wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht als
`[ENT]` mit Begründung nennen.
Grundlage: `uistructure.md` § 20 / A13 und § 21 / A14, `datastructure.md` § 59.1, E-MYS-181/182/183,
Bernds Papier „Sichtbarkeit der Beiträge" (Verlautbarung, persönlicher Treffpunkt).

`MYS-13-03` ist abgenommen (566 Prüfungen grün). **Zwei Sätze der A13/A14-Zielbilder sind mit diesem
Paket bewusst noch nicht erfüllt** und werden in der Doku als `[VOR]` geführt: der Verweis „Antworten"
(E-MYS-191) und die Relevanz-Reihenfolge samt Lesungszählung auf A14 (E-MYS-192, kommt mit `13-05`).

## 1. Leseendpunkt persönlicher Treffpunkt (`src/Mys.Web/BeitragEndpunkte.cs`, `src/Mys.Data/BeitragRepository.cs`)

`GET /api/mys/v1/personen/{kontoId:guid}/beitraege` — öffentlich lesbar wie `GET /api/mys/v1/beitraege`
(eine vorhandene Sitzung verstärkt nur den Sperrfilter, ist aber nicht Pflicht; E-MYS-51).
Abfrageparameter: `limit` 1–50, Vorgabe 20; Keyset `vor_veroeffentlicht_am` und `vor_beitrag_id`, nur
gemeinsam gültig (wie `GET /beitraege`).

Regeln:

- Nur `b.zustand = 'veroeffentlicht'`, nur `b.verfasser_konto_id = @KontoId` **und nur
  `b.treffpunktart = 'persoenlich_und_ort'`** — Verlautbarungen (`nur_ort`) erscheinen hier **nicht**
  (A13, E-MYS-182/183). Der Filter steht in der SQL-Abfrage, nicht in der Oberfläche.
- Ausblendung (aktive Moderationsentscheidung `ausblenden`) und Sperre (blockierter Verfasser aus Sicht
  des aufrufenden Kontos) gelten immer. **Keine** Reichweitenprüfung nach E-MYS-158: A13 hat keinen
  Ortsbezug des Lesers, der Verfasser ist der Ort der Seite.
- Sortierung neueste zuerst, Keyset über `(veroeffentlicht_am, beitrag_id)`, kein Offset.
- Antwort `{beitraege, vor, hatMehr}`; Zeilen in derselben Form wie `GET /beitraege` (`PinnwandZeile`,
  inklusive `treffpunktart`), `hatMehr` über `limit + 1`.
- Unbekannte Konto-Kennung → **200** mit leerer Liste (wie beim Thementreffpunkt: „noch keine Beiträge"
  ist der ehrliche Zustand). Leere oder unbrauchbare Kennung in der Adresse → **404** durch die
  Routenbindung; `limit`/Keyset fehlerhaft → **400**.
- Nur Lesen: kein Schreibvorgang in einem GET, kein SignalR, kein RWI-Aufruf.

## 2. Kopf des persönlichen Treffpunkts (`GET /api/mys/v1/personen/{kontoId:guid}`)

Neuer, rein lesender Endpunkt für den Kopf von A13. Antwort **nur**:
`{konto_id, anzeigename, ort_name}` (Heimatort-Name aus `ort`, `null` wenn kein Ort gesetzt).
Kein `email`, kein `zustand`, keine weiteren Felder — A13 zeigt Anzeigename und Heimatort.
Unbekanntes Konto oder `zustand = 'geloescht'` → **404**; sonst **200**. Kein Schreibweg, kein RWI.

## 3. Kennung des Verfassers am Einzelbeitrag

`beitrag.html` soll den Anzeigenamen auf `/person/<konto-kennung>` verlinken. Der Beitragskopf
(`BeitragVerlaufAblaeufe.BeitragVerlauf`) trägt die Kennung noch nicht. Ergänze **ein** Feld
`verfasser_konto_id` (GUID, `null` bei gelöschtem/entferntem Verfasser) an der bestehenden Antwort von
`GET /api/mys/v1/beitraege/{beitragId}`. Keine weiteren Felder, keine Änderung an den Listenzeilen
(dort steht der Anzeigename; die Liste braucht keine Kennung).

## 4. Oberfläche

### 4.1 Neue Seite `person.html` + `person.js` (A13, `/person/<konto-kennung>`)

Muster `thema.html`/`thema.js` (Alpine für die Bindungen, eigenes JS für Laden und Zustand); keine neue
Bibliothek, kein `innerHTML` mit fremdem Text. Auslieferung in `src/Mys.Web/Oberflaeche.cs` **wie
`/thema/<tag>`**: eine GET-Adresse `/person/<kennung>` ohne weiteren Schrägstrich liefert `person.html`;
`person.html` nutzt `../`-Pfade und setzt `window.MYS_PFADBASIS`.

1. **Kopf:** Anzeigename · Heimatort (fehlt der Ort, entfällt der Punkt) · Zustand („mys/RWI" wie auf den
   anderen Seiten) · Hell/Dunkel.
2. **Liste:** dieselben Zeilen wie der Thementreffpunkt (Art-Abzeichen nur bei `art ≠ nicht_bestimmt`,
   Zeit, Anzeigename, Textanfang, Verweis `/beitrag.html?id=…`), „Ältere laden" über das Keyset.
3. **Verweis „Alle Beiträge des Ortes":** führt zu `ort.html?ort_id=<Heimatort>`; ohne Heimatort wird der
   Verweis **ausgeblendet**.
4. **Zustände:** leer → „Noch keine Beiträge."; Gast → Liste lesbar, kein Zwang zu einem Konto; Fehler →
   Satz in einfacher Sprache mit Vorschlag und „Erneut versuchen".
5. Der Verweis „Antworten" aus `uistructure.md` § 20.2 wird **nicht** gebaut (E-MYS-191); die Doku führt
   ihn als `[VOR]`.

### 4.2 Neue Seite `ort.html` + `ort.js` (A14, Ortstreffpunkt)

1. **Kopf:** Ortsname · Zustand · Hell/Dunkel. Ohne bekannten Ort (kein `ort_id` im Speicher, keine
   Sitzung mit Heimatort) zeigt die Seite „Ort wählen" mit demselben Ortsspeicher wie A2
   (`localStorage`, bei gültiger Sitzung der Heimatort aus `GET /konto`).
2. **Liste:** `GET /api/mys/v1/beitraege?ort_id=…` mit `PinnwandZeile`-Feldern, „Ältere laden" über das
   Keyset; je Zeile Art-Abzeichen, Zeit, Anzeigename (Verweis auf `/person/<verfasser_konto_id>`, nur
   wenn die Kennung in der Antwort steht), Textanfang mit anklickbaren Hashtags (`x-hashtagtext` aus
   `app.js`), Verweis `/beitrag.html?id=…`.
3. **Verlautbarungen:** Zeilen mit `treffpunktart = 'nur_ort'` tragen sichtbar die Kennzeichnung
   „Nur auf dem Ortstreffpunkt". Kein weiterer Unterschied.
4. **Verweis „Beitrag schreiben":** führt zu `schreiben.html?nur_ort=1` (Vorauswahl des Schalters aus
   4.3). Er ist nur sichtbar, wenn die Sitzung schreiben darf (wie auf A2).
5. **Zustände:** leer → „Noch keine Beiträge in diesem Ort."; Gast → Liste lesbar; Fehler → Satz in
   einfacher Sprache mit Vorschlag und „Erneut versuchen".
6. **Noch nicht in diesem Paket:** Relevanz-Satz und Relevanz-Reihenfolge (E-MYS-181), Lesungszählung
   beim Öffnen, Filter nach Art/Zeitraum/Thema (alle `13-05`, E-MYS-192). Die Liste bleibt bis dahin
   neueste zuerst — wie `GET /beitraege` heute sortiert.

### 4.3 Composer `schreiben.html`/`schreiben.js` (A4, Verlautbarung)

- Neuer Schalter (Checkbox) mit sichtbarem Text **„Nur auf dem Ortstreffpunkt veröffentlichen"**,
  darunter der ehrliche Hinweis: „Bleibt über die Adresse öffentlich lesbar — nur nicht auf deinem
  persönlichen Treffpunkt."
- Ist der Schalter gesetzt, sendet der Anlegevorgang `treffpunktart: "nur_ort"`, sonst
  `"persoenlich_und_ort"`. Das Feld gehört in **jeden** Anlegeweg des Composers, den es heute gibt
  (Beitrag und Termin), damit kein Weg die Vorgabe stillschweigend verliert; steht in einem Weg schon
  `treffpunktart`, bleibt es unverändert.
- Vorauswahl: `schreiben.html?nur_ort=1` setzt den Schalter beim Laden. Die vorhandene
  Konto-Voreinstellung (`konto_voreinstellung`) wird davon **nicht** verändert.
- `beitrag.html`: eine Verlautbarung trägt ebenfalls die Kennzeichnung „Nur auf dem Ortstreffpunkt"; der
  Anzeigename verlinkt auf `/person/<verfasser_konto_id>` (Feld aus Abschnitt 3).

### 4.4 Verweise und Ablage

- `index.html`: in der Bereichsleiste ein Eintrag **„Ortstreffpunkt"** auf `./ort.html` (neben
  „Veranstaltungen"); der Name ist neu, „Pinnwand" bleibt gestrichen.
- `sw.js`: `FASSUNG` erhöhen und `person.html`, `person.js`, `ort.html`, `ort.js` in die Positivliste
  aufnehmen (ohne erhöhte Fassung erreicht die Korrektur den Nutzer nie).

## 5. Prüfungen

- Neu `tests/Mys.Tests/PersonTreffpunktTests.cs` (Muster `ThemenEndpunktTests.cs`, echte Sitzung über
  `RegistriereUeberEndpunktAsync`/`MitCookie`, `PinnwandEndpunktTests.SchemaAnwendenAsync` für das
  Schema — **kein eigener DROP-Block**): Beitrag mit `nur_ort` fehlt in
  `/personen/{id}/beitraege`, steht aber in `GET /beitraege?ort_id=`; fremdes Konto sieht nur dessen
  Beiträge; Gast ohne Sitzung liest; Ausblendung und Sperre wirken; Keyset ohne Doppeleinträge;
  `limit` 0/51 → 400; unbekannte Kennung → 200 leer; `GET /personen/{id}` → 200 mit **genau**
  `konto_id`/`anzeigename`/`ort_name` (kein `email`), unbekannt → 404; `verfasser_konto_id` im
  Einzelbeitrag stimmt.
- Oberflächenprüfung (Muster `OberflaecheTests.cs`): `person.html`/`person.js`/`ort.html`/`ort.js` in der
  `sw.js`-Positivliste, Fassung erhöht, `/person/<kennung>` liefert `person.html`, sichtbarer Text des
  Schalters „Nur auf dem Ortstreffpunkt veröffentlichen" und der Kennzeichnung „Nur auf dem
  Ortstreffpunkt", leere Meldungen beider Seiten, `?nur_ort=1` setzt die Vorauswahl,
  `PwaOfflineTests` um die neuen HTML-Seiten ergänzen (bewusste Ausnahmen wie `thema.html`).
- **Keine neue Tabelle** → die Aufräum-Blöcke bleiben **59 Dateien**; zähle vorher/nachher und nenne
  beide Zahlen.

## 6. Doku (Pflicht, E-MYS-142)

- `uistructure.md`: **A13** (§ 20) und **A14** (§ 21) ohne `[VOR]` in der Überschrift, „Umgesetzt in
  `MYS-13-04`"; Bedienteile/Abnahmepunkte an das Gebaute anpassen; in A13 den Verweis „Antworten" als
  `[VOR]` (E-MYS-191) und in A14 Relevanz-Satz, Lesungszählung und Filter als `[VOR]` mit Verweis auf
  `13-05` (E-MYS-192) kennzeichnen. In der Übersichtstabelle (Zeilen 108–111) die Spalte „Stufe" auf den
  gebauten Stand ziehen — **A15 steht dort fälschlich noch auf „2.5 (geplant)"** und ist mit `13-03`
  gebaut; Fassungszeile.
- `datastructure.md`: § 59.1 — `ueberschrift` bleibt `[VOR]`; Herkunft der beiden neuen Leseendpunkte
  („gelesen von `GET /api/mys/v1/personen/{kontoId}/beitraege`", „`GET /api/mys/v1/personen/{kontoId}`")
  ergänzen, im Kopf von § 59 `13-04` als gebaut nennen; Fassungszeile.
- `docs/01-mys-schnittstelle.md`: zwei neue Vorgänge (persönlicher Treffpunkt, Konto-Kopf) mit
  Parametern, Antwortform (`hatMehr`, `konto_id`/`anzeigename`/`ort_name`), Fehlerfällen und dem Satz,
  dass Ausblendung und Sperre immer gelten; beim Einzelbeitrag `verfasser_konto_id` nachtragen; § 10
  Hinweis „rein lesend, kein RWI"; Fassungszeile.
- `README.md`: § 1.8 und § 7.3 Paketliste um `13-04` (gebaut) ergänzen; Fassungszeile und
  Änderungsprotokoll.

## 7. Grenzen

Nicht in diesem Paket: Lesungen, Relevanzsortierung, Filter und Stichwortsuche auf A14 (13-05), Gruppen
(13-06), Kontakte/Blockierung im RWI (13-07), Radius und Bestandsnachzug (13-08), `ueberschrift`,
KI-Hashtags, Kartenansicht, Änderungen an `~/webprojects/rwi`, Änderungen an `db/mys-schema.sql`
(nichts Neues nötig).

## 8. Abnahme

`dotnet build Mys.slnx` **0 Warnungen, 0 Fehler**; voller Lauf gegen eine **frische eigene** Prüfdatenbank
(Port 5435, Passwort vorher per `ALTER USER` aus `~/.mys-db-pw`, je Lauf neue Datenbank, kein
`DROP DATABASE`). Der Bericht nennt: Aufräum-Blöcke vorher/nachher (59/59), Prüfungen
gesamt/fehlgeschlagen/übersprungen, jede geänderte Datei mit drei Sätzen, die Belegzeilen für die beiden
Endpunkte, die zwei Seiten, den Schalter im Composer und die Kennzeichnung der Verlautbarung, und
ausdrücklich, dass `~/webprojects/rwi` sowie `db/mys-schema.sql` unberührt sind.
