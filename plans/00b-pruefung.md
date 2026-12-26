# WP-00b · Prüfbericht Teil 1 (Ortskatalog)

Stand 0.8 · 21.12.2026 · Grundlage: `README.md` §§ 4, 5.1, 5.2, 7.2, 8, 11; `AGENTS.md` V0; `VORAB-PLAN.md` WP-00b. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

## Nachbesserungen zu Fassung 0.8

| Nr. | Auftrag | Umsetzung | Ergebnis |
|---|---|---|---|
| N1 | Grundsatz P4 an E29 anpassen | `README.md` § 2 P4: „Erst sichern, dann indexieren, dann veröffentlichen.“ Prüffrage auf Abbruch und Dublette umgestellt. | erledigt |
| N2 | Einstiegsauftrag in `VORAB-PLAN.md` aktualisieren | Einstiegsauftrag auf WP-00b und den ersten Teil der `datastructure.md` umgestellt. | erledigt |
| N3 | ZM2: Unsichtbarkeit durch mys, keine RWI-Garantie | `README.md` ZM2 und § 3.5: Unsichtbarkeit noch nicht veröffentlichter Beiträge gewährleistet mys; der RWI wird nicht als Garant vorausgesetzt. Prüffall ergänzt. | erledigt |

## WP-00b Teil 1: Ortskatalog und geografische Zuordnung

Angelegt: `datastructure.md` (Fassung 0.8), ausschließlich erster Teil. Enthalten sind die Tabellen `ort`, `ort_plz`, `ort_nachbar` mit je einer Spaltenzeile, Schlüssel, Gültigkeit, Löschfolgen, Suchwegen, Indizierung, Importregeln, stabiler Sortierung, Beispielen/Gegenbeispielen und offenen Punkten.

**Bewertung der Anforderungen:**

| Anforderung | Umsetzung | Bewertung |
|---|---|---|
| GeoNames als Datenquelle | `quelle`, `quell_fassung`, `quell_schluessel`, CC BY 4.0, mitgelieferte Datei, eigenes Werkzeug | erfüllt |
| weltweite Erweiterbarkeit | `land` ISO 3166-1 alpha-2, `plz` Text, `geonames_id` optional, neue Länder ohne Schemaänderung | erfüllt |
| Länder mit und ohne PLZ | `ort_plz` optional; Ort ohne PLZ bleibt über Name/Land und geonames-Kennung auffindbar | erfüllt |
| mehrere Orte je PLZ | `ort_plz` ohne Unique auf `(land, plz)`; Fachregel gemeinsame Pinnwand | erfüllt |
| mehrere PLZ je Ort | `ort_plz` erlaubt mehrere Zeilen je `ort_id` | erfüllt |
| stabile, domainunabhängige Kennungen | `ort_id` UUIDv7, einmalig erzeugt, nicht aus Heimatadresse; bleibt bei Namensänderung, Quellenwechsel und Umzugslauf unverändert | erfüllt (ORT-01 entschieden) |
| geografische Nachbarschaft und Umkreissuche | `anker_lat/lon`, `raster_zelle`, `umkreis_km`, `ort_nachbar`; geografisch begrenzt | erfüllt, Zellgröße/Schwellenwert offen (ORT-05) |
| effiziente Indizierung | Suchindex-Tabelle je Suchweg; vorberechnete `ort_nachbar` und Rasterzelle | erfüllt |
| wiederholbarer Import ohne Duplikate | Idempotenz über `quell_schluessel`; `ort_nachbar` je Lauf ersetzt | erfüllt |
| Aktualisierung ohne Verlust von Benutzerzuordnungen | `konto` verweist auf `ort_id`; Quellenwegfall setzt `gueltig_bis`, löscht nicht | erfüllt, `konto` folgt in Teil 2 |

**Gemeldeter Widerspruch:** README § 5.2 nennt `ort` mit „PLZ“, § 4.4 sagt „Ort ist nicht Postleitzahl“. Aufgelöst durch `ort_plz`; `ort` trägt keine PLZ-Spalte. Die Auflösung ist in `datastructure.md` § 1 dokumentiert.

**Abnahme:** Jede Spalte einzeln beschrieben; je Bereich ein Beispiel und Gegenbeispiel; offene Punkte als ORT-01 bis ORT-08 geführt und mit `[ENT]`/`[OFF]` markiert; kein SQL, keine Migration, keine Programmierung; keine Änderung am RWI.

**Fehlende Nachweise:** Gegenprobe gegen `db/mys-schema.sql` erst in WP-01/WP-02 möglich; echte geonames-Daten nur im vom Auftraggeber belegten Umfang (41849/Wassenberg, Orsbeck/2857049) verwendet; `konto`-Verweis erst in Teil 2; ORT-02, ORT-03, ORT-05, ORT-06, ORT-08 blockieren WP-02.

**Geänderte Pfade:** `README.md`, `VORAB-PLAN.md`, `datastructure.md` (neu), `plans/00b-pruefung.md` (neu).

## Nachbesserung Teil 1 (UUIDv7 und Quellen)

| Nr. | Auftrag | Umsetzung | Ergebnis |
|---|---|---|---|
| B1 | O1: `ort_id` als unveränderliche UUIDv7 | `datastructure.md` § 3: einmalig erzeugte UUIDv7, keine Ableitung aus Name/PLZ/Verwaltung; ORT-01 entschieden. | erledigt |
| B2 | geonames-Kennung als externe Kennung | `ort.geonames_id` eindeutig, sofern vorhanden; ORT-04 entschieden. | erledigt |
| B3 | wiederholbare Importe über stabile Quellenzuordnungen | Tabelle `ort_quelle` mit `(quelle, quell_schluessel)` → `ort_id`; Quellenwechsel ohne Identitätsverlust. | erledigt |
| B4 | beide Quellen `dump` und `zip` zusammenführen | § 7: Kriterien Land, Name/Ortsteil, Verwaltung, Koordinaten; eindeutig automatisch, mehrdeutig offen; keine falsche Zuordnung. | erledigt |
| B5 | Verwaltungshierarchien und Ortsteile | `ort` mit `feature_code`, `admin1`–`admin4`, `hauptort_id`; keine separate Hierarchietabelle. | erledigt |
| B6 | Namens- und Quellenwechsel ohne Identitätsverlust | `ort_id` bleibt; `ort_quelle` erlaubt mehrere Quellen; `geonames_id` bleibt Herkunftsnachweis. | erledigt |
| B7 | Schutz vor unvollständigen Importen | § 9: atomare Übernahme, Prüfsumme, Zeilenzahl, Pflichtfelder, Länderübereinstimmung; kein Teilimport. | erledigt |
| B8 | Nachbarschaft geografisch begrenzen | § 5: Rasterzelle, maximaler Radius, nächste N Orte; keine weltweite Paarberechnung; Grenze offen (ORT-05). | erledigt |
| B9 | Länderübereinstimmung `ort`/`ort_plz` | § 4: Zusicherung `ort_plz.land = ort.land`; Prüffall abweichendes Land. | erledigt |
| B10 | Wiederaktivierung historischer PLZ-Zuordnungen | § 4: Suche auch mit `gueltig_bis`; Reaktivierung ohne neue Zeile; kein automatisches Umhängen. | erledigt |
| B11 | O1–O8 in ORT-01–ORT-08 umbenennen | § 10: ORT-01 bis ORT-08; ORT-01, ORT-04, ORT-07 entschieden, übrige offen. | erledigt |
| B12 | README § 5.2 angleichen | `README.md` § 5.2: `ort`, `ort_plz`, `ort_nachbar`, `ort_quelle`; `ort` ohne PLZ. | erledigt |
| B13 | künstliche durch belegte echte Beispiele ersetzen | § 7 und § 11: 41849 → Wassenberg; Orsbeck → geonames_id 2857049 nur im dump; keine automatische Zuordnung Orsbeck/41849. | erledigt |

**Prüfung:** Suche nach SQL-Syntax in `datastructure.md` ohne Treffer; README § 5.2 enthält `ort_plz` und `ort_quelle`; ORT-01 bis ORT-08 vorhanden; belegte Beispiele enthalten. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

## Nachbesserung Teil 1 (ORT-05 und Befunde) und Teil 2 (Konten)

| Nr. | Auftrag | Umsetzung | Ergebnis |
|---|---|---|---|
| C1 | ORT-05: konfigurierbare Ausgangswerte | Standardradius 8 km, maximaler Suchradius 50 km, vorläufiger Schwellenwert 2 km, maximal 20 angezeigte Nachbarorte, Entfernungen intern in Metern, Rasterverfahren am RWI orientiert; Werte in WP-02 prüfen; Anzeigegrenze schränkt die geografische Suche nicht ein. | erledigt |
| C2 | Befund 1: Verwaltungscodes `NW` vs. `07` | § 7: Vergleich erst nach belegter Vereinheitlichung; ohne Mapping bleibt die Zuordnung offen; ORT-09. | erledigt |
| C3 | Befund 2: mehrere Wassenberg-Objekte | § 3/§ 7: `feature_class` und `feature_code`; nur Siedlungen (`P/PPL` usw.) für die PLZ-Zuordnung; Wassenberg 2813786/6557548/13657485 und Orsbeck 2857049 belegt; ORT-10. | erledigt |
| C4 | Befund 3: fehlender Quellschlüssel | § 6/§ 9: kein automatischer neuer Ort; zuerst bestehende Orte nach fachlichen Regeln prüfen; nur bei eindeutigem Treffer neue `ort_quelle`-Zeile. | erledigt |
| C5 | Befund 4: PLZ-Quelle erzeugt keine doppelten Orte | § 4/§ 9: `zip` legt keine neuen `ort`-Objekte an; ungeklärte Zeilen bleiben offen. | erledigt |
| C6 | Befund 5: keine Deaktivierung unabhängiger Orte | § 9: `gueltig_bis` nur für Orte der importierten Quelle und des importierten Landes. | erledigt |
| C7 | Befund 6: Nachbarorte erst nach Gültigkeitsfeststellung | § 5/§ 9: `ort_nachbar` erst nach Feststellung aller gültigen und ungültigen Orte neu berechnen. | erledigt |
| C8 | Teil 2: Konten, Anmeldung, Sitzungen, Ortszuordnung | `datastructure.md` §§ 13–24: Tabellen `konto`, `konto_bestaetigung`, `sitzung`, `rolle`, `konto_rolle`, `konto_extern`; datensparsame Registrierung, UUIDv7-Kontokennung, änderbarer Anzeigename, ASP.NET-Core-Passwortverfahren, E-Mail-Bestätigung, Passwort-Reset, Wohnortwechsel, mehrere Geräte, gezieltes Abmelden, Sperre/Löschung, Rollen, Fremdeinbau-Naht. | erledigt |
| C9 | README § 5.2 angleichen | `README.md` § 5.2 um `rolle`, `konto_rolle`, `konto_extern` ergänzt; `konto`, `konto_bestaetigung`, `sitzung` präzisiert. | erledigt |

**Prüfung:** Suche nach SQL-Syntax in `datastructure.md` ohne Treffer; ORT-05, ORT-09, ORT-10, KONTO-01–KONTO-06, die belegten Objekte 2813786/6557548/13657485/2857049 und 41849 sowie 2000 m, 50 km, 20 Nachbarorte, `NW`/`07` vorhanden; README § 5.2 enthält die Kontotabellen. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

**Fehlende Nachweise:** Gegenprobe gegen `db/mys-schema.sql` erst in WP-01/WP-02/WP-03; die Ausgangswerte in ORT-05 und das Verwaltungscode-Mapping in ORT-09 sind an echten Daten in WP-02 zu prüfen; `konto`-Verweis auf `ort_id` ist definiert, die Umsetzung folgt in WP-03; offene Punkte ORT-02, ORT-03, ORT-05, ORT-06, ORT-08, ORT-09, ORT-10 und KONTO-01–KONTO-06 blockieren WP-02/WP-03.

**Geänderte Pfade:** `README.md`, `datastructure.md`, `plans/00b-pruefung.md`.

## WP-00b-01 Nachbesserung, WP-00b-02 und WP-00b-03

| Nr. | Auftrag | Umsetzung | Ergebnis |
|---|---|---|---|
| D1 | WP-00b-01: vollständige Verwaltungscode-Zuordnung nur einmal definieren | Vollständiges Deutschland-Mapping nur in `datastructure.md` § 7; § 10 ORT-09 verweist auf § 7; README § 4.4 verweist auf die versionierte Datendatei. | erledigt |
| D2 | WP-00b-02: Importreihenfolge korrigieren | `datastructure.md` § 5 und § 9: erst sämtliche Gültigkeiten und Deaktivierungen abschließen, danach `ort_nachbar` neu berechnen. | erledigt |
| D3 | WP-00b-02: Mehrdeutigkeit | `datastructure.md` § 6, § 9, § 11: bei mehrdeutiger Quellenzuordnung kein neuer Ort automatisch; Quellzeile bleibt offen; neuer Ort nur bei keinem Kandidaten und nicht mehrdeutiger Zuordnung. | erledigt |
| D4 | WP-00b-03: Teil 1 in README und datastructure.md abgleichen | README § 4.4 und § 5.2 mit `datastructure.md` abgeglichen; keine vollständige Zuordnung außerhalb § 7; keine SQL-Syntax. | erledigt |

**Prüfung:** Suche nach `BW=01` in `datastructure.md` ergibt genau eine Fundstelle (§ 7); § 10 ORT-09 verweist auf § 7; Suche nach SQL-Syntax ohne Treffer; Reihenfolge und Mehrdeutigkeit in § 5, § 6, § 9 und § 11 belegt. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

**Fehlende Nachweise:** Gegenprobe gegen `db/mys-schema.sql` erst in WP-01/WP-02; Datendatei und Mapping-Umsetzung in WP-02; offene Punkte ORT-02, ORT-03, ORT-05, ORT-06, ORT-08, ORT-10 und KONTO-01–KONTO-06 blockieren WP-02/WP-03.

**Geänderte Pfade:** `datastructure.md`, `plans/00b-pruefung.md`.

## WP-00b-04 bis WP-00b-07 und § 9 Korrektur

| Nr. | Auftrag | Umsetzung | Ergebnis |
|---|---|---|---|
| E1 | § 9 Schritt 8 in Schritt 6 integrieren | `datastructure.md` § 9: Deaktivierung nicht mehr vorhandener Orte in Schritt 6 integriert; Schritt 7 ist die Nachbarschaftsberechnung als letzter Verarbeitungsschritt. | erledigt |
| E2 | WP-00b-04: Pflichtfelder und Löschregeln | `datastructure.md` § 14: personenbezogene Felder bei `geloescht` geleert; Pflichtfelder nur solange `zustand` nicht `geloescht`; `konto_id` pseudonym, nicht anonym; § 21 und README § 8.4 angepasst. | erledigt |
| E3 | WP-00b-05: zwei Betriebsarten | `datastructure.md` § 13/§ 14: `betriebsart` (`eigenstaendig`/`wirt`); `passwort_hash` bei `wirt` leer; § 18/§ 20: Wirtsauthentifizierung, keine zweite Registrierung, keine automatische Zusammenführung über gleiche E-Mail; README § 3.3/§ 5.2 ergänzt. | erledigt |
| E4 | WP-00b-06: Ortsbestätigung an `ort_id` | `datastructure.md` § 15: `konto_bestaetigung.ort_id`; Wohnortwechsel invalidiert alte Bestätigungen; § 20: Registrierung auch für Länder ohne PLZ; README M02/M03 und § 8.4 angepasst. | erledigt |
| E5 | WP-00b-07: Teil 2 abgleichen | README § 3.3, § 5.2, § 7.2 M02/M03, § 8.4 mit `datastructure.md` abgeglichen; Prüfbericht ergänzt. | erledigt |

**Prüfung:** Suche nach SQL-Syntax in `datastructure.md` ohne Treffer; `betriebsart`, `Pseudonymisierung`, „keine automatische Zusammenführung“, „Land + PLZ oder Ortssuche“, `konto_bestaetigung.ort_id` und „letzter Verarbeitungsschritt“ vorhanden; README § 3.3/§ 5.2/§ 7.2/§ 8.4 angeglichen. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

**Fehlende Nachweise:** Gegenprobe gegen `db/mys-schema.sql` erst in WP-01/WP-03; Umsetzung der Betriebsarten, der Wirtsanbindung und der Ortsbestätigung in WP-03; offene Punkte KONTO-01–KONTO-06 und ORT-02, ORT-03, ORT-05, ORT-06, ORT-08, ORT-10 blockieren WP-02/WP-03.

**Geänderte Pfade:** `README.md`, `datastructure.md`, `plans/00b-pruefung.md`.

## Nachbesserungen NFA-07/E-Mail/Anonymisierung und WP-00b-08 bis WP-00b-12

| Nr. | Auftrag | Umsetzung | Ergebnis |
|---|---|---|---|
| F1 | NFA-07: Registrierung auch ohne PLZ | `README.md` NFA-07: Pflicht sind E-Mail, Anzeigename und Ort (Land + PLZ oder Ortssuche; auch Länder ohne PLZ). | erledigt |
| F2 | E-Mail bei externen Konten optional | `datastructure.md` § 14: `email`/`email_normalisiert` bei `wirt` optional; Eindeutigkeit nur für lokale Konten; § 18/§ 20: Identität über `(quelle, externe_kennung)`; README § 5.2/§ 8.4 angepasst. | erledigt |
| F3 | Anonymisierung nur durch tatsächliche Entfernung | `datastructure.md` § 14/§ 20/§ 21/§ 22 und KONTO-02: Fristablauf allein genügt nicht; echte Anonymisierung erst nach tatsächlicher Entfernung der identifizierenden Verknüpfungen; README § 8.4 angepasst. | erledigt |
| F4 | WP-00b-08: Grundmodell `beitrag` | `datastructure.md` §§ 25–26, 30, 32: stabile `beitrag_id`, Verfasser nur in mys, E29-Reihenfolge, E30-Datenschutz, `idempotenz_schluessel`, RWI-Ausfall und Wiederanlauf. | erledigt |
| F5 | WP-00b-09: Antworten, Themen, Sortierung, Keyset | `datastructure.md` §§ 26–27, 31: `elternbeitrag_id`, `thema`/`thema_id`, chronologische Sortierung, Keyset-Pagination über `(veroeffentlicht_am, beitrag_id)`. | erledigt |
| F6 | WP-00b-10: Hilfegesuche und Termine | `datastructure.md` §§ 28–29: `hilfegesuch` mit Zuständen; `termin` mit Beginn/Ende in UTC, IANA-Zeitzone, Absage, Sichtbarkeit; Trennung Veröffentlichungszeit/Terminzeit. | erledigt |
| F7 | WP-00b-11: Bearbeitung, Löschung, Widerruf, Initiative | `datastructure.md` §§ 30, 33: Zustandsübergänge, RWI-Widerruf und Textlöschung, Bearbeitung ohne Identitätsverlust, spätere Initiative über `beitrag_id`; keine privaten Nachrichten und Gruppen. | erledigt |
| F8 | WP-00b-12: README angleichen, Prüfbericht | `README.md` § 5.2 um `hilfegesuch` und `termin` ergänzt, `beitrag` präzisiert; Prüfbericht ergänzt. | erledigt |

**Prüfung:** Suche nach SQL-Syntax in `datastructure.md` ohne Treffer; `NFA-07`, „E-Mail (bei externen Konten optional)“, „Fristablauf allein genügt nicht“, `BEITRAG-01`–`BEITRAG-08`, `Keyset`, `zeitzone`, `hilfegesuch`, `thema_id` und `idempotenz_schluessel` vorhanden; README § 5.2/§ 8.4 angeglichen. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

**Fehlende Nachweise:** Gegenprobe gegen `db/mys-schema.sql` erst in WP-01/WP-05; Umsetzung von Beiträgen, Themen, Hilfegesuchen und Terminen in WP-05; offene Punkte BEITRAG-01–BEITRAG-08 sowie ORT-02, ORT-03, ORT-05, ORT-06, ORT-08, ORT-10 und KONTO-01–KONTO-06 blockieren WP-02/WP-03/WP-05.

**Geänderte Pfade:** `README.md`, `datastructure.md`, `plans/00b-pruefung.md`.

## MYS-00b-13: Widersprüche Teil 3 und Teil 4

| Nr. | Auftrag | Umsetzung | Ergebnis |
|---|---|---|---|
| G1 | NFA-07/M02: E-Mail nur lokal verpflichtend | `README.md` NFA-07 und M02: E-Mail nur bei eigenständiger Benutzerverwaltung Pflicht; bei externer Wirtsverwaltung optional, keine zweite Registrierung. `datastructure.md` § 14: `email_normalisiert` nur für lokale Konten eindeutig; Identität extern über `(quelle, externe_kennung)`. | erledigt |
| G2 | RWI-Abgleich nur freigegebene Aufträge | `datastructure.md` § 30/§ 32: Abgleich setzt nur `unveroeffentlicht`/`veroeffentlicht` mit offenem Status fort; niemals `entwurf`, `widerrufen` oder `geloescht`. Bei RWI-Ausfall lokales Sofort-Ausblenden und nachgeholter Widerruf. | erledigt |
| G3 | Wiederholungsschlüssel pro Konto und Vorgang | `datastructure.md` § 26/§ 30/§ 31: `idempotenz_schluessel` je `verfasser_konto_id` und Vorgang eindeutig; abweichender Inhalt ist Konflikt (409); Abbruch/Wiederholung veröffentlichen nicht doppelt. | erledigt |
| G4 | Hilfegesuch, Antworten, Bearbeitung | `datastructure.md` § 26/§ 28/§ 30: `hilfe_gefunden` → `gesucht`; Antworten bleiben mit neutralem Platzhalter ohne Text/Verfasser des gelöschten Elternbeitrags; Bearbeitungen gekennzeichnet; BEITRAG-01 `[ENT]`. | erledigt |
| G5 | Vorschläge statt offener Umkennzeichnung | `datastructure.md` § 34: BEITRAG-05 bis BEITRAG-08 als `[VOR]` (begrenzte Wiederholungen, ein Thema je Beitrag, ganztägige Termine in Ortszeit, eigene Initiativenkennung mit Ursprungsbezug); BEITRAG-02 bis BEITRAG-04 bleiben `[OFF]`. | erledigt |
| G6 | Teil 4: Gespräche und Initiativen | `datastructure.md` §§ 36–49: Tabellen `kontaktanfrage`, `gespraech`, `gespraech_teilnehmer`, `nachricht`, `initiative`, `initiative_mitglied`, `zusage`, `terminwahl`, `terminwahl_vorschlag`, `terminwahl_stimme`, `termin_freigabe`, `meldung`, `sperre`, `moderationsentscheidung`; Spalten einzeln, Schlüssel, Gültigkeit, Eindeutigkeit, Löschfolgen, Suchwege, Sortierung, Nachladen. | erledigt |
| G7 | Rechte, SignalR, Datenschutz | `datastructure.md` § 44: Rechteprüfung bei jedem Zugriff und vor SignalR-Hinweisen; keine Lesebestätigung, keine Anwesenheitsüberwachung; keine privaten Inhalte, Mitgliedschaften oder Abstimmungen im RWI. | erledigt |
| G8 | README angleichen | `README.md` § 5.2 um `kontaktanfrage`, `gespraech`, `nachricht`, `initiative`, `zusage`, `terminwahl`, `meldung`, `sperre`, `moderationsentscheidung` ergänzt; `Gespräche` und `Schutz` präzisiert. | erledigt |

**Tatsächliche Prüfung:** Suche nach SQL-Syntax in `datastructure.md` ohne Treffer; Suche nach Teil 4, den Tabellen und den Gegenbeispielen erfolgreich; `NFA-07`, „E-Mail (bei eigenständiger Benutzerverwaltung)“, „neutralen Platzhalter“, „niemals `entwurf`“ und die neuen Tabellen vorhanden; README § 5.2 angeglichen. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

**Erst später mögliche Tests:** Gegenprobe gegen `db/mys-schema.sql` in WP-01/WP-05; Umsetzung der Gespräche, Initiativen, Zusagen, Terminwahl, Meldungen und Sperren in WP-05a/WP-05c; offene Punkte GESPRAECH-01–GESPRAECH-03, INITIATIVE-01–INITIATIVE-03, TERMINWAHL-01, MELDUNG-01, BEITRAG-02–BEITRAG-04, ORT-02, ORT-03, ORT-05, ORT-06, ORT-08, ORT-10 und KONTO-01–KONTO-06 blockieren WP-02/WP-03/WP-05.

**Geänderte Pfade:** `README.md`, `datastructure.md`, `plans/00b-pruefung.md`, `BERICHT.md`.

## MYS-00b-14: Nachprüfung Teile 3 und 4

| Nr. | Auftrag | Fundstellen und Umsetzung | Gegenprobe |
|---|---|---|---|
| H1 | Veröffentlichung und Widerruf getrennt abgleichen | `datastructure.md` § 26: `widerruf_status` (`nicht_erforderlich`, `ausstehend`, `bestaetigt`, `fehlgeschlagen`), getrennt von `veroeffentlichungs_status`; § 30/§ 32: getrennte Abgleiche, verspäteter Indexerfolg wird verworfen, lokales Sofort-Ausblenden, Text/Verfasser gemäß M09 entfernt, Widerruf nachgeholt. | Ausfall, Löschung, Neustart: keine Wiederveröffentlichung; RWI-Widerruf nachgeholt (Gegenbeispiel 5). |
| H2 | Wiederholungsschlüssel je Konto und Vorgang | `datastructure.md` § 26 Zweckzeile, Spalte, Schlüsselabsatz; § 30; § 31 Suchweg; § 33 Gegenbeispiel 1: `(verfasser_konto_id, idempotenz_schluessel)` für den Vorgang `anlegen`; abweichender Inhalt ist Konflikt; gleicher Schlüssel bei anderem Konto liefert keinen fremden Beitrag. | Zweiter Anlegeversuch mit demselben Konto liefert denselben Beitrag; anderes Konto liefert keinen fremden Beitrag. |
| H3 | Pflichtverweise, Löschregeln, Gruppenmitgliedschaft, Doppelbeitritt | `datastructure.md` §§ 37–46: Pflichtverweise werden bei Kontolöschung pseudonymisiert, nicht geleert; `initiative_mitglied` ist maßgeblich für Gruppenmitgliedschaft, `gespraech_teilnehmer` allein gewährt kein Recht; aktive Mitgliedschaft je `(initiative_id, konto_id)` eindeutig; erneuter Beitritt nach Austritt mit neuer `gueltig_von`; keine Frist erfunden. | Gleichzeitiger Doppelbeitritt erzeugt keine zweite aktive Mitgliedschaft; Austritt beendet Gesprächsrechte sofort; Pflichtfelder bleiben erhalten. |
| H4 | Gewählter Vorschlag der Terminwahl | `datastructure.md` § 42: `terminwahl.gewaehlter_vorschlag_id` (bei `bestaetigt` nicht leer, muss zur selben `terminwahl_id` gehören); Freigabe ist ein eigener Schritt; keine automatische Veröffentlichung, keine Vorentscheidung zur Mehrheit. | Zwei Termine, ein fremder Vorschlag, Neustart: gewählter Vorschlag bleibt derselben Wahl zugeordnet; fremder Vorschlag wird abgewiesen (Gegenbeispiel 11). |
| H5 | Nachholen, Verlaufssuche, Neuabgleich, Rechte | `datastructure.md` § 39/§ 45: Nachholen neuer Nachrichten vorwärts über `(gespraech_id, sequenz)`; rückwärts gerichtete Verlaufssuche absteigend; Neuabgleich des geladenen Ausschnitts nach Verbindungsabbruch; Änderungen/Löschungen werden übernommen; Rechte erneut geprüft. | Nach Verbindungsabbruch: neue Nachricht nachgeholt, ältere rückwärts geladen, geänderte/gelöschte Nachricht aktualisiert, Rechte erneut geprüft (Gegenbeispiel 12). |

**Tatsächliche Prüfung:** Suche nach SQL-Syntax in `datastructure.md` ohne Treffer; `widerruf_status`, `gewaehlter_vorschlag_id`, Vorgang `anlegen`, „pseudonymisiert, nicht geleert“, „Nachholen neuer Nachrichten“, „Rückwärts gerichtete Verlaufssuche“, „Neuabgleich nach Verbindungsabbruch“, „maßgeblich für die Gruppenmitgliedschaft“ und die Gegenbeispiele 11/12 vorhanden. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

**Erst später mögliche Tests:** Gegenprobe gegen `db/mys-schema.sql` in WP-01/WP-05; Umsetzung der getrennten Abgleiche, der Terminwahl und des Nachrichtenabgleichs in WP-05a/WP-05c; offene Punkte GESPRAECH-01–GESPRAECH-03, INITIATIVE-01–INITIATIVE-03, TERMINWAHL-01, MELDUNG-01, BEITRAG-02–BEITRAG-04, ORT-02, ORT-03, ORT-05, ORT-06, ORT-08, ORT-10 und KONTO-01–KONTO-06 blockieren WP-02/WP-03/WP-05.

**Geänderte Pfade:** `datastructure.md`, `plans/00b-pruefung.md`, `BERICHT.md`.

## MYS-00b-15: Abschlussprüfung Datenmodell

| Nr. | Auftrag | Fundstelle und Umsetzung | Gegenprobe |
|---|---|---|---|
| I1 | `verfasser_konto_id` bei `widerrufen`/`geloescht` leer | `datastructure.md` § 26: `verfasser_konto_id` ist leer erlaubt und nur Pflicht, solange `zustand` nicht `widerrufen` und nicht `geloescht` ist; § 30/§ 32: Widerruf bleibt nachholbar, auch wenn `verfasser_konto_id` leer ist; maßgeblich sind `beitrag_id`, `rwi_kennung` und `widerruf_status`. | Widerruf bei RWI-Ausfall: neutraler Platzhalter ohne Verfasser; Widerruf weiterhin nachholbar (Gegenbeispiel 5). |
| I2 | Wiederholungsschutz nach Entfernen der Verfasserzuordnung | `datastructure.md` § 26 Schlüsselabsatz, § 31 Suchweg, § 33 Gegenbeispiel 1, § 34 IDEMPOTENZ-01: Vorschlag eines kurzlebigen Idempotenz-Nachweises `(idempotenz_schluessel, beitrag_id, gueltig_bis)` ohne Text und ohne Kontobezug; global eindeutiger Schlüssel; Frist offen; offene Frage statt stiller Festlegung. | Absenden, Löschung, verspätete Wiederholung: kein neuer Beitrag; derselbe `beitrag_id` oder Konflikt, kein fremder Beitrag. |
| I3 | Privater Nachrichtentext bei Kontolöschung | `datastructure.md` § 21, § 39 (`absender_konto_id`, Löschfolge), § 46: Bei Kontolöschung wird der private Nachrichtentext entfernt; der Pflichtverweis `absender_konto_id` bleibt zunächst pseudonym; bei späterer Entfernung des pseudonymen Kontos wird er auf eine neutrale Platzhalter-Kennung umgestellt oder die Nachricht gelöscht; keine Frist erfunden. | Kontolöschung: Text entfernt, Platzhalter bleibt; spätere Entfernung des pseudonymen Kontos ohne unzulässiges Leeren des Pflichtverweises. |

**Tatsächliche Prüfung:** Suche nach SQL-Syntax in `datastructure.md` ohne Treffer; `verfasser_konto_id` mit `widerrufen`/`geloescht` leer, `IDEMPOTENZ-01`, „kurzlebiger Idempotenz-Nachweis“, „neutraler Platzhalter ohne Verfasser“, „private Nachrichtentext“ und „neutrale Platzhalter-Kennung“ vorhanden. Kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

**Erst später mögliche Tests:** Gegenprobe gegen `db/mys-schema.sql` in WP-01/WP-05; Umsetzung des Idempotenz-Nachweises und der Kontolöschung in WP-05; offene Punkte IDEMPOTENZ-01, BEITRAG-02–BEITRAG-04, GESPRAECH-01–GESPRAECH-03, INITIATIVE-01–INITIATIVE-03, TERMINWAHL-01, MELDUNG-01, ORT-02, ORT-03, ORT-05, ORT-06, ORT-08, ORT-10 und KONTO-01–KONTO-06 blockieren WP-02/WP-03/WP-05.

**Geänderte Pfade:** `datastructure.md`, `plans/00b-pruefung.md`, `BERICHT.md`.
