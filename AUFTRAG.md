# Auftrag an Zoo Code

Kennung: MYS-13-02A
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-02A · RWI-Verhältnisse: interner Knoten und Verhältnisse `verfasser`, `standort_von`, `thema`

Rolle: **Code (Kern, Daten, Web-Naht, Prüfungen, Doku).** Keine Oberfläche: `src/Mys.Web/wwwroot/**`
bleibt unberührt (kein `sw.js`, keine HTML-/JS-Datei). **Keine Änderung am RWI-Projekt** —
`~/webprojects/rwi` wird nicht angefasst; mys nutzt nur dessen veröffentlichte Schnittstelle **2.5**.
Keine neue Spalte an `beitrag`, kein `ueberschrift`. Keine Rückfrage an den Betreiber; wo der Auftrag
eine Lücke lässt, selbst entscheiden und im Bericht als `[ENT]` mit Begründung nennen.
Grundlage: `datastructure.md` § 59.5 (dort noch `[VOR]`), E-MYS-178/182/184/**187**/**188**,
RWI-Vertrag 2.5 (`docs/02-api-vertrag.md` des RWI: `PUT /api/v1/rwi` mit `quelle` + `schluessel`,
`PUT/POST/DELETE /api/v1/relations…`).

`MYS-13-02` ist abgenommen (554 Prüfungen grün): `treffpunktart`, `hashtag`/`beitrag_hashtag`,
`beitrag_lesung` und der Lesungsendpunkt stehen. In diesem Paket geht es **nur** um den Weg nach außen:
interne Knoten und drei Verhältnisse. **Kein Inhalt** verlässt mys (kein Text, kein Anzeigename, keine
Adresse) — nur Kennungen, Schlüssel, Rollen.

### 1. Kennungen (`src/Mys.Core/Rwi/KnotenKennung.cs`, neu)

- `Konto(Guid kontoId)` → `UUIDv5(Kennung.Namensraum, "anwendung:mys|konto:" + kontoId.ToString("D"))`.
- `Ort(Guid ortId)` → `UUIDv5(Kennung.Namensraum, "anwendung:mys|ort:" + ortId.ToString("D"))`.
- `Thema(string tag)` → `UUIDv5(Kennung.Namensraum, "anwendung:mys|thema:" + tag)` (`tag` wie gespeichert:
  klein, ohne `#`).
- Das Paket `ItKuemmerer.Rwi.Core` 0.1.0 kennt `Kennung.AusAnwendung` **nicht**; die UUIDv5-Rechnung steht
  deshalb schon in `src/Mys.Core/Rwi/VerhaeltnisKennung.cs`. Diese Rechnung an **eine** Stelle ziehen
  (z. B. `internal static class Uuid5` mit `Bilden(Guid namensraum, string name)`) und von
  `VerhaeltnisKennung` und `KnotenKennung` gemeinsam nutzen. **Bedingung:** `VerhaeltnisKennung.Kommentar`
  liefert vorher und nachher denselben Wert — als festen Erwartungswert im Prüffall verankern.
- `VerhaeltnisKennung` bekommt drei neue statische Methoden (feste Rechnung nach Z4, wie `Kommentar`):
  `Verfasser(Guid beitragId)` → Schlüssel `verhaeltnis:verfasser:<beitrag_id>`,
  `Standort(Guid beitragId)` → `verhaeltnis:standort:<beitrag_id>`,
  `Thema(string tag)` → `verhaeltnis:thema:<tag>`.

### 2. Schreibnaht erweitern (`IRwiVerhaeltnisse`, `HttpRwiVerhaeltnisse`)

- Neues `record RwiKnoten(Guid Kennung, string Quelle, string Schluessel, string Sichtbarkeit)` und
  `Task<RwiVerhaeltnisErgebnis> KnotenSichernAsync(RwiKnoten knoten, CancellationToken = default)`.
- `HttpRwiVerhaeltnisse` sendet `PUT api/v1/rwi` mit dem Rumpf `{ "quelle": …, "schluessel": …,
  "sichtbarkeit": … }` — **entweder** `url` **oder** `quelle` + `schluessel`, nicht beides.
  Antwort: `201` → `Neu`, `200` → `Vorhanden`, `400`/`401`/`409` → `Unbrauchbar`,
  `404` → `NichtGefunden`, sonst `Ausfall`. Kopfzeile `X-Rwi-Schluessel` setzt die Klasse bereits im
  Konstruktor; Schlüssel nie ausgeben, nie protokollieren.
- Die Signaturänderung an `IRwiVerhaeltnisse` trifft in den Prüfungen nur **eine** Doppelung
  (`TestRwiVerhaeltnisse` in `tests/Mys.Tests/RwiVerhaeltnisTests.cs`) — dort ergänzen, nicht umbauen.

### 3. Nachhol-Liste für Knoten (`db/mys-schema.sql`, `src/Mys.Data`)

- Neue Tabelle (durchgehend `IF NOT EXISTS`, Abschnitt mit Kommentar „WP-13-02A"):
  `rwi_knoten_nachhol(id bigserial PRIMARY KEY, knoten_guid uuid NOT NULL, quelle text NOT NULL,
  schluessel text NOT NULL, sichtbarkeit text NOT NULL CHECK (sichtbarkeit IN ('oeffentlich','geschlossen')),
  versuche integer NOT NULL DEFAULT 0, angelegt_am timestamptz NOT NULL, zuletzt_versucht_am timestamptz,
  erledigt_am timestamptz)` und `CREATE UNIQUE INDEX IF NOT EXISTS ux_rwi_knoten_nachhol_offen
  ON rwi_knoten_nachhol (knoten_guid) WHERE erledigt_am IS NULL;` (dieselbe offene Handlung nicht doppelt).
- **Warum eine eigene Tabelle** (E-MYS-188): `rwi_nachhol` verlangt `verhaeltnis_art`
  (`kette|baum|graph|geometrie`) und einen `bezug` — ein Knoten hat beides nicht.
- Anbindung wie beim vorhandenen `RwiNachholRepository`: `EintragenAsync`, `OffeneLesenAsync`,
  `VersuchenAsync` (erledigt/Fehler, `versuche` hochzählen). Kein neuer Endpunkt.
- `rwi_knoten_nachhol` in **jeden** Aufräum-Block der Prüfungen eintragen. Vorher zählen:
  `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` (Stand 01.01.2027: **58**);
  nachher muss dieselbe Zahl mit je einer Zeile mehr belegt sein.

### 4. Ablauf (`src/Mys.Data/RwiVerhaeltnisAblaeufe.cs`, `BeitragAblaeufe.cs`, `BeitragRepository.cs`)

- Zwei neue öffentliche Wege am vorhandenen `RwiVerhaeltnisAblaeufe` (Muster `EinreihenAntwortAsync`
  unverändert lassen):
  - `EinreihenBeitragAsync(BeitragEintrag beitrag, IReadOnlyList<string> hashtags, CancellationToken)`:
    reiht **zuerst** die Knoten ein — `mys|konto:<verfasser_konto_id>` `geschlossen`,
    `mys|ort:<ort_id>` `geschlossen`, je Hashtag `mys|thema:<tag>` `oeffentlich` —, **dann** die
    Verhältnisse:
    | Verhältnis | Kennung | `art` | `bezug` | Träger | Mitglied | `rolle` | Bezeichnung |
    |---|---|---|---|---|---|---|---|
    | Verfasser | `VerhaeltnisKennung.Verfasser(beitrag_id)` | `graph` | `verfasser` | RWI-Kennung des Beitrags | `KnotenKennung.Konto(verfasser_konto_id)` | `verfasser` | `Verfasser` |
    | Standort | `VerhaeltnisKennung.Standort(beitrag_id)` | `graph` | `standort_von` | RWI-Kennung des Beitrags | `KnotenKennung.Ort(ort_id)` | `standort` | `Standort` |
    | Thema | `VerhaeltnisKennung.Thema(tag)` | `graph` | `thema` | `KnotenKennung.Thema(tag)` | RWI-Kennung des Beitrags | `beitrag` | `Thema` |
    `sichtbarkeit` im Rumpf bleibt `oeffentlich`; das RWI leitet `geschlossen` aus geschlossenen
    Mitgliedern ab (Z12) — in mys **nicht** selbst rechnen. Fehlt `RwiKennung` (nicht indexiert) oder
    `VerfasserKontoId`, wird nichts eingereiht.
  - `EinreihenBeitragWiderrufAsync(BeitragEintrag beitrag, IReadOnlyList<string> hashtags,
    CancellationToken)`: je Verhältnis eine `ab`-Zeile (Mitglied austragen). Knoten bleiben stehen —
    die Kennung ist der stabile Bezug, ein erneuter Beitrag mit demselben Hashtag braucht ihn wieder.
- **Anhängen statt Ersetzen:** der vorhandene `NachholenAsync` hängt beim `an` zuerst an und legt das
  Verhältnis nur bei `NichtGefunden` an. So bleibt es. Für `thema` ist das zwingend — ein `PUT` mit
  vollständiger Mitgliederliste würde alle früheren Beiträge des Themas austragen.
  Erweiterung: vor den Verhältniszeilen die **offenen Knotenzeilen** sichern (gleiche Zählung
  `hoechstens = 25`, eigene Schleife), damit ein später angelegtes Verhältnis seinen Knoten vorfindet.
- Haken setzen in `BeitragAblaeufe.VeroeffentlichenAsync`: nach erfolgreichem
  `_beitraege.VeroeffentlichenAsync` (neben dem bestehenden Antwort-Zweig) — für jeden veröffentlichten
  Beitrag, nicht nur für Antworten. Und im Widerrufs-/Löschweg neben `VerhaeltnisWiderrufenAsync`
  (dort läuft heute nur der Kommentarfall; der neue Weg gilt für jeden Beitrag mit `RwiKennung`).
- **Hashtags lesen:** `BeitragRepository.LesenAsync` arbeitet mit `SELECT *`, deshalb bleibt
  `BeitragEintrag.Hashtags` dort **leer**. Neue Methode `HashtagsLesenAsync(Guid beitragId)` (liest
  `beitrag_hashtag` → `hashtag.tag`, aufsteigend) und diese im Ablauf benutzen; den Text **nicht** neu
  auswerten.
- Ausfälle: Veröffentlichen, Bearbeiten und Löschen bleiben erfolgreich; kein Fehler nach außen; alles
  Nachholbare bleibt offen (`Neu`/`Vorhanden` = erledigt, alles andere = nicht erledigt).

### 5. Prüfungen (`tests/Mys.Tests/TreffpunkteRwiTests.cs`, neu; Muster `RwiVerhaeltnisTests.cs`)

1. Kennungen: feste UUIDv5-Erwartungswerte für `KnotenKennung.Konto/Ort/Thema` und
   `VerhaeltnisKennung.Verfasser/Standort/Thema`; `VerhaeltnisKennung.Kommentar` liefert unverändert
   denselben Wert wie vor der Umstellung.
2. Veröffentlichen eines Beitrags mit zwei Hashtags: **zwei Knotenzeilen** (Konto + Ort `geschlossen`) und
   **zwei Thema-Zeilen** (`oeffentlich`), **drei Verhältniszeilen** (`verfasser`, `standort_von`, `thema`
   je Hashtag → zwei) mit richtigen Kennungen, Rollen und Trägern; **Reihenfolge** Knoten vor Verhältnis.
3. Beitrag ohne Hashtag: keine Thema-Zeile, kein `thema`-Verhältnis; `verfasser`/`standort_von` bleiben.
4. Widerruf/Löschen: je Verhältnis eine `ab`-Zeile, **keine** Knoten-Widerrufszeile.
5. Ausfall: RWI nicht erreichbar → Zeilen bleiben offen (`erledigt_am IS NULL`); zweiter
   `NachholenAsync` mit erreichbarem RWI erledigt sie, Knotenzeilen vor Verhältniszeilen; Doppelaufruf
   erzeugt dank des offenen Unique-Index keine zweite offene Zeile.
6. `KnotenSichernAsync` sendet nur `quelle`, `schluessel`, `sichtbarkeit` und die Kopfzeile
   `X-Rwi-Schluessel` — kein Text, kein Anzeigename, keine Adresse im Rumpf.
7. Aufräum-Blöcke: 58 Dateien vorher, 58 Dateien nachher, je eine Zeile `rwi_knoten_nachhol` mehr;
   `db/mys-schema.sql` bleibt zweimal einspielbar.

### 6. Doku

- `datastructure.md` § 59.5 auf „Gebaut mit `MYS-13-02A`" ziehen: Kennungsschema (`mys|konto:<id>`,
  `mys|ort:<id>`, `mys|thema:<tag>`), die drei Verhältnis-Kennungen samt Träger/Mitglied/Rolle,
  Sichtbarkeiten, neue Tabelle `rwi_knoten_nachhol`; Fassungszeile auf 0.27.
- `docs/01-mys-schnittstelle.md` § 10: ausgehende Aufrufe `PUT /api/v1/rwi` (`quelle` + `schluessel`,
  `401` ohne Dienstschlüssel), `PUT /api/v1/relations/{guid}` und `POST …/mitglieder`, `DELETE
  …/mitglieder/{rwiGuid}`; Fassungszeile auf 0.41.
- `README.md` § 1.8: Paketliste `13-02A` (gebaut), Fassungszeile 0.32; in der WP-Tabelle (Zeile mit
  „WP-13") den Verweis „Zielbild in `datastructure.md` § 53" auf **§ 59** richtigstellen (Doku-Wart aus
  E-MYS-187).
- `uistructure.md` bleibt unberührt.

### 7. Abnahme

`dotnet build Mys.slnx` **0 Warnungen, 0 Fehler**; voller Lauf gegen eine **frische eigene**
Prüfdatenbank (Port 5435, Passwort vorher per `ALTER USER` aus `~/.mys-db-pw`, je Lauf neue Datenbank,
kein `DROP DATABASE`). Der Bericht nennt: Aufräum-Blöcke vorher/nachher, Prüfungen
gesamt/fehlgeschlagen/übersprungen, jede geänderte Datei mit drei Sätzen, die Belegzeilen für
`KnotenKennung`, `VerhaeltnisKennung`, `KnotenSichernAsync`, die neue Tabelle und den Haken in
`VeroeffentlichenAsync` — und ausdrücklich, dass `src/Mys.Web/wwwroot/**` sowie `~/webprojects/rwi`
unberührt sind.
