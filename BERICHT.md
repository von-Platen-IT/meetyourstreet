# Rückmeldung von Zoo Code

Kennung: MYS-13-07
Status: FERTIG

## Auftrag

WP-13-07: Kontaktliste (ein Klick → Chat) aus angenommenen Kontaktanfragen, Sperre wirkt auf die Liste,
RWI-Verhältnisse `kontakt`, `blockiert`, `chat_teilnehmer`, `chat_zu` (Nachrichteninhalte nie im RWI).

## Ergebnis

**Teil A · Daten:** Keine neue Tabelle, keine neue Spalte. In `db/mys-schema.sql` beim `kontaktanfrage`-Abschnitt der Teilindex `ix_kontaktanfrage_angenommen` auf `(von_konto_id, an_konto_id) WHERE zustand = 'angenommen'`. Die Kontaktliste ist eine `UNION ALL`-Abfrage über angenommene Anfragen in beiden Richtungen (`KontaktanfrageRepository.KontakteAsync`) mit Gegenüber, Anzeigename, Ort, vorhandenem Einzelgespräch (`zustand <> 'geloescht'`), eigener Sperre und Sperre der Gegenseite; Sortierung `anzeigename`, `konto_id`; `limit` Standard 100, höchstens 200, `hatMehr` über `limit + 1`.

**Teil B · Dienst und Endpunkte:** `GET /api/mys/v1/kontakte` (Sitzung, sonst 401; Antwort `{"kontakte":[{kontoId, anzeigename, ort, gespraechId, schreibbar, gesperrtVonGegenueber}], hatMehr}`; `schreibbar = false` bei aktiver Sperre in irgendeiner Richtung, Kontakt bleibt sichtbar). `POST /api/mys/v1/kontakte/{kontoId}/gespraech` sucht die angenommene Anfrage, liefert das vorhandene Einzelgespräch oder legt es samt beiden Teilnehmern an (idempotent über `ux_gespraech_kontaktanfrage`); `200` mit `{"gespraechId"}`, kein Kontakt `404`, aktive Sperre `403`, ohne Sitzung `401`. Kein neuer Kontaktweg; Sperren/Aufheben über die vorhandenen Endpunkte, die Sperre wirkt auf `schreibbar` und auf das Öffnen des Gesprächs.

**Teil C · RWI:** Neue Kennungen `KnotenKennung.Gespraech` sowie `VerhaeltnisKennung.Kontakt` (sortierter Schlüssel, symmetrisch), `Blockiert`, `ChatTeilnehmer`, `ChatZu`. Neue Methoden in `RwiVerhaeltnisAblaeufe` (Einreihen und Widerruf, Knoten `mys|gespraech:<id>` geschlossen, alles über `NachholenAsync`/`rwi_knoten_nachhol`, Ausfall unschädlich). `kontakt` beim Annehmen (beide Konten als Mitglieder, Träger = Konto der kleineren Kennung), Widerruf beim Beenden; `blockiert` bei `POST /sperren`, Widerruf bei `DELETE /sperren/{id}`; `chat_teilnehmer` beim Einzelgespräch (beide Konten) und beim Gruppenraum (Leitung beim Gründen, Mitglied beim Beitreten), Widerruf bei Austritt und Beenden; `chat_zu` nur mit `bezug_beitrag_id` (Mitglied = RWI-Kennung des Bezugsbeitrags). `chat_nachricht` bleibt ungenutzt. Bestehende Verhältnisse unverändert, kein Bestandsnachzug.

**Teil D · Oberfläche:** Neue Seite `kontakte.html`/`kontakte.js` (Liste mit Anzeigename, Ort, Knopf „Schreiben", Zustand „Schreiben nicht möglich", leerer Zustand „Noch keine Kontakte — aus einer angenommenen Kontaktanfrage wird ein Kontakt", „Mehr laden"). Eintrag „Kontakte" in der Bereichsleiste (`index.html`), auf `person.html` Knopf „Schreiben" bei bestehendem Kontakt bzw. „Kontaktanfrage" sonst, `kontaktanfragen.js` wechselt nach dem Annehmen auf `kontakte.html`. `sw.js`: `FASSUNG` auf `v31`, `kontakte.html`/`kontakte.js` in der Positivliste.

**Teil E · Prüfungen:** Neu `tests/Mys.Tests/KontaktlisteTests.cs` (4 Tests: leere Liste/401, genau ein Kontakt in beiden Richtungen ohne offene/abgelehnte/zurückgezogene, idempotentes Öffnen und 404, Sperre → `schreibbar=false` und 403) und `tests/Mys.Tests/KontaktRwiTests.cs` (6 Tests: symmetrische Kennungen, `kontakt` + `chat_teilnehmer`, `chat_zu` nur mit Bezug, `blockiert`/Widerruf, Gruppenraum-Leitung/Mitglied/Austritt, RWI-Ausfall mit Nachholen). Bestehende Prüfungen an die neue Fassung angepasst (sw.js `v31`, Positivliste `kontakte.html`, Aufräum-Zahl 60 → 62, RWI-Feldprüfungen erlauben `RwiVerhaeltnisAblaeufe`). `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler. Voller `dotnet test --solution Mys.slnx -c Release` gegen frische eigene Prüfdatenbank `mys_test_k1307_voll3` (Port 5435, Passwort per `ALTER USER` aus `~/.mys-db-pw`, kein `DROP DATABASE`): **599 gesamt, 0 fehlgeschlagen, 0 übersprungen** (14m 14s). `git -C ~/webprojects/rwi status --short` leer.

**Teil F · Doku:** `datastructure.md` § 60 „Kontaktliste und Sperre im RWI" (Fassung 0.31), `uistructure.md` A17 in der Übersicht und § 24 (Fassung 0.52), `docs/01-mys-schnittstelle.md` (Fassung 0.46) mit den zwei Endpunkten und den vier RWI-Verhältnissen samt Verweis auf RWI-Vertrag 2.5, `README.md` (Fassung 0.37) mit Neuerungen-Zeile und Verhältnisliste in § 1.7. `docs/entscheidungen.md` enthielt E-MYS-195 bereits wörtlich; `[ENT]` ist in den Unterlagen gesetzt.

## Geänderte Dateien

- `db/mys-schema.sql`
- `src/Mys.Core/Rwi/KnotenKennung.cs`, `src/Mys.Core/Rwi/VerhaeltnisKennung.cs`
- `src/Mys.Data/RwiVerhaeltnisAblaeufe.cs`, `src/Mys.Data/KontaktanfrageRepository.cs`, `src/Mys.Data/PrivatAblaeufe.cs`, `src/Mys.Data/MeldeAblaeufe.cs`, `src/Mys.Data/InitiativeAblaeufe.cs`, `src/Mys.Data/GespraechRepository.cs`
- `src/Mys.Web/KontaktEndpunkte.cs`, `src/Mys.Web/MeldeEndpunkte.cs`, `src/Mys.Web/InitiativeEndpunkte.cs`
- `src/Mys.Web/wwwroot/kontakte.html`, `src/Mys.Web/wwwroot/kontakte.js`, `src/Mys.Web/wwwroot/index.html`, `src/Mys.Web/wwwroot/person.html`, `src/Mys.Web/wwwroot/person.js`, `src/Mys.Web/wwwroot/kontaktanfragen.js`, `src/Mys.Web/wwwroot/sw.js`
- `tests/Mys.Tests/KontaktlisteTests.cs`, `tests/Mys.Tests/KontaktRwiTests.cs`, `tests/Mys.Tests/PwaOfflineTests.cs`, `tests/Mys.Tests/TreffpunkteRwiTests.cs`, `tests/Mys.Tests/VerlaufOberflaecheTests.cs`, `tests/Mys.Tests/OberflaecheTests.cs`, `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`, `tests/Mys.Tests/MeldeTests.cs`, `tests/Mys.Tests/InitiativeTests.cs`, `tests/Mys.Tests/PrivatTests.cs`
- `datastructure.md`, `uistructure.md`, `docs/01-mys-schnittstelle.md`, `README.md`

## Belegzeilen

- `db/mys-schema.sql`: `ix_kontaktanfrage_angenommen`
- `src/Mys.Web/KontaktEndpunkte.cs`: `MapGet("/kontakte"`, `MapPost("/kontakte/{kontoId:guid}/gespraech"`
- `src/Mys.Data/RwiVerhaeltnisAblaeufe.cs`: `EinreihenKontaktAsync`, `EinreihenBlockiertAsync`, `EinreihenChatTeilnehmerAsync`, `EinreihenChatZuAsync`
- `src/Mys.Data/KontaktanfrageRepository.cs`: `KontakteAsync`, `AngenommeneZwischenAsync`
- `src/Mys.Data/PrivatAblaeufe.cs`: `GespraechOeffnenAsync`
- `src/Mys.Web/wwwroot/sw.js`: `var FASSUNG = 'v31';`

## [ENT] Entscheidungen

- **Knopf auf `person.html`:** `person.html` hatte keinen Kontaktanfrage-Knopf. Der Auftrag beschreibt ihn als vorhanden; ich habe den Knopf dort neu eingefügt („Kontaktanfrage" ohne Kontakt, „Schreiben" bei bestehendem Kontakt, „Schreiben nicht möglich" bei Sperre) und die Kontaktliste dafür mit `limit=200` abgefragt.
- **`chat_zu`-Mitglied:** `KnotenKennung.Beitrag` existierte nicht; als öffentlicher Beitragsknoten dient die RWI-Kennung des Bezugsbeitrags (`beitrag.rwi_kennung`). Fehlt sie, wird kein `chat_zu` eingereiht.
- **`kontakt`-Mitglieder:** Träger = Konto der kleineren Kennung, beide Konten als Mitglieder (Auftrag C.1 nennt Träger A/Mitglied B, Prüfung E.2 „beide Konten als Mitglieder"); Widerruf trägt beide aus.
- **Ablehnen/Zurückziehen:** kein Widerruf eingereiht, weil aus `offen` nie ein `kontakt`-Verhältnis entstand („falls vorher eingetragen").
- **Aufräum-Blöcke:** `grep -l` zählt jetzt 63 statt 61, weil die zwei neuen Prüfdateien denselben Aufräum-Block tragen; keine neue Tabelle. `TreffpunkteRwiTests` erwartet daher 62 statt 60 bestehende Dateien.
- **Bestehende RWI-Feldprüfungen:** `MeldeTests`, `InitiativeTests`, `PrivatTests` erlauben jetzt genau `RwiVerhaeltnisAblaeufe` als RWI-Feld (kein direkter `IRwiZugriff`/`IRwiVerhaeltnisse`), weil Sperre, Gruppenraum und Kontakt nun Verhältnisse einreihen.

## Fehlende Nachweise

Keine.
