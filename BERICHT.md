# Rückmeldung von Zoo Code

Kennung: MYS-13-02A
Status: FERTIG

## Auftrag

WP-13-02A: RWI-Verhältnisse zum Grundgerüst der Treffpunkte — interne Knoten
(`mys|konto:<id>` und `mys|ort:<id>` geschlossen, `mys|thema:<tag>` öffentlich) mit
`KnotenKennung`, neue Schreibnaht `IRwiVerhaeltnisse.KnotenSichernAsync` (`PUT /api/v1/rwi` mit
`quelle` + `schluessel`), Nachhol-Tabelle `rwi_knoten_nachhol`, die drei Verhältnisse `verfasser`,
`standort_von` und `thema` samt Widerruf, Prüfungen und Doku. **Keine Oberfläche, keine Änderung am
RWI-Projekt, kein Inhalt verlässt mys.** Einzelheiten in `AUFTRAG.md` (Kennung MYS-13-02A).

## Ergebnis

Umgesetzt. `dotnet build Mys.slnx`: **0 Warnungen, 0 Fehler**. Voller Lauf gegen eine frische eigene
Prüfdatenbank (`mys_test_1302a_3`, Port 5435, Passwort per `ALTER USER` aus `~/.mys-db-pw`, kein
`DROP DATABASE`): **562 gesamt, 562 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (11m 36s).
Vorher 554; +8 neue Prüfungen in `TreffpunkteRwiTests`.

Aufräum-Blöcke: **58 Dateien vorher, 58 Dateien nachher** (alle 58 bestehenden Testdateien mit
`DROP TABLE IF EXISTS` haben je eine Zeile `rwi_knoten_nachhol` mehr; die neue Testdatei
`TreffpunkteRwiTests.cs` bringt einen eigenen Block mit, der Test prüft die 58 bestehenden und dass
jede Datei mit DROP `rwi_knoten_nachhol` enthält). `db/mys-schema.sql` ist zweimal einspielbar
(Prüffall 7).

`src/Mys.Web/wwwroot/**` und `~/webprojects/rwi` sind unberührt; `uistructure.md` unberührt.

## Belegzeilen

- `KnotenKennung`: `src/Mys.Core/Rwi/KnotenKennung.cs:9` (Klasse), `:14` `Konto`, `:18` `Ort`, `:22` `Thema`; gemeinsame Rechnung `src/Mys.Core/Rwi/Uuid5.cs:12`.
- `VerhaeltnisKennung`: `src/Mys.Core/Rwi/VerhaeltnisKennung.cs:16` `Kommentar` (unverändert), `:20` `Verfasser`, `:24` `Standort`, `:28` `Thema`.
- `KnotenSichernAsync`: `src/Mys.Core/Rwi/IRwiVerhaeltnisse.cs:53` (Naht), `src/Mys.Web/Rwi/HttpRwiVerhaeltnisse.cs:25` (HTTP, `PUT api/v1/rwi`, Statuszuordnung).
- Neue Tabelle: `db/mys-schema.sql:759` (Kommentar WP-13-02A), `:764` `CREATE TABLE IF NOT EXISTS rwi_knoten_nachhol`, `:777` `ux_rwi_knoten_nachhol_offen`; Repository `src/Mys.Data/RwiKnotenNachholRepository.cs:24`.
- Haken in `VeroeffentlichenAsync`: `src/Mys.Data/BeitragAblaeufe.cs:366` (`EinreihenBeitragAsync` für jeden veröffentlichten Beitrag), Widerruf/Löschen `:429` und `:478`; Ablauf `src/Mys.Data/RwiVerhaeltnisAblaeufe.cs:98` (`EinreihenBeitragAsync`), `:195` (`EinreihenBeitragWiderrufAsync`), `:275` (Knoten vor Verhältnis in `NachholenAsync`); `HashtagsLesenAsync` `src/Mys.Data/BeitragRepository.cs:378`.

## Geänderte Dateien (je drei Sätze)

- `src/Mys.Core/Rwi/Uuid5.cs` (neu): zieht die UUIDv5-Rechnung an eine Stelle. Wird von `VerhaeltnisKennung` und `KnotenKennung` gemeinsam genutzt. Keine öffentliche Fläche.
- `src/Mys.Core/Rwi/KnotenKennung.cs` (neu): `Konto`, `Ort`, `Thema` als UUIDv5 über `Kennung.Namensraum` mit `anwendung:mys|…`. Schlüssel wie in § 59.5. Keine Inhalte.
- `src/Mys.Core/Rwi/VerhaeltnisKennung.cs`: nutzt `Uuid5`; `Kommentar` liefert unverändert denselben Wert (fester Vektor im Prüffall). Neu `Verfasser`, `Standort`, `Thema`. Feste Rechnung nach Z4.
- `src/Mys.Core/Rwi/IRwiVerhaeltnisse.cs`: neues `record RwiKnoten` und `KnotenSichernAsync`. Nur Kennung, Quelle, Schlüssel, Sichtbarkeit. Keine Inhalte.
- `src/Mys.Web/Rwi/HttpRwiVerhaeltnisse.cs`: `KnotenSichernAsync` sendet `PUT api/v1/rwi` mit `quelle`, `schluessel`, `sichtbarkeit`. Status `201`/`200`/`400`/`401`/`409`/`404`/sonst wie beauftragt. Kopfzeile `X-Rwi-Schluessel` wie bisher, Schlüssel wird nie ausgegeben.
- `db/mys-schema.sql`: Tabelle `rwi_knoten_nachhol` samt eindeutigem Teilindex `ux_rwi_knoten_nachhol_offen`. Durchgehend `IF NOT EXISTS`. Abschnitt mit Kommentar „WP-13-02A".
- `src/Mys.Data/RwiKnotenNachholRepository.cs` (neu): `EintragenAsync`, `OffeneLesenAsync`, `VersuchenAsync`. Muster wie `RwiNachholRepository`. Kein neuer Endpunkt.
- `src/Mys.Data/RwiVerhaeltnisAblaeufe.cs`: `EinreihenBeitragAsync` (Knoten zuerst, dann `verfasser`, `standort_von`, `thema`), `EinreihenBeitragWiderrufAsync` (je Verhältnis `ab`, Knoten bleiben), `NachholenAsync` sichert zuerst offene Knotenzeilen. Konstruktor um optionales `RwiKnotenNachholRepository` erweitert. Bestehende Kommentarwege unverändert.
- `src/Mys.Data/BeitragRepository.cs`: neue Methode `HashtagsLesenAsync` (liest `beitrag_hashtag` → `hashtag.tag`, aufsteigend). `LesenAsync` bleibt `SELECT *`. Text wird nicht neu ausgewertet.
- `src/Mys.Data/BeitragAblaeufe.cs`: Haken in `VeroeffentlichenAsync` für jeden veröffentlichten Beitrag (neben dem Antwort-Zweig). Widerruf/Löschen tragen die Verhältnisse aus; beim Löschen mit dem vorher gelesenen Beitrag, weil `verfasser_konto_id` danach leer ist. Ausfälle bleiben nach außen erfolgreich.
- `src/Mys.Data/DependencyInjection.cs`: registriert `RwiKnotenNachholRepository` und übergibt es an `RwiVerhaeltnisAblaeufe`. Sonst unverändert. Keine neue Naht.
- `tests/Mys.Tests/RwiVerhaeltnisTests.cs`: `TestRwiVerhaeltnisse` um `KnotenSichernAsync` ergänzt (nicht umgebaut). Bestehende Prüfungen unverändert. Kommentarprüfungen bleiben grün.
- `tests/Mys.Tests/TreffpunkteRwiTests.cs` (neu): 8 Prüfungen (Kennungen mit festen UUIDv5-Werten, Veröffentlichen mit zwei Hashtags, ohne Hashtag, Löschen, Ausfall/Nachholen/Doppelaufruf, Rumpf von `KnotenSichernAsync`, Statuszuordnung, Aufräum-Blöcke und Schema zweimal). Muster `RwiVerhaeltnisTests.cs`. Keine Oberfläche.
- 58 bestehende Testdateien unter `tests/Mys.Tests/*.cs`: je eine Zeile `rwi_knoten_nachhol` im `DROP TABLE IF EXISTS`-Block ergänzt. Sonst keine Änderung. Zählung 58 vorher, 58 nachher.
- `datastructure.md`: § 59.5 auf „Gebaut mit `MYS-13-02A`" gezogen (Kennungsschema, drei Verhältnisse mit Träger/Mitglied/Rolle, Sichtbarkeiten, Tabelle `rwi_knoten_nachhol`). Fassungszeile 0.27. Sonst unverändert.
- `docs/01-mys-schnittstelle.md`: § 10 um `PUT /api/v1/rwi` (`quelle` + `schluessel`, `401` ohne Dienstschlüssel) und die drei Verhältniswege ergänzt. Fassungszeile 0.41. Geltungsbereich nachgezogen.
- `README.md`: § 1.8 und § 7.3 Paketliste um `13-02A` (gebaut) ergänzt; WP-Tabelle Verweis „§ 53" auf „§ 59" richtiggestellt. Fassungszeile 0.32, Änderungsprotokoll 0.32. Sonst unverändert.

## Entscheidungen `[ENT]`

- **Konstruktor `RwiVerhaeltnisAblaeufe`:** dritter Parameter `RwiKnotenNachholRepository?` ist optional (Vorgabe `null`), damit die bestehenden Kommentarprüfungen ohne Umbau grün bleiben; in der Verdrahtung (`DependencyInjection`) ist er immer gesetzt. Ohne Knoten-Liste wird weder eingereiht noch ausgetragen (konsistent), damit kein Verhältnis ohne seinen Knoten entsteht.
- **Aufräum-Blöcke:** Die neue Testdatei `TreffpunkteRwiTests.cs` hat einen eigenen `DROP`-Block mit `rwi_knoten_nachhol`; damit sind es 59 Dateien mit DROP (58 bestehende + neue). Der Prüffall belegt die 58 bestehenden und dass jede Datei mit DROP `rwi_knoten_nachhol` enthält.
- **Löschweg:** `LoeschenAsync` leert `verfasser_konto_id`; deshalb werden die `ab`-Zeilen mit dem vorher gelesenen Beitrag eingereiht. `WiderrufenAsync` reiht nur ein, wenn `verfasser_konto_id` noch vorhanden ist; der Unique-Index verhindert Doppel.
- **XML-Kommentare:** spitze Klammern in `<c>`-Kommentaren durch Platzhalter (`ID`, `TAG`, `SCHLUESSEL`, `ART`, `BEZUG`) ersetzt, damit 0 Warnungen.

## Blockierende Frage

keine
