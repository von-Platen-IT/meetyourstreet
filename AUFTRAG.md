# Auftrag an Zoo Code

Kennung: MYS-13-07
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-07 · Kontaktliste (ein Klick → Chat), Sperre im RWI

Rolle: **Code (Dienst, Oberfläche, Prüfungen, Doku).** Keine Änderung an `~/webprojects/rwi`
(Arten 17, 18, 19, 22, 23 stehen im Katalog 2.5, Migration `005_interne_knoten_oeffentlich.sql`).
**Keine neue Tabelle und keine neue Spalte** — dieses Paket fügt nur einen Index hinzu. Kein neues
NuGet-Paket, keine Bibliothek, keine KI, keine Karten, kein Push-Versand.
Keine Rückfrage an den Betreiber; wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht
als `[ENT]` mit Begründung nennen.
Grundlage: `datastructure.md` § 37/§ 38/§ 43, `uistructure.md` A17 (neu), E-MYS-178, E-MYS-195,
Bernds Papier „Sichtbarkeit der Beiträge“ (Abschnitt „Kontaktliste“).

**Ausgangslage (belegt, nicht neu zu bauen):** `kontaktanfrage` (mit `zustand`), `gespraech`
(`art = 'einzel'` nur mit `kontaktanfrage_id`), `gespraech_teilnehmer`, `sperre` stehen in
`db/mys-schema.sql`; `PrivatAblaeufe.AnnehmenAsync` legt beim Annehmen das Einzelgespräch samt beiden
Teilnehmern an; `KontaktEndpunkte.cs` bietet `POST/GET /kontaktanfragen`, `…/annehmen|ablehnen|zurueckziehen`,
`GET /gespraeche`, `POST /gespraeche/{id}/nachrichten|gelesen|beenden`, `DELETE /nachrichten/{id}`;
`MeldeEndpunkte.cs` bietet `POST/GET /sperren` und `DELETE /sperren/{id}`.
`KnotenKennung.Konto`/`Beitrag`/`Gruppe`, `VerhaeltnisKennung.MitgliedVon` und
`RwiVerhaeltnisAblaeufe.NachholenAsync` mit `rwi_knoten_nachhol` sind vorhanden.
**Es fehlt:** es gibt kein `GET /kontakte`, keine Seite `kontakte.html` und **keine RWI-Ausgabe** für
Kontakt, Sperre oder Gesprächsteilnehmer (`grep -rn "kontakt\|blockiert\|chat_teilnehmer"
src/Mys.Data/RwiVerhaeltnisAblaeufe.cs src/Mys.Data/*Ablaeufe.cs` → nichts).

## Teil A · Daten

1. **Ein Kontakt ist eine beidseitig angenommene Kontaktanfrage** (`kontaktanfrage.zustand = 'angenommen'`).
   Keine eigene Tabelle, keine Spalte `kontakt`.
2. In `db/mys-schema.sql` beim `kontaktanfrage`-Abschnitt ergänzen:
   `CREATE INDEX IF NOT EXISTS ix_kontaktanfrage_angenommen ON kontaktanfrage (von_konto_id, an_konto_id) WHERE zustand = 'angenommen';`
3. Abfrage im Repository: beide Richtungen als `UNION ALL`, je Zeile `konto_id` des Gegenübers,
   `anzeigename`, `ort_name` (über `konto.ort_id`/`ort`), `gespraech_id` (`LEFT JOIN gespraech` auf
   `kontaktanfrage_id`, `zustand <> 'geloescht'`), `gesperrt` (aktive `sperre` des Lesers gegen den
   Gegenüber) und `gesperrt_von_gegenueber`. Sortierung `anzeigename`, `konto_id` als Schlüssel;
   `limit` (Standard 100, höchstens 200) und `hatMehr` wie bei den übrigen Listen.

## Teil B · Dienst und Endpunkte

1. `GET /api/mys/v1/kontakte` (angemeldet, sonst 401): Liste nach A3, Antwort
   `{"kontakte":[{"kontoId","anzeigename","ort","gespraechId","schreibbar","gesperrtVonGegenueber"}],"hatMehr":…}`.
   `schreibbar` ist `false`, wenn eine Sperre in irgendeiner Richtung aktiv ist. Kontakte bleiben in der
   Liste sichtbar, auch wenn gesperrt — mit klarem Zustand statt stillem Verschwinden.
2. `POST /api/mys/v1/kontakte/{kontoId:guid}/gespraech`: sucht die angenommene Kontaktanfrage zwischen
   beiden Konten und gibt das vorhandene Einzelgespräch zurück; fehlt es, wird es über
   `GespraechRepository.AnlegenAsync` + beide Teilnehmer angelegt (idempotent dank
   `ux_gespraech_kontaktanfrage`, zweiter Aufruf liefert dieselbe `gespraechId`). Antwort `200` mit
   `{"gespraechId":…}`. Kein angenommener Kontakt → `404`; aktive Sperre in irgendeiner Richtung → `403`
   mit Hinweis; Gast/fehlende Sitzung → `401`.
3. Ein Kontakt entsteht **nur** über eine angenommene Anfrage — kein neuer Weg „Kontakt hinzufügen“,
   keine stille Kontaktanlage beim Öffnen eines Beitrags.
4. Sperren/Aufheben über die vorhandenen Endpunkte; die Sperre wirkt zusätzlich auf die Kontaktliste
   (`schreibbar`) und auf das Senden im Gespräch (`403`, bestehendes Verhalten prüfen und belegen).

## Teil C · RWI (nur Beziehungen, nie Inhalte)

Alle Eintragungen über `RwiVerhaeltnisAblaeufe` und die Nachhol-Liste `rwi_knoten_nachhol`
(`NachholenAsync`); der RWI-Ausfall darf die lokale Handlung nie scheitern lassen (bestehendes Muster).
Kennungen als UUIDv5 über `Kennung.Namensraum` mit `anwendung:mys|verhaeltnis:<art>:<schlüssel>`
(E-MYS-195).

1. **`kontakt`** (Katalog-Art 22, symmetrisch): Träger = `KnotenKennung.Konto(A)`, Mitglied =
   `KnotenKennung.Konto(B)`; Schlüssel sortiert (`<kleinere konto-id>:<groessere konto-id>`), damit die
   Kennung unabhängig von der Richtung gleich ist. Eintragen beim Annehmen, widerrufen bei
   `zustand = 'beendet'` oder `'zurueckgezogen'`/`'abgelehnt'` (falls vorher eingetragen).
2. **`blockiert`** (Art 23): Träger = sperrendes Konto, Mitglied = gesperrtes Konto; eintragen bei
   `POST /sperren`, widerrufen bei `DELETE /sperren/{id}`.
3. **`chat_teilnehmer`** (Art 17): Träger = Gesprächsknoten `mys|gespraech:<id>`, Mitglied = Konto-Knoten
   je Teilnehmer. Eintragen beim Anlegen eines Einzelgesprächs (beide Konten) und beim Anlegen eines
   Gruppenraums (Leitung + Mitglieder, soweit beim Anlegen bekannt), widerrufen beim Austritt
   (`gespraech_teilnehmer.ausgetreten_am`) und beim Beenden des Gesprächs.
4. **`chat_zu`** (Art 19): nur wenn das Einzelgespräch über eine Kontaktanfrage mit `bezug_beitrag_id`
   entstanden ist — Träger = Gesprächsknoten, Mitglied = öffentlicher Beitragsknoten; ohne Bezug kein
   Verhältnis.
5. **`chat_nachricht`** (Art 18) wird **nicht** verwendet: Nachrichten sind Inhalte, Inhalte bleiben in
   mys (E-MYS-178/195).
6. Bestehende Verhältnisse (`kommentar`, `mitglied_von`, `verfasser`, `thema`, `standort_von`) nicht
   umbauen. Der **Bestandsnachzug** vorhandener Kontakte/Sperren/Gespräche ist **nicht** Teil dieses
   Pakets (kommt mit `MYS-13-08`).

## Teil D · Oberfläche

1. Neue Seite `kontakte.html` + `kontakte.js`: Liste der Kontakte mit Anzeigename, Ort und Knopf
   „Schreiben“ (öffnet `POST …/gespraech` und wechselt nach `gespraeche.html`), Zustand bei Sperre
   („Schreiben nicht möglich“), leerer Zustand „Noch keine Kontakte — aus einer angenommenen
   Kontaktanfrage wird ein Kontakt“. Nur bestehende Wörter: Kontakt, Unterhaltung, Sperre.
2. Einstieg: Eintrag „Kontakte“ in der Bereichsleiste (Muster von `gruppen.html`), auf `person.html`
   heißt der Knopf bei bestehendem Kontakt „Schreiben“ statt „Kontaktanfrage“; die Kontaktanfrage-Seite
   verlinkt nach dem Annehmen auf die Kontaktliste.
3. `sw.js`: `FASSUNG` erhöhen, `kontakte.html`/`kontakte.js` in die Positivliste (Ablage liefert
   cache-first — ohne Fassungserhöhung erreicht die Seite den Nutzer nie).
4. Alle sichtbaren Texte auf Deutsch, keine neuen Fachwörter, `prefers-color-scheme` und Kontrast wie
   die übrigen Seiten.

## Teil E · Prüfungen

1. Neu `tests/Mys.Tests/KontaktlisteTests.cs` (Muster `KontaktEndpunktTests.cs`): leere Liste; eine
   angenommene Anfrage ergibt genau einen Kontakt (beide Richtungen geprüft); offene, abgelehnte und
   zurueckgezogene Anfragen erscheinen nicht; `POST /kontakte/{id}/gespraech` legt an und ist beim
   zweiten Aufruf idempotent; Nicht-Kontakt → `404`; gesperrt → `403` und `schreibbar=false`;
   ohne Sitzung → `401`.
2. Neu `tests/Mys.Tests/KontaktRwiTests.cs` (Muster `RwiVerhaeltnisTests.cs`/`TreffpunkteRwiTests.cs`):
   Annehmen erzeugt das `kontakt`-Verhältnis mit beiden Konten als Mitgliedern und symmetrischer Art;
   Sperren erzeugt `blockiert`, Aufheben widerruft es; ein Einzelgespräch erzeugt `chat_teilnehmer` für
   beide Konten, ein Gruppenraum für Leitung und Mitglieder; `chat_zu` nur mit `bezug_beitrag_id`;
   RWI-Ausfall → die lokale Annahme bleibt gültig und der Eintrag steht in `rwi_knoten_nachhol`.
3. **Keine neue Tabelle** → die Aufräum-Blöcke bleiben unverändert. Vorher und nachher gleich:
   `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` (derzeit **61**). Wird
   entgegen diesem Auftrag doch eine Tabelle angelegt, muss sie in **jeder** der 61 Dateien stehen.
4. `dotnet build Mys.slnx -c Release` ohne Warnungen/Fehler, dann voller
   `dotnet test --solution Mys.slnx -c Release` gegen eine **frische eigene** Prüfdatenbank
   (Port 5435, Passwort per `ALTER USER` aus `~/.mys-db-pw`, kein `DROP DATABASE`); Zahl im Bericht
   nennen (Ausgangswert **589**).
5. `git -C ~/webprojects/rwi status --short` muss leer bleiben.

## Teil F · Doku

- `datastructure.md`: neuer Abschnitt **§ 60 „Kontaktliste und Sperre im RWI“** — Kontakt = angenommene
  Kontaktanfrage, Index, Endpunkte, RWI-Verhältnisse `kontakt`/`blockiert`/`chat_teilnehmer`/`chat_zu`,
  ausdrücklich: `chat_nachricht` bleibt ungenutzt, Bestandsnachzug folgt mit `MYS-13-08`.
- `uistructure.md`: **A17 Kontaktliste** in der Übersichtstabelle und als Abschnitt **§ 24**,
  Änderungsprotokoll fortschreiben.
- `docs/01-mys-schnittstelle.md`: die zwei neuen Endpunkte und die vier RWI-Verhältnisse, mit Verweis
  auf den RWI-Vertrag 2.5 (Arten 17, 19, 22, 23).
- `README.md`: ein Satz in der Neuerungen-Zeile und in § 1.7 die Verhältnisliste um `kontakt`,
  `blockiert`, `chat_teilnehmer`, `chat_zu` ergänzen.
- `docs/entscheidungen.md`: den Eintrag **E-MYS-195** aus diesem Auftrag wörtlich übernehmen (unten
  steht er) und in den Unterlagen `[ENT]` setzen.

## E-MYS-195 (Wortlaut für `docs/entscheidungen.md`)

- **Frage:** Wie entsteht die Kontaktliste, und welche privaten Beziehungen gehen als RWI-Verhältnis hinaus?
- **Wahl:** (1) Keine eigene Tabelle: ein Kontakt ist eine **beidseitig angenommene Kontaktanfrage**.
  (2) `GET /kontakte` und ein idempotentes `POST /kontakte/{kontoId}/gespraech` bedienen die Liste;
  Kontakte entstehen nur über eine Annahme. (3) Als RWI-Verhältnisse gehen `kontakt` (symmetrisch,
  Schlüssel sortiert), `blockiert`, `chat_teilnehmer` und `chat_zu` hinaus; **`chat_nachricht` bleibt
  ungenutzt**, weil Nachrichten Inhalte sind. (4) Bestandsnachzug folgt mit `MYS-13-08`.
- **Begründung:** Eine zweite Kontakt-Wahrheit neben `kontaktanfrage` würde doppelt gepflegt und könnte
  auseinanderlaufen; die angenommene Anfrage ist bereits die belegte Zustimmung beider Seiten. Der
  sortierte Schlüssel macht die symmetrische Kennung von der Reihenfolge unabhängig. Verhältnisse ohne
  Inhalte halten E-MYS-178 ein.
- **Verworfen:** eigene Tabelle `kontakt` (zweite Wahrheit, Abgleich nötig); Kontaktanlage beim Öffnen
  eines Beitrags (Zustimmung fehlt); `chat_nachricht` als Verhältnis (Inhalt im RWI, Widerspruch zu
  E-MYS-178); Bestandsnachzug schon hier (vermischt sich mit dem Radius-/Nachzug-Paket `13-08`).
