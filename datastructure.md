# MeetYourStreet · datastructure.md

**Fassung:** 0.32 · **Stand:** 02.01.2027 · **Rolle:** Datenhaltung · **Rang:** höchster Rang für Daten (README § 5.1)

**Geltungsbereich:** WP-00b, Teil 1 (Ortskatalog und geografische Zuordnung) und Teil 2 (Konten, Anmeldung, Sitzungen und Ortszuordnung). Weitere Teile (Aushänge, Gespräche und Initiativen) folgen in eigenen Durchgängen. Kein SQL, keine Migration, keine Programmierung.

**Quellen:** README §§ 3.2–3.4, 3.6–3.9, 4, 5.1, 5.2, 7.2, 8, 11; AGENTS.md V0, V1, V2, V3, V4, V6; VORAB-PLAN.md WP-00b; geonames.org (CC BY 4.0), Datenquellen `https://download.geonames.org/export/dump/` und `https://download.geonames.org/export/zip/`.

**Regel V0:** Jede Änderung an der Datenstruktur beginnt hier. Reihenfolge: Definition hier → `db/mys-schema.sql` → Migration → Code. Gegenprobe in beide Richtungen: keine Spalte im SQL, die hier fehlt, und keine Spalte hier, die im SQL fehlt.

## 1. Begriffe und Konventionen

- **Ort:** ein Eintrag des Ortskatalogs mit eigener, stabiler, domainunabhängiger Kennung. Ein Ort ist **nicht** eine Postleitzahl (README § 4.4).
- **Postleitzahl (PLZ):** ein Zugang zum Ort, kein Schlüssel und keine Identität. PLZ ist Text, weil Formate Ländersache sind (README § 4.3).
- **Land:** ISO 3166-1 alpha-2, Text. Der Zugang zum Ort ist Land + PLZ, Land + Name oder geonames-Kennung.
- **Anker:** Breite/Länge des Ortes in Dezimalgrad. Die Nachbarschaft ist ein Umkreis um den Anker, keine Postleitgrenze (README § 4.2).
- **Rasterzelle:** beim Import berechnete Zelle für die effiziente Umkreissuche. Das Verfahren orientiert sich am RWI; die Zellgröße wird in WP-02 anhand echter Daten festgelegt (ORT-05).
- **Quellenzuordnung:** stabile Zuordnung einer Quelle samt Quellschlüssel zu einem Ort (`ort_quelle`). Sie trägt die Identität über wiederholte Importe und Quellenwechsel.
- **Objektklasse und Objekttyp:** geonames-Felder `feature_class` (z. B. P, A, S) und `feature_code` (z. B. PPL, ADM4, FRM). Sie unterscheiden Siedlung, Verwaltungseinheit und sonstige Objekte.
- **Gültigkeit:** `gueltig_von`/`gueltig_bis`; `gueltig_bis` leer bedeutet aktuell. Quellenwegfall führt nicht sofort zum Löschen.
- **Entfernungen:** intern in **Metern**; Anzeige in Kilometern.
- **Kennzeichnungen:** `[ENT]` entschieden, `[VOR]` Vorschlag, `[OFF]` offen.

**Abweichung vom Umriss in README § 5.2:** Dort war `ort` mit „PLZ“ genannt. Nach § 4.4 darf der Ort nicht an der Postleitzahl hängen. Deshalb liegt die PLZ in `ort_plz`; `ort` trägt keine PLZ-Spalte. README § 5.2 ist auf `ort`, `ort_plz`, `ort_nachbar`, `ort_quelle` sowie die Kontotabellen angeglichen.

## 2. Tabellenübersicht

| Tabelle | Zweck | Bezug |
|---|---|---|
| `ort` | Ortskatalog: ein Ort mit eigener Kennung, Land, Name, Verwaltung, Anker, Rasterzelle, Umkreis, Quelle | Träger der Nachbarschaft |
| `ort_plz` | Zuordnung Ort ↔ Postleitzahl (n:m), auch offene Zuordnungen | mehrere Orte je PLZ, mehrere PLZ je Ort |
| `ort_nachbar` | abgeleitete Nachbarorte je Ort mit Entfernung und Rang | „Orte in der Nähe“ (M11), Umkreissuche |
| `ort_quelle` | stabile Quellenzuordnung (Quelle + Quellschlüssel → Ort) | wiederholbare Importe, Quellenwechsel |
| `konto` | Konto: E-Mail, Anzeigename, Passwort-Hash, Ort, Zustand | Anmeldung, Ortszuordnung |
| `konto_bestaetigung` | laufende Bestätigungen (E-Mail, Passwort-Reset, Ortszugehörigkeit) | M02, M03, M04 |
| `sitzung` | angemeldete Sitzungen je Gerät | mehrere Geräte, gezieltes Abmelden |
| `rolle` | Rollen (z. B. Moderator, Hüter, Betreiber) | Rechte und Rollen |
| `konto_rolle` | Zuordnung Konto ↔ Rolle mit Gültigkeit | Rechte und Rollen |
| `konto_extern` | externe Kennung für die Einbindung in fremde Benutzerverwaltungen | Vorbereitung Fremdeinbau |
| `weiterleitung` | Umzugslauf: alte Ortsadresse → neue Adresse und neue RWI-Kennung | Adresswechsel einer Instanz (README § 5.6, E22, ZM9) |
| `konto_voreinstellung` | Konto-Voreinstellungen für neue Beiträge (Art, Ort, Empfängerkreis, übliche Uhrzeit) | Stufe 2, E-MYS-144/146 |

Keine Tabelle für SignalR-Verbindungen oder Gerätebenachrichtigungen. Keine separate Verwaltungshierarchie-Tabelle: die Hierarchie steht als Codes/Names in `ort`. Keine Tabelle für private Nachrichten in diesem Durchgang.

## 3. Tabelle `ort`

**Zweck:** ein Ort im Katalog. **Primärschlüssel:** `ort_id`. **Eindeutig:** `geonames_id`, soweit vorhanden.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `ort_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte, unveränderliche Kennung des Ortes | beim ersten Anlegen einmalig erzeugt; **keine Ableitung** aus Name, PLZ oder Verwaltung; bleibt bei Namensänderung, Quellenwechsel und Umzugslauf unverändert; enthält keine Heimatadresse und keine Domain (A1–A5, ZM8) |
| `geonames_id` | Text | eindeutig, leer erlaubt | externe Kennung aus geonames, sofern vorhanden | fachlich eindeutig; kein Pflichtfeld; bleibt als Herkunftsnachweis erhalten |
| `land` | Text (ISO 3166-1 alpha-2) | nicht leer | Land des Ortes | Zugang zusammen mit PLZ oder Name; neue Länder ohne Schemaänderung |
| `name` | Text | nicht leer | Ortsname | Anzeigename; Quelle geonames; Änderungen aktualisieren nur den Namen, nicht `ort_id` |
| `name_normalisiert` | Text | nicht leer | normalisierter Name für die Suche | Kleinschreibung, Diakritika-Behandlung; beim Import berechnet |
| `feature_class` | Text | nicht leer | geonames-Objektklasse (z. B. P, A, S) | unterscheidet Siedlung, Verwaltungseinheit und sonstige Objekte |
| `feature_code` | Text | nicht leer | geonames-Objekttyp (z. B. PPL, ADM4, FRM) | unterscheidet Ort, Verwaltungssitz, Ortsteil und sonstige Objekte |
| `admin1_code` | Text | leer erlaubt | Code der obersten Verwaltungseinheit | aus geonames; Teil der Verwaltungshierarchie; Quellencodes können abweichen (siehe § 7) |
| `admin1_name` | Text | leer erlaubt | Name der obersten Verwaltungseinheit | aus geonames; Anzeige und Unterscheidung |
| `admin2_code` | Text | leer erlaubt | Code der zweiten Verwaltungseinheit | aus geonames; Teil der Verwaltungshierarchie |
| `admin2_name` | Text | leer erlaubt | Name der zweiten Verwaltungseinheit | aus geonames; Anzeige und Unterscheidung |
| `admin3_code` | Text | leer erlaubt | Code der dritten Verwaltungseinheit | aus geonames; Teil der Verwaltungshierarchie |
| `admin3_name` | Text | leer erlaubt | Name der dritten Verwaltungseinheit | aus geonames; Anzeige und Unterscheidung |
| `admin4_code` | Text | leer erlaubt | Code der vierten Verwaltungseinheit | aus geonames; Teil der Verwaltungshierarchie |
| `admin4_name` | Text | leer erlaubt | Name der vierten Verwaltungseinheit | aus geonames; Anzeige und Unterscheidung |
| `hauptort_id` | UUIDv7 | leer erlaubt | Verweis auf den übergeordneten Ort bei Ortsteilen | Fremdverweis auf `ort`; nur setzen, wenn die Quelle die Zugehörigkeit belegt oder sie eindeutig ableitbar ist; sonst leer und offen |
| `anker_lat` | Dezimalgrad | nicht leer | Breitengrad des Ankers | aus geonames; Bezug für Umkreis und Nachbarschaft |
| `anker_lon` | Dezimalgrad | nicht leer | Längengrad des Ankers | aus geonames; Bezug für Umkreis und Nachbarschaft |
| `raster_zelle` | Text | nicht leer | berechnete Rasterzelle für die Umkreissuche | beim Import berechnet, nicht in der Abfrage (README § 4.1); Verfahren am RWI orientiert, 12 Zellbits je Achse, Rundung `AwayFromZero` (ORT-05 entschieden) |
| `umkreis_m` | Ganzzahl | nicht leer | Standardumkreis des Ortes in Metern | Ausgangswert 8000 m (8 km), je Ort änderbar; in WP-02 anhand echter Daten prüfen (ORT-02, ORT-05) |
| `gueltig_von` | Zeitpunkt | nicht leer | Beginn der Gültigkeit | beim ersten Anlegen gesetzt |
| `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Gültigkeit; leer = aktuell | bei Quellenwegfall gesetzt, nicht sofort gelöscht |
| `zuletzt_gesehen_am` | Zeitpunkt | nicht leer | letzter Import, in dem der Ort in der Quelle vorkam | für Nachvollziehbarkeit und Quellenwegfall |

**Schlüssel und Eindeutigkeit:** `ort_id` ist Primärschlüssel. `geonames_id` ist fachlich eindeutig, soweit vorhanden. `(land, name_normalisiert, admin1_code, admin2_code)` ist ein Suchweg, kein Ersatzschlüssel.

**Gültigkeit:** Ein Ort bleibt gültig, solange `gueltig_bis` leer ist. Fällt er aus der Quelle, wird `gueltig_bis` gesetzt; bestehende Benutzerzuordnungen bleiben erhalten.

**Löschfolge:** Ein `ort` wird nur gelöscht, wenn keine `konto`-, `beitrag`-, `ort_plz`-, `ort_nachbar`- oder `ort_quelle`-Verweise bestehen. Sonst bleibt er als historischer Ort mit `gueltig_bis` erhalten. Die `konto`-Zuordnung verweist auf `ort_id`, nicht auf die PLZ.

## 4. Tabelle `ort_plz`

**Zweck:** Zuordnung eines Ortes zu einer Postleitzahl (n:m), einschließlich offener, noch nicht zugeordneter Zeilen. **Primärschlüssel:** `ort_plz_id`. **Eindeutig:** für zugeordnete Zeilen `(ort_id, land, plz)`; für offene Zeilen `(land, plz, quell_schluessel)`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `ort_plz_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung der Zuordnungszeile | beim Anlegen einmalig erzeugt; unveränderlich |
| `ort_id` | UUIDv7 | leer erlaubt | Verweis auf `ort`; leer = Zuordnung noch offen | Fremdverweis; bei offener Zeile leer, bis ein Mensch oder eine eindeutige Regel zuordnet |
| `land` | Text (ISO 3166-1 alpha-2) | nicht leer | Land der PLZ | Zugang ist Land + PLZ, nicht PLZ allein (README § 4.4); muss mit `ort.land` übereinstimmen, sobald `ort_id` gesetzt ist |
| `plz` | Text | nicht leer | Postleitzahl | Text, kein Zahlenfeld (Ländersache, README § 4.3) |
| `zuordnung_status` | Text | nicht leer | `automatisch`, `manuell` oder `offen` | automatisch nur bei eindeutiger Zusammenführung; offen bei Mehrdeutigkeit oder fehlendem Kandidaten |
| `zuordnung_hinweis` | Text | leer erlaubt | Grund oder Kandidaten bei offener Zuordnung | überprüfbar; keine stillen Fehlzuordnungen |
| `quell_schluessel` | Text | nicht leer | Schlüssel der PLZ-Quellzeile | z. B. `geonames-zip:<land>:<plz>:<normalisierter_ort>:<admin1_code>:<admin2_code>`; für Nachvollziehbarkeit |
| `quell_fassung` | Text | nicht leer | Fassung/Prüfsumme der Quelldatei | für Nachvollziehbarkeit |
| `gueltig_von` | Zeitpunkt | nicht leer | Beginn der Gültigkeit | beim ersten Anlegen gesetzt; bei Wiederaktivierung beibehalten |
| `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Gültigkeit; leer = aktuell | bei Quellenwegfall gesetzt; bei Wiederauftreten geleert |
| `zuletzt_gesehen_am` | Zeitpunkt | nicht leer | letzter Import, in dem die Zeile in der Quelle vorkam | für Nachvollziehbarkeit |

**Mehrdeutigkeit:** Kein Unique auf `(land, plz)` allein. Eine PLZ kann mehreren Orten zugeordnet sein; ein Ort kann mehrere PLZ haben. Der Ortstreffpunkt eines Ortes gehört bei mehrdeutiger PLZ allen zugeordneten Orten gemeinsam (README § 4.3); das ist eine Fachregel der Abfrage, keine neue Tabelle.

**Länderübereinstimmung (Zusicherung):** Sobald `ort_id` gesetzt ist, muss `ort_plz.land` gleich `ort.land` sein. Eine Zuordnung mit abweichendem Land wird abgewiesen. Prüffall: Zuordnung mit abweichendem Land wird nicht gespeichert.

**Löschfolge:** Bei Quellenwegfall wird `gueltig_bis` gesetzt. Endgültig gelöscht wird die Zeile nur, wenn keine Verweise und keine Aufbewahrungspflicht bestehen. Ein `ort` bleibt bestehen, auch wenn alle seine `ort_plz`-Zeilen wegfallen (Länder ohne PLZ).

**Wiederaktivierung:** Beim Import wird zuerst nach `(ort_id, land, plz)` gesucht, auch wenn `gueltig_bis` gesetzt ist. Nennt die Quelle die Zuordnung wieder, wird `gueltig_bis` geleert; `gueltig_von` bleibt, `zuletzt_gesehen_am` wird aktualisiert. Es entsteht keine neue Zeile. Ist die historische Zeile mit einem anderen Ort verknüpft, wird sie nicht automatisch umgehängt; sie bleibt offen und prüfbedürftig.

**PLZ-Quelle erzeugt keine Orte:** Die PLZ-Quelle (`zip`) legt keine neuen `ort`-Objekte an. Findet sie keinen eindeutigen Ort, bleibt die `ort_plz`-Zeile mit `ort_id` leer und `zuordnung_status = offen`. So entstehen aus ungeklärten PLZ-Daten keine doppelten Ortsobjekte.

## 5. Tabelle `ort_nachbar`

**Zweck:** abgeleitete Nachbarorte je Ort für „Orte in der Nähe“ (M11) und die Umkreissuche. **Primärschlüssel:** `(ort_id, nachbar_ort_id)`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `ort_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Ausgangsort | Fremdverweis auf `ort` |
| `nachbar_ort_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Nachbarort | Fremdverweis auf `ort`; nicht gleich `ort_id` |
| `entfernung_m` | Ganzzahl | nicht leer | Entfernung zwischen den Ankern in Metern | beim Import aus den Ankern berechnet; intern in Metern |
| `rang` | Ganzzahl | nicht leer | Rang in der stabilen Sortierung | 1 = nächster; bei Gleichstand über `nachbar_ort_id` |
| `berechnet_am` | Zeitpunkt | nicht leer | Zeitpunkt der Berechnung | je Import neu berechnet |
| `quell_fassung` | Text | nicht leer | Fassung der zugrunde liegenden Ortsdaten | für Nachvollziehbarkeit |

**Ableitung und geografische Begrenzung:** `ort_nachbar` wird beim Import aus `ort` (Anker, Umkreis) berechnet. Die Berechnung ist geografisch begrenzt: Kandidaten werden über die `raster_zelle` vorgefiltert, die exakte Entfernung wird über die Anker berechnet, und nur Orte innerhalb des maximalen Suchradius sowie die nächsten N Orte je Ort werden aufgenommen. Die Anzeigegrenze (20) schränkt die geografische Suche nicht ein; die Umkreissuche nutzt den maximalen Suchradius (50 km) und die Rasterzelle. Die Liste wird je Lauf vollständig ersetzt, nicht angehäuft. Sie enthält keine Benutzerdaten.

**Reihenfolge:** Erst sämtliche Gültigkeiten und Deaktivierungen abschließen, danach `ort_nachbar` neu berechnen (siehe § 9).

**Stabile Sortierung:** `entfernung_m` aufsteigend, dann `nachbar_ort_id` aufsteigend. Der Rang ist daraus abgeleitet.

**Löschfolge:** Bei Neuberechnung werden die Zeilen des betroffenen Ortes ersetzt. Beim Löschen eines Ortes werden seine `ort_nachbar`-Zeilen in beide Richtungen entfernt.

## 6. Tabelle `ort_quelle`

**Zweck:** stabile Zuordnung einer Quelle samt Quellschlüssel zu einem Ort. Sie trägt die Identität über wiederholte Importe und Quellenwechsel. **Primärschlüssel:** `ort_quelle_id`. **Eindeutig:** `(quelle, quell_schluessel)` für aktive Zuordnungen.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `ort_quelle_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung der Quellenzuordnung | beim Anlegen einmalig erzeugt; unveränderlich |
| `ort_id` | UUIDv7 | nicht leer | Verweis auf `ort` | Fremdverweis; bleibt bei Quellenwechsel unverändert |
| `quelle` | Text | nicht leer | Name der Quelle | z. B. `geonames-dump`, `geonames-zip`, später eine weitere Quelle |
| `quell_schluessel` | Text | nicht leer | stabiler Schlüssel innerhalb der Quelle | z. B. `geonames:<geonames_id>` oder `geonames-zip:<land>:<plz>:<normalisierter_ort>:<admin1_code>:<admin2_code>` |
| `quell_fassung` | Text | nicht leer | Fassung/Prüfsumme der Quelldatei | für Nachvollziehbarkeit |
| `gueltig_von` | Zeitpunkt | nicht leer | Beginn der Zuordnung | beim ersten Anlegen gesetzt |
| `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Zuordnung; leer = aktiv | bei Quellenwechsel oder Quellenwegfall gesetzt |
| `zuletzt_gesehen_am` | Zeitpunkt | nicht leer | letzter Import, in dem der Quellschlüssel vorkam | für Nachvollziehbarkeit |

**Wiederholbarer Import:** Beim Import wird zuerst über `(quelle, quell_schluessel)` in `ort_quelle` gesucht. Gefunden: `ort_id` wird verwendet, Felder werden aktualisiert. Nicht gefunden: **kein automatischer neuer Ort**; zuerst werden bestehende Orte anhand der fachlichen Zuordnungsregeln geprüft (Land, normalisierter Name, Verwaltung über die versionierte Datendatei, Koordinaten, Objektklasse). Ist ein bestehender Ort eindeutig, wird nur eine neue `ort_quelle`-Zeile angelegt. Ist die Zuordnung mehrdeutig, wird **kein neuer Ort** erzeugt; die Quellzeile bleibt offen und prüfbedürftig. Nur wenn kein bestehender Ort passt und die Zuordnung nicht mehrdeutig ist, wird ein neuer `ort` mit neuer UUIDv7 angelegt.

**Quellenwechsel:** Ein Ort kann mehrere `ort_quelle`-Zeilen haben. Bei einem Quellenwechsel wird die neue Zuordnung angelegt und die alte mit `gueltig_bis` markiert; `ort_id` bleibt unverändert. `geonames_id` bleibt als Herkunftsnachweis in `ort` erhalten.

**Ortsnamenänderung:** Ändert die Quelle den Namen, wird `ort.name` und `ort.name_normalisiert` aktualisiert; `ort_id` und die Quellenzuordnung bleiben. Die Identität hängt nicht am Namen.

## 7. Zusammenführung der Quellen `dump` und `zip`

**Quellen:** `dump` (geonames allCountries) liefert Orte mit `geonames_id`, Name, Verwaltung, Koordinaten, `feature_class`, `feature_code` und Änderungsdatum. `zip` (geonames Postleitzahlen) liefert Land, PLZ, Ortsname, Verwaltung, Koordinaten und Genauigkeit, aber keine `geonames_id`.

**Regel für die Zuordnung einer PLZ-Zeile zu einem Ort:**
1. Land muss gleich sein.
2. Normalisierter Ortsname muss gleich sein; oder der Name ist ein Ortsteil, der über `hauptort_id` zum Hauptort führt.
3. Verwaltung (`admin1`, `admin2`) muss übereinstimmen, soweit in der Quelle vorhanden — **über die versionierte, länderspezifische Datendatei (ORT-09)**.
4. Die Koordinaten müssen innerhalb des vorläufigen Schwellenwerts von 2000 m zum Anker liegen (in WP-02 anhand echter Daten prüfen, ORT-05).
5. Die Objektklasse und der Objekttyp müssen zur Zuordnung passen: als Ort für die PLZ-Zuordnung kommen **Siedlungen** in Frage (`feature_class = P`, insbesondere `PPL`, `PPLA`, `PPLA2`, `PPLA3`, `PPLA4`, `PPLX`). Verwaltungseinheiten (`A`, z. B. `ADM4`) und sonstige Objekte (z. B. `S/FRM`) werden nicht als Ort für die PLZ-Zuordnung verwendet.

**Verwaltungscodes (ORT-09, entschieden):** Die beiden Quellen verwenden unterschiedliche Codes. Beispiel: Nordrhein-Westfalen steht in der PLZ-Datei als `NW`, im geografischen Ortsbestand als `07`. Die Zuordnung erfolgt über eine **versionierte, länderspezifische Datendatei**; es gibt **keine fest programmierten Zuordnungen**. Unbekannte Codes bleiben überprüfbar offen; das Kriterium gilt dann als nicht erfüllt und die Zuordnung bleibt offen. Für Deutschland gilt das geprüfte Mapping: `BW=01 BY=02 HB=03 HH=04 HE=05 NI=06 NW=07 RP=08 SL=09 SH=10 BB=11 MV=12 SN=13 ST=14 TH=15 BE=16`.

**Objektklasse und Objekttyp:** GeoNames kennt mehrere Objekte mit demselben Namen. Beispiel Wassenberg: `2813786` = `P/PPL` (Siedlung), `6557548` = `A/ADM4` (Verwaltungseinheit), `13657485` = `S/FRM` (landwirtschaftlicher Betrieb). Orsbeck: `2857049` = `P/PPL` (Siedlung). Die Zuordnung berücksichtigt `feature_class` und `feature_code`; Siedlungen und Verwaltungseinheiten werden nicht verwechselt. Die PLZ `41849` wird der Siedlung `2813786` zugeordnet, nicht der Verwaltungseinheit `6557548` und nicht dem Betrieb `13657485`.

**Eindeutigkeit:** Passt genau ein Ort auf alle Kriterien, wird automatisch zugeordnet (`zuordnung_status = automatisch`). Passen mehrere Orte oder keiner, erfolgt **keine automatische Zuordnung**; die Zeile bleibt mit `ort_id` leer und `zuordnung_status = offen` überprüfbar. Ein Mensch kann sie später manuell zuordnen (`zuordnung_status = manuell`). Es gibt keine automatische falsche Zuordnung bei Mehrdeutigkeit.

**Belegtes Beispiel:** Die PLZ-Datei nennt unter `41849` nur `Wassenberg`. `Orsbeck` steht ausschließlich im geografischen Ortsbestand (`dump`) mit `geonames_id 2857049` (`P/PPL`). Die Zusammenführung ordnet `41849` dem Ort `Wassenberg` (`2813786`, `P/PPL`) zu. `Orsbeck` bleibt als eigener Ort/Ortsteil erhalten und wird **nicht** automatisch der PLZ `41849` zugeordnet, weil die PLZ-Datei es nicht nennt. Eine Zugehörigkeit zu `Wassenberg` wird nur gesetzt, wenn die Quelle sie belegt; sonst bleibt `hauptort_id` leer und die Zuordnung offen.

**Gegenbeispiel (Mehrdeutigkeit):** Nennt die PLZ-Datei zu einer PLZ mehrere Ortsnamen oder passen mehrere Orte gleich gut, bleibt die Zeile offen; sie wird nicht geraten.

## 8. Suchwege und Indizierung

| Suchweg | Zweck | Zugriff | Suchindex (fachlich) |
|---|---|---|---|
| PLZ-Zugang | Ort zu Land + PLZ finden (M02, M10) | `ort_plz` → `ort` | `ort_plz(land, plz)`; `ort_plz(ort_id)` |
| Namenssuche | Ort nach Name finden (M10); nur bewohnte Orte (`feature_class = 'P'`, E-MYS-125) | `ort` | `ort(land, name_normalisiert)`; `ort(name_normalisiert)` |
| geonames-Zugang | Ort über geonames-Kennung finden (weltweit) | `ort` | `ort(geonames_id)` |
| Umkreissuche | Orte im Umkreis finden (M11) | `ort_nachbar` oder `ort` | `ort_nachbar(ort_id, entfernung_m, nachbar_ort_id)`; `ort(raster_zelle)` |
| Nachbarorte | Liste der nächsten Orte (M11) | `ort_nachbar` | `ort_nachbar(ort_id, rang)` |
| Import-Idempotenz | vorhandenen Ort wiederfinden | `ort_quelle` | `ort_quelle(quelle, quell_schluessel)` |
| Offene Zuordnungen | ungeklärte PLZ-Zeilen prüfen | `ort_plz` | `ort_plz(zuordnung_status, land, plz)` |

**Rasterzelle:** Die Umkreissuche nutzt die beim Import berechnete `raster_zelle`, um Kandidaten vorzufiltern; die exakte Entfernung wird über die Anker berechnet. Das Verfahren orientiert sich am RWI; die Zellgröße und der maximale Suchradius (Ausgangswert 50 km) werden in WP-02 anhand echter Daten geprüft (ORT-05).

**Keine Volltextsuche:** Der Ortskatalog hat keine Volltextsuche; die Namenssuche ist eine normalisierte Präfix-/Teilstringsuche auf `name_normalisiert`. Die Namenssuche der Ortsauswahl liefert nur bewohnte Orte (`feature_class = 'P'`); Verwaltungsgebiete und sonstige Objekte bleiben in `ort`, erscheinen aber nicht in Trefferlisten (E-MYS-125).

## 9. Import, Schutz vor unvollständigen Importen und Aktualisierung

**Quelle:** geonames.org, mitgelieferte Dateien, CC BY 4.0, Nennung im Impressum und unter „Über diese Anwendung“ (README § 4.1). Der Import ist ein eigenes Werkzeug (`tools/Mys.Ortskatalog/`), nicht beim Start (README § 4.1, V9).

**Ablauf (fachlich):**
1. Quelldatei lesen, Prüfsumme und Fassung festhalten.
2. Pflichtfelder, Zeilenzahl und Länderübereinstimmung prüfen.
3. Je Quellzeile den Quellschlüssel bilden und über `ort_quelle` den Ort suchen.
4. Vorhanden: `ort_id` behalten, Felder aktualisieren. Fehlt: zuerst bestehende Orte anhand der fachlichen Zuordnungsregeln prüfen; nur bei eindeutigem Treffer neue `ort_quelle`-Zeile. Bei mehrdeutiger Zuordnung **keinen neuen Ort automatisch erzeugen**; die Quellzeile bleibt offen. Nur wenn kein bestehender Ort passt und die Zuordnung nicht mehrdeutig ist, neuen `ort` mit neuer UUIDv7 anlegen.
5. `ort_plz`-Zuordnungen differenziell abgleichen: neue hinzufügen, weggefallene mit `gueltig_bis` markieren, wieder auftretende reaktivieren. Die PLZ-Quelle legt keine neuen `ort`-Objekte an.
6. Sämtliche Gültigkeiten und Deaktivierungen abschließen: `gueltig_bis` nur für Orte setzen, die zur importierten Quelle und zum importierten Land gehören; nicht mehr in der Quelle vorhandene Orte des importierten Landes/der importierten Quelle mit `gueltig_bis` markieren, nicht löschen. Ein Import eines Landes oder einer Quelle deaktiviert keine davon unabhängigen Orte.
7. Erst danach `ort_nachbar` je Ort neu berechnen und ersetzen (letzter Verarbeitungsschritt).

**Schutz vor unvollständigen Importen:** Die Übernahme ist atomar (alles oder nichts). Vor der Übernahme werden Prüfsumme, Zeilenzahl, Pflichtfelder und Länderübereinstimmung geprüft. Bei einem Fehler bleibt der alte Stand unverändert; es gibt keinen Teilimport. Ein Importprotokoll kann in `docs/` geführt werden (ORT-08).

**Idempotenz:** Ein zweiter Import mit derselben Quelle erzeugt keine neuen `ort`- oder `ort_plz`-Zeilen und keine Duplikate in `ort_nachbar`. Maßgeblich ist `(quelle, quell_schluessel)` in `ort_quelle`; `ort_id` bleibt stabil.

**Aktualisierung ohne Verlust:** `konto` verweist auf `ort.ort_id`, nicht auf `plz` oder `ort_plz`. Eine Aktualisierung von Name, Anker, Umkreis oder Verwaltung ändert `ort_id` nicht. Fällt ein Ort aus der Quelle, bleibt er mit `gueltig_bis` erhalten, solange Benutzerzuordnungen oder Beiträge auf ihn verweisen. Eine PLZ-Umzuordnung ändert die `konto`-Zuordnung nicht, weil diese am Ort hängt.

**Löschfolgen (Zusammenfassung):**
- `ort`: löschen nur ohne Verweise; sonst `gueltig_bis`.
- `ort_plz`: bei Quellenwegfall `gueltig_bis`; endgültig löschen nur ohne Verweise/Aufbewahrungspflicht.
- `ort_nachbar`: je Lauf ersetzen; beim Ortslöschen in beide Richtungen entfernen.
- `ort_quelle`: bei Quellenwechsel `gueltig_bis`; endgültig löschen nur ohne Verweise.
- `konto`: bleibt bei Ortswegfall bestehen; der Ort wird historisch markiert.

## 10. Offene Punkte und Entscheidungen (ORT-01 bis ORT-10)

| Nr. | Punkt | Stand | Empfehlung / Entscheidung | Blockiert |
|---|---|---|---|---|
| ORT-01 | Kennung `ort_id` | **`[ENT]`** | einmalig erzeugte, unveränderliche UUIDv7; keine Ableitung aus Name, PLZ oder Verwaltung | — |
| ORT-02 | Standardumkreis und Änderbarkeit je Ort (E4) | **`[ENT]`** | Standardumkreis 8000 m, je Ort änderbar (`ort.umkreis_m`) | — |
| ORT-03 | Umgang mit Ländern ohne PLZ (E20) | **`[ENT]`** | Länder ohne PLZ erlaubt; Ort ohne `ort_plz`-Zeile, Zugang über Land + Name und `geonames_id` | — |
| ORT-04 | geonames-Kennung als externe Kennung (E18) | **`[ENT]`** | `geonames_id` führen, sofern vorhanden; kein Pflichtfeld | — |
| ORT-05 | Konfigurierbare Ausgangswerte und Rasterverfahren | **`[ENT]`** | Ausgangswerte 8000 m Standardumkreis, 50.000 m Suchradius, 2.000 m für die automatische PLZ-Zuordnung, 20 angezeigte Nachbarorte; Entfernungen intern in Metern; Raster am RWI orientiert; alle Werte konfigurierbar; an echten Daten in Teil 2 prüfen. **Einstellung jetzt vorhanden:** `MeetYourStreet:Nachbarschaft:RadiusM` (Vorgabe 8000, Bereich 1000–50000; `[ENT]` E-MYS-196, § 61) | — |
| ORT-06 | Endgültige Löschfrist für historische Orte ohne Verweise | `[OFF]` | Frist in der Betriebsdokumentation festlegen | WP-09 |
| ORT-07 | Kennung `ort_plz_id` für offene Zuordnungen | **`[ENT]`** | UUIDv7 je Zuordnungszeile; ermöglicht offene Zeilen ohne `ort_id` | — |
| ORT-08 | Importprotokoll als Tabelle oder Datei | **`[ENT]`** | Importprotokoll als Datei in `docs/` | — |
| ORT-09 | Vereinheitlichung der Verwaltungscodes zwischen `dump` und `zip` | **`[ENT]`** | versionierte, länderspezifische Datendatei; keine fest programmierten Zuordnungen; unbekannte Codes bleiben offen; Deutschland-Mapping siehe § 7 | — |
| ORT-10 | Objektklassen-Filter für die PLZ-Zuordnung | **`[ENT]`** | PLZ-Zuordnung nur auf Siedlungen (`feature_class = P`, insbesondere `PPL`, `PPLA`, `PPLA2`, `PPLA3`, `PPLA4`, `PPLX`); Verwaltungseinheiten und sonstige Objekte ausgeschlossen | — |

## 11. Beispiele und Gegenbeispiele (Teil 1)

**Belegtes Beispiel (Zusammenführung):** PLZ `41849` → `Wassenberg` (PLZ-Datei nennt nur Wassenberg). Wassenberg hat in geonames drei Objekte: `2813786` (`P/PPL`, Siedlung), `6557548` (`A/ADM4`, Verwaltungseinheit), `13657485` (`S/FRM`, landwirtschaftlicher Betrieb). Die Zuordnung verwendet die Siedlung `2813786`. `Orsbeck` → `geonames_id 2857049` (`P/PPL`, nur im `dump`). Die Zusammenführung ordnet `41849` dem Ort `Wassenberg` zu; `Orsbeck` bleibt als eigener Ort/Ortsteil erhalten und wird nicht automatisch der PLZ `41849` zugeordnet.

**Gegenbeispiel 1 (Mehrdeutigkeit):** Nennt die PLZ-Datei zu einer PLZ mehrere Ortsnamen oder passen mehrere Orte gleich gut, bleibt die Zeile mit `zuordnung_status = offen` und `ort_id` leer; sie wird nicht geraten.

**Gegenbeispiel 2 (Ort ohne PLZ):** Ein Ort im `dump` ohne PLZ-Zeile in der `zip`-Datei hat keine `ort_plz`-Zeile. Er bleibt über `geonames_id` und Name auffindbar und ist kein Sonderfall im Schema.

**Gegenbeispiel 3 (wiederholter Import):** Ein zweiter Import findet jeden Ort über `ort_quelle` (`quelle`, `quell_schluessel`), behält `ort_id`, aktualisiert Felder und erzeugt keine neuen Zeilen. Eine bestehende `konto`-Zuordnung auf `ort_id` bleibt erhalten.

**Gegenbeispiel 4 (Quellenwechsel):** Ein Ort erhält eine neue `ort_quelle`-Zeile; `ort_id` bleibt; die alte Zuordnung wird mit `gueltig_bis` markiert. `geonames_id` bleibt als Herkunftsnachweis erhalten.

**Gegenbeispiel 5 (Wiederaktivierung):** Eine historische `ort_plz`-Zeile mit `gueltig_bis` wird bei erneutem Quellenauftritt reaktiviert (`gueltig_bis` geleert), ohne neue Zeile und ohne Duplikat.

**Gegenbeispiel 6 (Länderübereinstimmung):** Eine `ort_plz`-Zeile mit Land `AT` wird nicht dem Ort mit Land `DE` zugeordnet; die Zuordnung wird abgewiesen.

**Gegenbeispiel 7 (Verwaltungscode):** `NW` (PLZ-Datei) und `07` (Ortsbestand) werden ohne Eintrag in der versionierten Datendatei nicht als gleich behandelt; die Zuordnung bleibt offen.

**Gegenbeispiel 8 (Objektklasse):** Die PLZ `41849` wird nicht der Verwaltungseinheit `6557548` (`A/ADM4`) und nicht dem Betrieb `13657485` (`S/FRM`) zugeordnet, sondern der Siedlung `2813786` (`P/PPL`).

**Gegenbeispiel 9 (fehlender Quellschlüssel):** Ein neuer Quellschlüssel erzeugt nicht sofort einen neuen Ort; zuerst wird geprüft, ob ein bestehender Ort eindeutig passt. Bei mehrdeutiger Zuordnung entsteht kein neuer Ort; die Quellzeile bleibt offen. Nur wenn kein bestehender Ort passt und die Zuordnung nicht mehrdeutig ist, entsteht ein neuer Ort.

**Gegenbeispiel 10 (Teilimport und Reihenfolge):** Ein Import eines Landes deaktiviert keine Orte eines anderen Landes; ein Import der PLZ-Quelle legt keine neuen `ort`-Objekte an. Nachbarschaften werden erst nach Abschluss aller Gültigkeiten und Deaktivierungen berechnet.

## 12. Abnahme und Gegenprobe (Teil 1)

- Jede Spalte der Tabellen `ort`, `ort_plz`, `ort_nachbar`, `ort_quelle` ist einzeln beschrieben.
- Je Bereich ein Beispiel und ein Gegenbeispiel vorhanden; die belegten echten Beispiele (41849/Wassenberg mit drei Objekten, Orsbeck/2857049) sind enthalten.
- Offene Punkte sind als ORT-01 bis ORT-10 geführt und mit `[ENT]`/`[OFF]` markiert.
- Kein SQL, keine Migration, keine Programmierung.
- Gegenprobe in beide Richtungen erfolgt in WP-01/WP-02: keine Spalte im SQL, die hier fehlt, und keine Spalte hier, die im SQL fehlt.
- **Belegte Zahlen (WP-02, 26.12.2026, DE):** 222.364 Orte, 23.295 `ort_plz`-Zeilen (12.506 `automatisch`, 10.789 `offen`), 4.445.336 `ort_nachbar`-Zeilen. 8 dump-Zeilen (7 `S`, 1 `L`) nennen keinen `feature_code` und werden nicht als Ort übernommen. Einzelheiten im Importprotokoll `docs/ortsimport-protokoll.md`.

---

# Teil 2: Konten, Anmeldung, Sitzungen und Ortszuordnung

## 13. Zweck und Abgrenzung

Dieser Teil definiert die mys-eigene Benutzerverwaltung: Registrierung, Anmeldung, Sitzungen, Ortszuordnung, Rollen und die Vorbereitung für die Einbindung in fremde Projekte mit bestehender Benutzerverwaltung. **Keine personenbezogenen Kontodaten im RWI** (P1, ZM4, E30). Alle Kontotabellen liegen ausschließlich in mys.

**Zwei Betriebsarten:** `eigenstaendig` (mys verwaltet Konto, Passwort und Registrierung) und `wirt` (Einbindung in eine bestehende Benutzerverwaltung des Wirts; kein eigenes Passwort, keine zweite Registrierung). Die Betriebsart steht in `konto.betriebsart`.

**Datensparsamkeit:** Erhoben werden nur E-Mail, Anzeigename, Ort (Land + PLZ oder Ortssuche → `ort_id`) und Passwort-Hash (nur bei `eigenstaendig`). Kein Name, keine Straße, kein Geburtsdatum, kein Standort des Geräts (README § 8.4). Keine IP-Adresse im Klartext.

## 14. Tabelle `konto`

**Zweck:** ein Konto. **Primärschlüssel:** `konto_id`. **Eindeutig:** `email_normalisiert`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `konto_id` | UUIDv7 | Primärschlüssel, nicht leer | unveränderliche interne Kontokennung | einmalig erzeugt; bleibt bei Namensänderung, Wohnortwechsel, Sperre und Löschung erhalten; keine Ableitung aus E-Mail oder Namen; **pseudonym, nicht anonym** — eine UUID allein garantiert keine Anonymität |
| `betriebsart` | Text | nicht leer | `eigenstaendig` oder `wirt` | `eigenstaendig`: mys verwaltet Konto, Passwort und Registrierung; `wirt`: Einbindung in eine bestehende Benutzerverwaltung des Wirts, kein eigenes Passwort, keine zweite Registrierung |
| `email` | Text | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist und `betriebsart = eigenstaendig` | E-Mail-Adresse | datensparsam; Anzeige und Kontakt; bei `wirt` optional; bei `geloescht` geleert |
| `email_normalisiert` | Text | eindeutig nur für lokale Konten (`betriebsart = eigenstaendig`), soweit nicht leer; nicht leer, solange `zustand` nicht `geloescht` ist und `betriebsart = eigenstaendig` | normalisierte E-Mail für Anmeldung und Eindeutigkeit | Kleinschreibung; doppelte E-Mail wird abgewiesen (M02); Eindeutigkeit nur für lokale Konten; bei `wirt` optional; bei `geloescht` geleert |
| `email_bestaetigt_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der E-Mail-Bestätigung | leer = noch nicht bestätigt; bei `wirt` leer; bei `geloescht` geleert |
| `anzeigename` | Text | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist | änderbarer Anzeigename | änderbar; `konto_id` bleibt; keine Personennamen in Adressen (ZM6); bei `geloescht` geleert |
| `passwort_hash` | Text | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist und `betriebsart = eigenstaendig` | Hash des Passworts | etabliertes ASP.NET-Core-Verfahren (z. B. `PasswordHasher`); kein Klartext, kein eigenes Krypto-Verfahren; bei `wirt` leer; bei `geloescht` geleert |
| `passwort_geaendert_am` | Zeitpunkt | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist und `betriebsart = eigenstaendig` | Zeitpunkt der letzten Passwortänderung | für Nachvollziehbarkeit; bei `wirt` leer; bei `geloescht` geleert |
| `sicherheits_stempel` | Text | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist | Stempel zur Invalidierung von Sitzungen | etabliertes ASP.NET-Core-Verfahren (z. B. `SecurityStamp`); wird bei Passwort-Reset und Sperre erneuert; bei `wirt` kann der Wirt die Invalidierung steuern; bei `geloescht` geleert |
| `ort_id` | UUIDv7 | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist | Wohnort des Kontos | Fremdverweis auf `ort`; ohne Ortswahl kein Abschluss (M02); Wohnortwechsel ändert nur `ort_id`, nicht `konto_id`; bei `geloescht` geleert |
| `ortszugehoerigkeit_status` | Text | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist | `unbestaetigt`, `bestaetigt` oder `abgelehnt` | Nachbar ist ein Konto mit `bestaetigt` (README § 8.1); Bestätigung über `konto_bestaetigung`; bei `geloescht` geleert |
| `zustand` | Text | nicht leer | `aktiv`, `gesperrt` oder `geloescht` | Sperre und Löschung siehe § 20 |
| `gesperrt_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Sperre | nur bei `zustand = gesperrt`; bei `geloescht` geleert |
| `sperrgrund` | Text | leer erlaubt | Grund der Sperre | nur für Moderation sichtbar (M26); bei `geloescht` geleert |
| `geloescht_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Kontolöschung | nur bei `zustand = geloescht` |
| `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Registrierung | für Nachvollziehbarkeit |
| `zuletzt_angemeldet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der letzten erfolgreichen Anmeldung | für Nachvollziehbarkeit; kein „zuletzt online“ in der Oberfläche (M19); bei `geloescht` geleert |
| `benachrichtigungen_gesehen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt, bis zu dem die Hinweiszeile „Neu seit deinem letzten Besuch“ gelesen ist | Schwelle für neue Beiträge; leer = `erstellt_am` des Kontos; bei `geloescht` geleert (E-MYS-160) |

**Schlüssel und Eindeutigkeit:** `konto_id` ist Primärschlüssel. `email_normalisiert` ist eindeutig, soweit nicht leer; eine doppelte E-Mail wird abgewiesen (M02). `anzeigename` ist änderbar und nicht eindeutig.

**Gültigkeit:** Ein Konto bleibt bestehen, bis es gelöscht wird. Eine Sperre ändert `zustand`, nicht `konto_id`.

**Löschfolge:** Bei Kontolöschung wird `zustand = geloescht`, `geloescht_am` gesetzt; alle personenbezogenen Felder (`email`, `email_normalisiert`, `anzeigename`, `passwort_hash`, `passwort_geaendert_am`, `sicherheits_stempel`, `email_bestaetigt_am`, `ort_id`, `ortszugehoerigkeit_status`, `gesperrt_am`, `sperrgrund`, `zuletzt_angemeldet_am`, `benachrichtigungen_gesehen_am`) werden geleert; `sitzung`, `konto_bestaetigung`, `konto_rolle` und `konto_extern` werden gelöscht. `konto_id`, `zustand`, `geloescht_am` und `erstellt_am` bleiben. Das ist **Pseudonymisierung**, keine Anonymisierung: `konto_id` allein garantiert keine Anonymität, weil Verknüpfungen zu widerrufenen Beiträgen und Kontext eine Re-Identifikation ermöglichen können. Echte Anonymisierung liegt erst vor, wenn die identifizierenden Verknüpfungen **tatsächlich entfernt** sind; der bloße Ablauf einer Frist genügt nicht (KONTO-02). Öffentliche Beiträge werden nach ZM5 widerrufen und ihr Text gelöscht; private Nachrichten verschwinden ganz (README § 8.4).

## 15. Tabelle `konto_bestaetigung`

**Zweck:** laufende Bestätigungen für E-Mail, Passwort-Reset und Ortszugehörigkeit. **Primärschlüssel:** `bestaetigung_id`. **Eindeutig:** `token_hash`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `bestaetigung_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `konto_id` | UUIDv7 | nicht leer | Verweis auf `konto` | Fremdverweis |
| `ort_id` | UUIDv7 | leer erlaubt; bei Zweck `ortszugehoerigkeit` nicht leer | zu bestätigender Ort | Fremdverweis auf `ort`; bindet die Ortsbestätigung an die `ort_id`; bei Wohnortwechsel werden alte Bestätigungen ungültig |
| `zweck` | Text | nicht leer | `email_bestaetigung`, `passwort_reset` oder `ortszugehoerigkeit` | steuert die Verwendung |
| `weg` | Text | leer erlaubt | Weg der Bestätigung | bei Ortszugehörigkeit: `buergschaft`, `postkarte`, `muendlich` (README § 8.2); bei E-Mail/Passwort: `email`; Wohnortwechsel und Registrierung legen die Ortsbestätigung **ohne** Weg an, die vier Nachweiswege bleiben unverändert |
| `token_hash` | Text | eindeutig, leer erlaubt | Hash des Bestätigungs-Tokens | Token nie im Klartext; bei Ortszugehörigkeit ggf. leer, wenn der Weg ohne Token läuft |
| `kennzeichen` | Text | leer erlaubt | Kennzeichen für Postkarte oder Bürgschaft | nur für den jeweiligen Weg |
| `gueltig_bis` | Zeitpunkt | nicht leer | Frist der Bestätigung | abgelaufene Bestätigungen sind ungültig |
| `verbraucht_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Verwendung | einmalig verwendbar; danach ungültig |
| `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anlage | für Nachvollziehbarkeit |
| `hinweis` | Text | leer erlaubt | ergänzender Hinweis | z. B. Kandidaten bei offener Ortszuordnung |

**Eindeutigkeit und Wiederholung:** Ein neuer Bestätigungs-Token für denselben Zweck macht den alten ungültig (`gueltig_bis` setzen oder `verbraucht_am` setzen). Ein Token ist einmalig verwendbar. Die Bestätigung der Ortszugehörigkeit ist an `konto_id` und `ort_id` gebunden; bei Wohnortwechsel werden alte Bestätigungen für `ortszugehoerigkeit` ungültig (`gueltig_bis` oder `verbraucht_am` setzen) und eine neue Bestätigung mit der neuen `ort_id` angelegt.

**Löschfolge:** Bestätigungen werden bei Kontolöschung gelöscht; abgelaufene oder verbrauchte Bestätigungen können nach einer Frist entfernt werden.

## 16. Tabelle `sitzung`

**Zweck:** angemeldete Sitzungen je Gerät. **Primärschlüssel:** `sitzung_id`. **Eindeutig:** `schluessel_hash`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `sitzung_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung der Sitzung | beim Anlegen einmalig erzeugt |
| `konto_id` | UUIDv7 | nicht leer | Verweis auf `konto` | Fremdverweis |
| `schluessel_hash` | Text | eindeutig, nicht leer | Hash des Sitzungsschlüssels | Sitzungsschlüssel nie im Klartext; etabliertes ASP.NET-Core-Verfahren (z. B. Cookie-Authentifizierung, HttpOnly, Secure, SameSite) |
| `geraet_kennung` | Text | leer erlaubt | pseudonyme Gerätekennung | datensparsam; keine IP im Klartext; dient der Anzeige und dem gezielten Abmelden |
| `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anmeldung | für Nachvollziehbarkeit |
| `zuletzt_gesehen_am` | Zeitpunkt | nicht leer | letzter Zugriff | für Nachvollziehbarkeit |
| `gueltig_bis` | Zeitpunkt | nicht leer | Frist der Sitzung | abgelaufene Sitzungen sind ungültig |
| `widerrufen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Abmeldung | gesetzt = Sitzung ungültig |
| `widerrufen_grund` | Text | leer erlaubt | Grund der Abmeldung | z. B. `abgemeldet`, `passwort_reset`, `sperre`, `kontoloeschung` |

**Mehrere Geräte:** Ein Konto kann mehrere gleichzeitig gültige Sitzungen haben. Jede Sitzung hat einen eigenen `schluessel_hash` und eine eigene `sitzung_id`. Gezieltes Abmelden einzelner Geräte setzt `widerrufen_am` für die gewählte Sitzung; andere Sitzungen bleiben gültig.

**Rechtewechsel:** Nach Abmeldung, Sitzungsende, Sperre oder Kontowechsel wird die Sitzung ungültig; die Oberfläche bereinigt lokale Anzeigen (README § 3.8, M45). Eine Echtzeitverbindung ist kein Zugriffsrecht (V4).

**Löschfolge:** Sitzungen werden bei Kontolöschung gelöscht; abgelaufene oder widerrufene Sitzungen können nach einer Frist entfernt werden.

## 17. Tabellen `rolle` und `konto_rolle`

**Zweck:** Rechte und Rollen. **`rolle`:** Primärschlüssel `rolle_id`, eindeutig `name`. **`konto_rolle`:** Primärschlüssel `(konto_id, rolle_id, gueltig_von)`.

| Tabelle | Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|---|
| `rolle` | `rolle_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `rolle` | `name` | Text | eindeutig, nicht leer | Rollenname | z. B. `moderator`, `hueter`, `betreiber`; genaue Liste offen (KONTO-01) |
| `rolle` | `beschreibung` | Text | leer erlaubt | Beschreibung der Rolle | für Anzeige und Verwaltung |
| `konto_rolle` | `konto_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Verweis auf `konto` | Fremdverweis |
| `konto_rolle` | `rolle_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Verweis auf `rolle` | Fremdverweis |
| `konto_rolle` | `gueltig_von` | Zeitpunkt | Teil des Primärschlüssels, nicht leer | Beginn der Rollenzuordnung | beim Anlegen gesetzt |
| `konto_rolle` | `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Rollenzuordnung; leer = aktiv | bei Entzug gesetzt |

**Nachbar-Eigenschaft:** „Nachbar“ ist keine gespeicherte Rolle, sondern ergibt sich aus `konto.ortszugehoerigkeit_status = bestaetigt` und `konto.ort_id` (README § 8.1). „Gast“ ist kein Konto. Die Rechte werden bei jedem Zugriff geprüft (V4).

**Löschfolge:** `konto_rolle` wird bei Kontolöschung gelöscht; `rolle` bleibt als Stammdaten erhalten.

## 18. Tabelle `konto_extern`

**Zweck:** Vorbereitung für die Einbindung in fremde Projekte mit bereits bestehender Benutzerverwaltung. **Primärschlüssel:** `konto_extern_id`. **Eindeutig:** `(quelle, externe_kennung)` für aktive Zuordnungen.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `konto_extern_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `konto_id` | UUIDv7 | nicht leer | Verweis auf `konto` | Fremdverweis; mys-interne Kennung bleibt maßgeblich |
| `quelle` | Text | nicht leer | Name der fremden Benutzerverwaltung | z. B. `buergerlobby`, `mys` |
| `externe_kennung` | Text | nicht leer | Kennung in der fremden Verwaltung | keine personenbezogenen Daten im RWI; nur in mys |
| `gueltig_von` | Zeitpunkt | nicht leer | Beginn der Zuordnung | beim Anlegen gesetzt |
| `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Zuordnung; leer = aktiv | bei Trennung gesetzt |

**Naht:** Die Anbindung erfolgt über eine Schnittstelle im Core (z. B. `IKontoQuelle`), die eine externe Kennung auf eine mys-`konto_id` abbildet. Die mys-interne `konto_id` bleibt unveränderlich; die externe Kennung ist optional. Ein fremdes Projekt kann seine Benutzerverwaltung anbinden, ohne die mys-Datenstruktur zu ändern. Bei `betriebsart = wirt` authentifiziert der Wirt; mys prüft die externe Kennung und die Rechte. Die Identität extern verwalteter Konten liegt in `(quelle, externe_kennung)`, nicht in der E-Mail. **Keine automatische Zusammenführung über gleiche E-Mail:** Eine externe Kennung wird nur explizit mit einer `konto_id` verknüpft; gleiche E-Mail-Adressen führen nicht automatisch zur Zusammenführung. Die Rechteprüfung bleibt bei mys (V4). Die genaue Schnittstelle ist offen (KONTO-05).

**Löschfolge:** `konto_extern` wird bei Kontolöschung gelöscht.

## 19. Suchwege, Indizierung, Eindeutigkeit und stabile Sortierung (Teil 2)

| Suchweg | Zweck | Zugriff | Suchindex (fachlich) |
|---|---|---|---|
| Anmeldung | Konto zu E-Mail finden | `konto` | `konto(email_normalisiert)` |
| Sitzung | Sitzung zu Sitzungsschlüssel finden | `sitzung` | `sitzung(schluessel_hash)` |
| Sitzungen je Konto | Geräte eines Kontos anzeigen | `sitzung` | `sitzung(konto_id, erstellt_am)` |
| Bestätigung | Bestätigung zu Token finden | `konto_bestaetigung` | `konto_bestaetigung(token_hash)`; `konto_bestaetigung(konto_id, zweck)` |
| Rollen | Rollen eines Kontos | `konto_rolle` | `konto_rolle(konto_id, gueltig_bis)` |
| Externe Kennung | Konto zu fremder Kennung | `konto_extern` | `konto_extern(quelle, externe_kennung)` |
| Nachbarn eines Ortes | Konten mit bestätigter Ortszugehörigkeit | `konto` | `konto(ort_id, ortszugehoerigkeit_status)` |

**Eindeutigkeit wiederholter Aufträge:** Doppelte E-Mail wird abgewiesen (M02). Ein Bestätigungs-Token ist einmalig verwendbar; ein neuer Token für denselben Zweck macht den alten ungültig. Eine Sitzung wird über `sitzung_id` gezielt widerrufen; andere Sitzungen bleiben. Ein Wohnortwechsel ändert `konto.ort_id`, nicht `konto_id`; die Ortsbestätigung wird neu angelegt.

**Stabile Sortierung:** Sitzungsliste nach `erstellt_am` absteigend, dann `sitzung_id`; Rollen nach `name`; Bestätigungen nach `erstellt_am` absteigend; Konten eines Ortes nach `anzeigename`, dann `konto_id`.

## 20. Abläufe (fachlich)

**Registrierung (datensparsam):** Bei `betriebsart = eigenstaendig`: E-Mail, Passwort (zweimal), Anzeigename, Ort (Land + PLZ oder Ortssuche über Name/geonames-Kennung → `ort_id`); auch Länder ohne PLZ sind möglich. Ohne Ortswahl kein Abschluss (M02). Doppelte E-Mail wird abgewiesen. Passwort wird mit etabliertem ASP.NET-Core-Verfahren gehasht. E-Mail-Bestätigung wird angelegt (`konto_bestaetigung`, Zweck `email_bestaetigung`). Der Status der Ortszugehörigkeit ist zunächst `unbestaetigt`; Schreiben ist erst nach Bestätigung erlaubt (M03, README § 8.1). Bei `betriebsart = wirt`: keine zweite Registrierung; das Konto wird über die Wirtsverwaltung angelegt oder explizit verknüpft; kein lokales Passwort; E-Mail optional, Identität über Quelle und externe Kennung.

**Anmeldung:** Bei `betriebsart = eigenstaendig`: E-Mail + Passwort; Prüfung gegen `passwort_hash`. Bei `betriebsart = wirt`: Authentifizierung über den Wirt; mys prüft die externe Kennung und die Rechte; E-Mail nicht erforderlich. Bei Erfolg wird eine `sitzung` mit eigenem `schluessel_hash` und `geraet_kennung` angelegt. Mehrere Sitzungen je Konto sind erlaubt. Bei `zustand = gesperrt` oder `geloescht` wird die Anmeldung abgewiesen.

**E-Mail-Bestätigung:** Token wird als Hash in `konto_bestaetigung` gespeichert; Bestätigung setzt `email_bestaetigt_am` und `verbraucht_am`. Abgelaufene oder verbrauchte Token sind ungültig.

**Passwort zurücksetzen:** Über `konto_bestaetigung` (Zweck `passwort_reset`); Token einmalig verwendbar; nach Erfolg wird `passwort_hash` aktualisiert, `sicherheits_stempel` erneuert und alle Sitzungen werden widerrufen (`widerrufen_grund = passwort_reset`). Der Nutzer meldet sich neu an.

**Wohnortwechsel:** `konto.ort_id` wird auf den neuen Ort gesetzt; `konto_id` bleibt; `ortszugehoerigkeit_status` wird auf `unbestaetigt` gesetzt; alte Bestätigungen für `ortszugehoerigkeit` werden ungültig (`gueltig_bis` oder `verbraucht_am` setzen); eine neue Bestätigung (`konto_bestaetigung`, Zweck `ortszugehoerigkeit`, neue `ort_id`) wird angelegt. Bisherige Beiträge bleiben mit `konto_id` verknüpft. Die Ortszuordnung verweist auf `ort_id`, nicht auf PLZ; PLZ-Änderungen im Katalog verlieren die Zuordnung nicht.

**Gezieltes Abmelden einzelner Geräte:** `sitzung.widerrufen_am` für die gewählte Sitzung setzen; andere Sitzungen bleiben gültig. Abmelden aller Geräte setzt alle Sitzungen des Kontos auf widerrufen.

**Kontosperrung:** `konto.zustand = gesperrt`, `gesperrt_am`, `sperrgrund`; alle Sitzungen werden widerrufen (`widerrufen_grund = sperre`); neue Anmeldungen werden abgewiesen. Inhalte bleiben, bis eine Löschung erfolgt (M26).

**Kontolöschung:** `konto.zustand = geloescht`, `geloescht_am`; personenbezogene Felder werden geleert; Sitzungen, Bestätigungen, Rollen und externe Zuordnungen werden gelöscht; `konto_id` bleibt pseudonym bis zur Aufbewahrungsfrist (KONTO-02). Eine UUID allein ist keine Anonymität; echte Anonymisierung erst nach tatsächlicher Entfernung aller identifizierenden Verknüpfungen; Fristablauf allein genügt nicht. Öffentliche Beiträge werden nach ZM5 widerrufen und ihr Text gelöscht; private Nachrichten verschwinden ganz.

**Rechte und Rollen:** Rollen werden über `rolle` und `konto_rolle` vergeben; die Nachbar-Eigenschaft ergibt sich aus der bestätigten Ortszugehörigkeit. Die Rechteprüfung erfolgt bei jedem Zugriff (V4). Die genaue Rollenliste ist offen (KONTO-01).

**Einbindung in fremde Projekte:** Über `konto_extern` und die Naht `IKontoQuelle` kann eine bestehende Benutzerverwaltung angebunden werden. Die mys-interne `konto_id` bleibt maßgeblich; die externe Kennung ist optional. Keine automatische Zusammenführung über gleiche E-Mail; die Verknüpfung erfolgt explizit. Keine personenbezogenen Kontodaten im RWI.

## 21. Löschfolgen und Datenschutz (Teil 2)

- **Konto löschen:** personenbezogene Felder leeren; Sitzungen, Bestätigungen, Rollen und externe Zuordnungen löschen; `konto_id` pseudonym bis zur Frist erhalten; Beiträge nach ZM5 widerrufen und Text löschen; private Nachrichten: Text entfernen; Platzhalter mit Pflichtverweis bleibt; bei späterer Entfernung des pseudonymen Kontos neutral umstellen oder löschen; keine Frist erfunden. Pseudonymisierung und Anonymisierung unterscheiden: `konto_id` allein ist keine Anonymität; echte Anonymisierung erst nach tatsächlicher Entfernung aller identifizierenden Verknüpfungen; Fristablauf allein genügt nicht.
- **Konto sperren:** Sitzungen widerrufen; Anmeldung abweisen; Inhalte bleiben bis zur Löschung.
- **Sitzung abmelden:** `widerrufen_am` setzen; andere Sitzungen bleiben.
- **Passwort-Reset:** `passwort_hash` und `sicherheits_stempel` erneuern; alle Sitzungen widerrufen.
- **Keine Kontodaten im RWI:** `konto`, `konto_bestaetigung`, `sitzung`, `rolle`, `konto_rolle`, `konto_extern` liegen nur in mys; keine Indexkarte für Konten; `meta_owner` im RWI enthält keine personenbezogene Benutzerkennung (E30).

## 22. Beispiele und Gegenbeispiele (Teil 2)

**Beispiel:** Registrierung mit E-Mail, Anzeigename, Ort (Land + PLZ oder Ortssuche → `ort_id`), Passwort; E-Mail-Bestätigung; Anmeldung auf zwei Geräten (zwei `sitzung`-Zeilen); gezieltes Abmelden eines Geräts (`widerrufen_am` nur für diese Sitzung); Wohnortwechsel (`konto.ort_id` neu, `konto_id` bleibt, neue Ortsbestätigung); Kontolöschung (personenbezogene Felder geleert, `konto_id` pseudonym erhalten).

**Gegenbeispiel 1 (doppelte E-Mail):** Eine zweite Registrierung mit derselben normalisierten E-Mail wird abgewiesen (M02).

**Gegenbeispiel 2 (falsches Passwort):** Anmeldung mit falschem Passwort wird abgewiesen; es entsteht keine Sitzung.

**Gegenbeispiel 3 (Abmelden):** Nach `widerrufen_am` ist die Sitzung ungültig; andere Sitzungen desselben Kontos bleiben gültig.

**Gegenbeispiel 4 (Wohnortwechsel):** Der Wechsel ändert `konto.ort_id`, nicht `konto_id`; bisherige Beiträge bleiben zugeordnet; die Ortszugehörigkeit ist bis zur neuen Bestätigung `unbestaetigt`.

**Gegenbeispiel 5 (Kontolöschung):** Nach der Löschung sind E-Mail, Anzeigename und Passwort-Hash entfernt; Sitzungen und Bestätigungen sind gelöscht; `konto_id` bleibt pseudonym bis zur Frist; keine Kontodaten im RWI.

**Gegenbeispiel 6 (Sperre):** Ein gesperrtes Konto kann sich nicht anmelden; bestehende Sitzungen sind widerrufen; Inhalte bleiben bis zur Löschung.

**Gegenbeispiel 7 (externe Konten):** Ein Konto mit `betriebsart = wirt` hat kein lokales Passwort und keine zweite Registrierung; die Anmeldung erfolgt über den Wirt. Die E-Mail ist optional; die Identität liegt in `konto_extern` (Quelle + externe Kennung).

**Gegenbeispiel 8 (keine E-Mail-Zusammenführung):** Eine externe Kennung mit derselben E-Mail wie ein lokales Konto wird nicht automatisch zusammengeführt; die Verknüpfung muss explizit erfolgen.

**Gegenbeispiel 9 (Ortsbestätigung an `ort_id`):** Eine Bestätigung für Ort A gilt nicht für Ort B; ein Wohnortwechsel macht die alte Bestätigung ungültig.

**Gegenbeispiel 10 (Land ohne PLZ):** Ein Konto in einem Land ohne Postleitzahlen wählt den Ort über Name/geonames-Kennung; die Registrierung ist möglich.

**Gegenbeispiel 11 (Pseudonymisierung/Anonymisierung):** Nach Kontolöschung bleibt `konto_id` pseudonym; eine UUID allein ist keine Anonymität; echte Anonymisierung erst nach tatsächlicher Entfernung aller identifizierenden Verknüpfungen; Fristablauf allein genügt nicht.

## 23. Offene Punkte (Teil 2)

| Nr. | Punkt | Stand | Empfehlung | Blockiert |
|---|---|---|---|---|
| KONTO-01 | Genaue Rollenliste (Moderator, Hüter, Betreiber; E14) | `[OFF]` | Rollen als Stammdaten; Nachbar aus bestätigter Ortszugehörigkeit ableiten | WP-03, WP-05a |
| KONTO-02 | Aufbewahrungsfrist für pseudonyme `konto_id` nach Löschung | `[ENT]` | Keine Frist im Programm; Löschung leert personenbezogene Felder, löscht `sitzung`, `konto_bestaetigung`, `konto_rolle`, `konto_extern`, `konto_id` bleibt pseudonym; Frist ist Betreiberkonfiguration (WP-09), Fristablauf allein bewirkt keine Anonymisierung | WP-03, WP-09 |
| KONTO-03 | Passwort-Richtlinie und Schutz vor Fehlversuchen | `[ENT]` | Kern-Passwort mindestens 12 Zeichen, keine erzwungenen Zeichenklassen, nie Klartext; Drosselung netzseitig in MYS-03-03, kein Sperrzähler im Kern | WP-03 |
| KONTO-04 | E-Mail-Versandweg (Bestätigung, Passwort-Reset) | `[ENT]` | Nur Versandnaht im Kern; Klartext-Token genau einmal an die Naht; SMTP-Zugang als Betreiberkonfiguration (WP-09), kein Versand an Dritte | WP-03 |
| KONTO-05 | Schnittstelle `IKontoQuelle` für fremde Benutzerverwaltung | `[OFF]` | Naht im Core; `konto_extern` als Abbildung | WP-03, WP-07 |
| KONTO-06 | Datensparsame Gerätekennung | `[ENT]` | Aufrufer liefert Gerätekennung; Kern speichert gekürzten SHA-256-Wert; keine IP, keine Rohdaten | WP-03 |

## 24. Abnahme und Gegenprobe (Teil 2)

- Jede Spalte der Tabellen `konto`, `konto_bestaetigung`, `sitzung`, `rolle`, `konto_rolle`, `konto_extern` ist einzeln beschrieben.
- Je Bereich ein Beispiel und ein Gegenbeispiel vorhanden.
- Betriebsarten, externe Konten, Ortsbestätigung an `ort_id`, Länder ohne PLZ sowie Pseudonymisierung/Anonymisierung sind beschrieben und mit Gegenbeispielen belegt.
- Offene Punkte sind als KONTO-01 bis KONTO-06 geführt; KONTO-02, KONTO-03, KONTO-04 und KONTO-06 sind mit `[ENT]` entschieden, KONTO-01 und KONTO-05 mit `[OFF]` markiert.
- Kein SQL, keine Migration, keine Programmierung.
- Keine personenbezogenen Kontodaten im RWI.
- Gegenprobe in beide Richtungen erfolgt in WP-01/WP-03: keine Spalte im SQL, die hier fehlt, und keine Spalte hier, die im SQL fehlt.

**Nächste Teile (nicht in diesem Durchgang):** Gespräche und Initiativen.

---

# Teil 3: Öffentliche Beiträge, Antworten, Themen, Hilfegesuche und Termine

## 25. Zweck und Abgrenzung

Dieser Teil definiert öffentliche Beiträge, Antworten, Themen, Hilfegesuche und Termine samt Zuständen. **Keine privaten Nachrichten und keine Gruppen** in diesem Durchgang; Initiative, Gruppenraum und interne Terminabstimmung folgen in einem späteren Teil. **Keine personenbezogenen Benutzerkennungen im RWI** (E30); die Verfasserzuordnung liegt ausschließlich in mys.

**Veröffentlichungsreihenfolge (E29):** Ein Beitrag wird zuerst dauerhaft in mys gesichert, dann indexiert, anschließend veröffentlicht und erst danach löst der Dienst den SignalR-Hinweis aus. Wiederholungen erzeugen keine Duplikate. Die Unsichtbarkeit noch nicht veröffentlichter Beiträge gewährleistet mys; der RWI wird nicht als Garant dafür vorausgesetzt (ZM2).

**Trennung der Zeiten:** `veroeffentlicht_am` ist der Zeitpunkt der Veröffentlichung; `beginn_am`/`ende_am` sind die Terminzeit. Beide werden getrennt geführt. Termine werden in UTC gespeichert und mit einer IANA-Zeitzone angezeigt.

## 26. Tabelle `beitrag`

**Zweck:** öffentlicher Beitrag, Antwort oder Ausgangspunkt für Hilfegesuch/Termin. **Primärschlüssel:** `beitrag_id`. **Eindeutig:** `(idempotenz_schluessel)` für den Vorgang `anlegen` bei aktiven Beiträgen; für gelöschte/widerrufene Beiträge kurzlebiger Idempotenz-Nachweis (IDEMPOTENZ-01, nur während der Schutzfrist); `rwi_kennung` (soweit nicht leer).

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `beitrag_id` | UUIDv7 | Primärschlüssel, nicht leer | stabile interne Beitragskennung | einmalig erzeugt; unveränderlich; keine Ableitung aus Adresse, Name oder RWI-Kennung |
| `verfasser_konto_id` | UUIDv7 | leer erlaubt; nicht leer, solange `zustand` nicht `widerrufen` und nicht `geloescht` ist | Verfasser | Fremdverweis auf `konto`; nur in mys; im RWI keine personenbezogene Kennung (E30); bei `widerrufen` und `geloescht` leer (M09); bei Kontolöschung entfernt |
| `ort_id` | UUIDv7 | nicht leer | Ort des Beitrags | Fremdverweis auf `ort`; Anker des Ortes |
| `art` | Text | nicht leer; Standard `nicht_bestimmt` | Art des Beitrags | `nicht_bestimmt` = keine Art gewählt (Standard, `[ENT]` E-MYS-139); die acht bisherigen Arten (Nachricht, Frage, Gesuch, Biete, Verschenke, Termin, Warnung, Verloren/Gefunden) bleiben gültig; Liste weich, der Dienst prüft keine feste Liste (E11, BEITRAG-03) |
| `ort_nennung` | Text | leer erlaubt | freiwillige Ortsangabe für die Anzeige | 1–120 Zeichen nach Trim; unabhängig von `ort_id` (Anker = Heimatort des Verfassers, E-MYS-36); `[ENT]` E-MYS-139 |
| `geo_lat` | Dezimalgrad | leer erlaubt; nur zusammen mit `geo_lon` | freiwilliger Standort (Breite) | −90..90; aus Browser-Ortung oder Eingabe; `[ENT]` E-MYS-139 |
| `geo_lon` | Dezimalgrad | leer erlaubt; nur zusammen mit `geo_lat` | freiwilliger Standort (Länge) | −180..180; aus Browser-Ortung oder Eingabe; `[ENT]` E-MYS-139 |
| `zeitpunkt_am` | Zeitpunkt | leer erlaubt | die „Zeit" des Aushangs | in UTC gespeichert; getrennt von `veroeffentlicht_am` und Terminzeiten; zulässiger Bereich 2000-01-01 bis 2100-01-01; `[ENT]` E-MYS-139 |
| `text` | Text | leer erlaubt; nicht leer, solange `zustand` nicht `widerrufen` und nicht `geloescht` ist | Beitragstext | 10–2.000 Zeichen; bei Widerruf/Löschung geleert (ZM5) |
| `elternbeitrag_id` | UUIDv7 | leer erlaubt | Elternbeitrag einer Antwort | Fremdverweis auf `beitrag`; eine Antwort auf eine Antwort ist möglich; `beitrag_id` bleibt stabil |
| `zustand` | Text | nicht leer | `entwurf`, `unveroeffentlicht`, `veroeffentlicht`, `widerrufen` oder `geloescht` | Zustandsübergänge siehe § 30 |
| `veroeffentlichungs_status` | Text | nicht leer | `nicht_indexiert`, `indexiert`, `veroeffentlicht` oder `fehlgeschlagen` | bildet die E29-Veröffentlichungsschritte ab; Widerruf getrennt über `widerruf_status`; Abgleichlauf siehe § 32 |
| `veroeffentlicht_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Veröffentlichung (sichtbar) | getrennt von Terminzeit; bei `veroeffentlicht` gesetzt |
| `bearbeitet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der letzten Bearbeitung | `beitrag_id` und `rwi_kennung` bleiben |
| `widerrufen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Widerrufs | bei `zustand = widerrufen` gesetzt |
| `geloescht_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der endgültigen Löschung | bei `zustand = geloescht` gesetzt |
| `rwi_kennung` | Text | eindeutig, soweit nicht leer | UUIDv5 der Adresse (Indexkarte) | technische Kennung; keine personenbezogene Kennung (E30); bleibt bei Bearbeitung |
| `rwi_adresse` | Text | leer erlaubt | Permalink der Beitragsseite | unveränderlich; aus der Heimatadresse gebildet (A1–A5) |
| `rwi_veroeffentlicht_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Indexkarte | für Nachvollziehbarkeit |
| `rwi_widerrufen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des RWI-Widerrufs | für Nachvollziehbarkeit |
| `widerruf_status` | Text | nicht leer | `nicht_erforderlich`, `ausstehend`, `bestaetigt` oder `fehlgeschlagen` | getrennt von `veroeffentlichungs_status`; bei Widerruf `ausstehend`, nach bestätigtem RWI-Widerruf `bestaetigt` |
| `idempotenz_schluessel` | Text | zufällig, global eindeutig für `anlegen`; bei `widerrufen`/`geloescht` leer, sonst Pflicht | Schlüssel je Anlegeauftrag | wiederholbare Veröffentlichung ohne Duplikate; ein zweiter Anlegeversuch mit demselben Inhalt findet denselben Beitrag; abweichender Inhalt ist ein Konflikt (409); derselbe Schlüssel bei einem anderen Konto liefert keinen fremden Beitrag |
| `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anlage | für Nachvollziehbarkeit |
| `zuletzt_geaendert_am` | Zeitpunkt | nicht leer | Zeitpunkt der letzten Änderung | für Abgleich und Nachvollziehbarkeit |

**Schlüssel und Eindeutigkeit:** `beitrag_id` ist Primärschlüssel. `idempotenz_schluessel` ist für `anlegen` global eindeutig; nur dasselbe berechtigte Konto erhält bei gleichem Inhalt den bestehenden Beitrag; abweichender Inhalt ist ein Konflikt; derselbe Schlüssel bei einem anderen Konto liefert keinen fremden Beitrag. `rwi_kennung` ist eindeutig, soweit nicht leer. `(ort_id, veroeffentlicht_am, beitrag_id)` ist der Suchweg des Ortstreffpunkts.

**Wiederholungsschutz nach Entfernen der Verfasserzuordnung (IDEMPOTENZ-01):** Beim ersten Widerruf oder Löschen gleichzeitig mit Text und Verfasserzuordnung den aktiven Anlegeschlüssel aus `beitrag` entfernen und als befristeten Nachweis sichern. Die Reservierung gilt durchgehend über beide Bestände, auch bei gleichzeitigen Anfragen. Keine Verlängerung bei Wiederholung. Während der Schutzfrist liefert derselbe Schlüssel nur einen neutralen Konflikt (409), weder Beitragskennung noch neuen Beitrag. Nach Ablauf automatisch bereinigen; danach kein garantierter Wiederholungsschutz. Der Nachweis ist unabhängig vom ausstehenden RWI-Widerruf.

**Tabelle `anlege_schutz`** – ausschließlich für bereits entfernte Anlegeaufträge, ohne Inhalts- oder Kontoverweis.

| Spalte | Typ | Bedingung | Zweck | Regel |
|---|---|---|---|---|
| `idempotenz_schluessel` | Text | Primärschlüssel | gesperrte Anlegekennung | zufällig, keine Personendaten |
| `gueltig_bis` | Zeitpunkt | nicht leer | Ablauf in UTC | Erstentfernung plus Frist aus IDEMPOTENZ-01; Suchindex für Bereinigung |

**Löschfolge:** Bei Widerruf wird `zustand = widerrufen`, `widerrufen_am` gesetzt; `text` und `verfasser_konto_id` werden gemäß M09 entfernt; `widerruf_status = ausstehend`; der RWI-Widerruf wird nachgeholt; nach Bestätigung `widerruf_status = bestaetigt` und `rwi_widerrufen_am` gesetzt. Die RWI-Karte trägt keine personenbezogene Kennung (E30). Bei endgültiger Löschung wird `zustand = geloescht`, `geloescht_am` gesetzt; `text` und `verfasser_konto_id` werden geleert; `widerruf_status` bleibt erkennbar, bis der Widerruf bestätigt ist. Antworten bleiben erhalten; der gelöschte Elternbeitrag wird durch einen neutralen Platzhalter ersetzt, ohne Text oder Verfasser des gelöschten Beitrags (BEITRAG-01 entschieden).

## 28. Tabelle `hilfegesuch`

**Zweck:** Stand eines Hilfegesuchs (M34). **Primärschlüssel:** `hilfegesuch_id`. **Eindeutig:** `beitrag_id` (je Beitrag höchstens ein Hilfegesuch).

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `hilfegesuch_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `beitrag_id` | UUIDv7 | eindeutig, nicht leer | Bezug zum Aushang | Fremdverweis auf `beitrag` |
| `suchende_konto_id` | UUIDv7 | nicht leer | suchende Person | Fremdverweis auf `konto`; nur in mys |
| `stand` | Text | nicht leer | `gesucht`, `hilfe_gefunden` oder `erledigt` | nur `gesucht` erscheint in der offenen Liste (M34) |
| `eroeffnet_am` | Zeitpunkt | nicht leer | Zeitpunkt der Eröffnung | für Sortierung |
| `stand_geaendert_am` | Zeitpunkt | nicht leer | Zeitpunkt der letzten Standänderung | für Nachvollziehbarkeit |
| `geschlossen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Abschlusses | bei `erledigt` gesetzt |
| `wiedereroeffnet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Wiedereröffnung | bei Rückkehr von `erledigt` auf `gesucht` gesetzt |
| `hinweis` | Text | leer erlaubt | ergänzender Hinweis | keine öffentliche Nennung der helfenden Person |

**Helfende Person:** Wird nicht in `hilfegesuch` gespeichert. „Ich helfe“ sendet eine Kontaktanfrage nach M23; die Kontaktanfrage liegt in den privaten Nachrichten (späterer Teil). Keine öffentliche Nennung der helfenden Person (M34).

**Zustandsübergänge:** `gesucht` → `hilfe_gefunden` → `erledigt`; `hilfe_gefunden` → `gesucht` (Rücknahme); `erledigt` → `gesucht` (Wiederöffnen bei Ausfall). Nur die suchende Person stellt den Stand um.

## 29. Tabelle `termin`

**Zweck:** öffentlicher Ortskalender (M35). **Primärschlüssel:** `termin_id`. **Eindeutig:** `beitrag_id` (je Terminbeitrag höchstens ein Termin).

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `termin_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `beitrag_id` | UUIDv7 | eindeutig, nicht leer | Bezug zum Aushang | Fremdverweis auf `beitrag` |
| `ort_id` | UUIDv7 | nicht leer | Ort des Termins | Fremdverweis auf `ort` |
| `titel` | Text | nicht leer | Termintitel | Anzeige |
| `beschreibung` | Text | leer erlaubt | Terminbeschreibung | Anzeige |
| `beginn_am` | Zeitpunkt | nicht leer | Beginn in UTC | getrennt von `veroeffentlicht_am` |
| `ende_am` | Zeitpunkt | nicht leer | Ende in UTC | muss nach `beginn_am` liegen |
| `zeitzone` | Text | nicht leer | IANA-Zeitzone (z. B. `Europe/Berlin`) | für Anzeige und Zeitraumgrenzen in Ortszeit |
| `ganztaegig` | Wahrheitswert | nicht leer | ganztägiger Termin | bei `ganztaegig` Beginn 00:00 und Ende 00:00 des Folgetags in `zeitzone` (23–25 h, `TerminRegeln.IstGanztagsZeitraumGueltig`, BEITRAG-07) |
| `kostenlos` | Wahrheitswert | leer erlaubt | Eintritt kostenlos | optional (M35) |
| `veranstalter` | Text | leer erlaubt | Verein oder Einrichtung | optional (M35) |
| `sichtbarkeit` | Text | nicht leer | `intern` oder `oeffentlich` | öffentliche Termine erscheinen im Ortskalender |
| `zustand` | Text | nicht leer | `geplant`, `bestaetigt`, `abgesagt` oder `vergangen` | Absage am alten Verweis sichtbar (M35) |
| `abgesagt_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Absage | bei `zustand = abgesagt` gesetzt |
| `absage_grund` | Text | leer erlaubt | Grund der Absage | Anzeige am alten Verweis |
| `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anlage | für Nachvollziehbarkeit |
| `zuletzt_geaendert_am` | Zeitpunkt | nicht leer | Zeitpunkt der letzten Änderung | für Nachvollziehbarkeit |

**Abgrenzung:** Die interne Terminabstimmung (M36) gehört zur Initiative/Gruppe und wird in einem späteren Teil modelliert. In diesem Durchgang nur der öffentliche Ortskalender.

**Verlaufskopf:** Der Verlaufskopf des Einzelbeitrags (`GET /api/mys/v1/beitraege/{beitrag_id}`) trägt bei `art = Termin` den Termin lesend mit (`termin_id`, `titel`, `beschreibung`, `beginn_am`, `ende_am`, `ganztaegig`, `zeitzone`, `sichtbarkeit`, `zustand`, `abgesagt_am`, `absage_grund`); sonst `null`. Keine neue Spalte, keine neue Tabelle (E-MYS-162, E-MYS-163).

**Umsetzung:** Tabelle am 26.12.2026 in `db/mys-schema.sql` umgesetzt, `[ENT]` (E-MYS-41).

**Zeiträume und Zeitzonen:** `beginn_am`/`ende_am` werden in UTC gespeichert; `zeitzone` ist eine IANA-Zeitzone. Zeitraum-Abfragen (heute, Wochenende, Zeitraum) werden in der Ortszeit berechnet; überlappende Termine werden berücksichtigt (`beginn_am < Zeitraumende` und `ende_am > Zeitraumbeginn`). Nächster Beginn zuerst: `beginn_am` aufsteigend, dann `termin_id`.

**Löschpfad (E-MYS-164):** Das Löschen eines Beitrags (`BeitragRepository.LoeschenAsync`) entfernt in derselben Transaktion die `termin`-Zeile des Beitrags (`DELETE FROM termin WHERE beitrag_id = @BeitragId`, vor dem `UPDATE beitrag`). Titel und Beschreibung des Termins verschwinden mit dem Beitrag; kein weicher Vermerk, kein Papierkorb.

## 30. Zustände und Übergänge

**Beitrag (E29):**
1. `entwurf`/`unveroeffentlicht`: in mys gesichert; nicht sichtbar.
2. `indexiert`: Indexkarte angelegt (`veroeffentlichungs_status = indexiert`); noch nicht sichtbar.
3. `veroeffentlicht`: sichtbar (`veroeffentlicht_am` gesetzt); erst danach SignalR-Hinweis.
4. `bearbeitet`: bleibt `veroeffentlicht`; `bearbeitet_am` gesetzt; Bearbeitung wird gekennzeichnet; `beitrag_id` und `rwi_kennung` bleiben.
5. `widerrufen`: aus dem Ortstreffpunkt entfernt; `text` und `verfasser_konto_id` gemäß M09 entfernt; `widerruf_status = ausstehend`; RWI-Widerruf wird nachgeholt; danach `widerruf_status = bestaetigt` und `rwi_widerrufen_am` gesetzt.
6. `geloescht`: endgültig gelöscht; `text` und `verfasser_konto_id` geleert; `widerruf_status` bleibt erkennbar, bis der Widerruf bestätigt ist.

**Abbruch und Wiederanlauf:** Bricht der Vorgang nach der Indexierung ab, bleibt `veroeffentlichungs_status = indexiert` und `zustand = unveroeffentlicht`; mys zeigt den Beitrag nicht an. Veröffentlichung und Widerruf werden getrennt abgeglichen. Der Abgleichlauf setzt nur ausdrücklich zur Veröffentlichung freigegebene Beiträge fort (veröffentlicht) oder widerruft die Karte; Entwürfe und Gelöschtes werden nicht fortgesetzt. Ein verspäteter Erfolg eines Indexauftrags wird verworfen, wenn `zustand` bereits `widerrufen` oder `geloescht` ist; der Beitrag wird nicht wieder veröffentlicht. Der Widerruf bleibt nachholbar, auch wenn `verfasser_konto_id` leer ist; maßgeblich sind `beitrag_id`, `rwi_kennung` und `widerruf_status`. Ein zweiter Anlegeversuch mit demselben `idempotenz_schluessel`, demselben Konto und demselben Inhalt erzeugt keine neue Karte und keinen zweiten Beitrag; abweichender Inhalt ist ein Konflikt; derselbe Schlüssel bei einem anderen Konto liefert keinen fremden Beitrag.

**Hilfegesuch:** `gesucht` → `hilfe_gefunden` → `erledigt`; `hilfe_gefunden` → `gesucht` (Rücknahme); `erledigt` → `gesucht` (Wiederöffnen). Nur `gesucht` erscheint in der offenen Liste.

**Termin:** `geplant` → `bestaetigt` → `abgesagt` oder `vergangen`. Eine Absage bleibt am alten Verweis sichtbar.

**Terminwahl:** `offen` → `bestaetigt` oder `verworfen`; `bestaetigt` setzt genau einen gewählten Vorschlag derselben Wahl; Stimmen bleiben intern. `[ENT]` (E-MYS-46)

## 31. Suchwege, Indizierung, Sortierung und Nachladen

| Suchweg | Zweck | Zugriff | Suchindex (fachlich) |
|---|---|---|---|
| Ortstreffpunkt eines Ortes | Beiträge neueste zuerst (M05) | `beitrag` | `beitrag(ort_id, zustand, veroeffentlicht_am, beitrag_id)` |
| Zeitachse | heute / 7 Tage / Zeitraum (M12) | `beitrag` | `beitrag(ort_id, veroeffentlicht_am, beitrag_id)` |
| Art-Filter | Mehrfachauswahl (M13) | `beitrag` | `beitrag(ort_id, art, veroeffentlicht_am, beitrag_id)` |
| Antworten | Verlauf chronologisch (M08) | `beitrag` | `beitrag(elternbeitrag_id, erstellt_am, beitrag_id)` |
| Veröffentlichungsabgleich | offene Schritte finden | `beitrag` | `beitrag(veroeffentlichungs_status, zuletzt_geaendert_am)` |
| Idempotenz | Anlegeauftrag wiederfinden | `beitrag` | `beitrag(idempotenz_schluessel)` für aktive Beiträge; für gelöschte/widerrufene Beiträge kurzlebiger Idempotenz-Nachweis (IDEMPOTENZ-01, nur während der Schutzfrist); `beitrag(rwi_kennung)` |
| Offene Hilfegesuche | nur `gesucht` (M34) | `hilfegesuch` | `hilfegesuch(stand, eroeffnet_am, hilfegesuch_id)` |
| Termine eines Ortes | nächster Beginn zuerst (M35) | `termin` + `beitrag` | `termin(ort_id, sichtbarkeit, beginn_am, termin_id)` |

**Leseweg Termine (E-MYS-164):** `TerminRepository.ListeOeffentlicherAsync` liest `FROM termin t JOIN beitrag b ON b.beitrag_id = t.beitrag_id` und zeigt nur Termine veröffentlichter, nicht ausgeblendeter Beiträge; Sperre und Reichweite wirken wie im Ortstreffpunkt (`b.kreis = 'nachbarschaft'`, wenn `b.ort_id` nicht der Heimatort des Lesers ist). Ein gelöschter Beitrag nimmt seinen Termin mit (§ 29).

**Hinweis auf eine Absage (E-MYS-165):** Der Hinweis „Termin abgesagt“ in der Benachrichtigungsliste ist berechnet, kein Schreibweg; Grundlage sind `zusage` (`zustand = 'zugesagt'`) und `termin.abgesagt_am` (nach der Schwelle `konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am`).

**Erinnerung vor dem Termin (E-MYS-166):** Der Hinweis „Termin steht bevor“ in der Benachrichtigungsliste ist berechnet, kein Schreibweg; Grundlage sind `zusage` (`zustand = 'zugesagt'`) und `termin.beginn_am` im Fenster der nächsten 24 Stunden, mit dem Lesestand als Schwelle (`konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am`).

**Antwort auf den eigenen Beitrag (E-MYS-167):** Der Hinweis „Neue Antworten auf deine Beiträge“ in der Benachrichtigungsliste ist berechnet, kein Schreibweg; Grundlage ist `beitrag.elternbeitrag_id` (Antwort auf einen eigenen, veröffentlichten Beitrag), mit dem Lesestand als Schwelle (`konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am`).

**Offene Kontaktanfrage (E-MYS-168):** Der Hinweis „Neue Kontaktanfragen“ in der Benachrichtigungsliste ist berechnet, kein Schreibweg; Grundlage ist `kontaktanfrage` mit `zustand = 'offen'` und `an_konto_id` (nur eingehende Anfragen), mit dem Lesestand als Schwelle (`konto.benachrichtigungen_gesehen_am`, sonst `konto.erstellt_am`).

**Chronologische Sortierung:** Ortstreffpunkt nach `veroeffentlicht_am` absteigend, dann `beitrag_id` absteigend. Antworten nach `erstellt_am` aufsteigend, dann `beitrag_id` aufsteigend. Termine nach `beginn_am` aufsteigend, dann `termin_id` aufsteigend. Hilfegesuche nach `eroeffnet_am` absteigend, dann `hilfegesuch_id` absteigend.

**Effizientes Nachladen älterer Beiträge:** Keyset-Pagination über `(veroeffentlicht_am, beitrag_id)`; kein Offset. Die nächste Seite beginnt nach dem letzten Eintrag der vorherigen Seite. Dadurch entstehen keine Doppeleinträge beim Nachladen (M05).

## 32. RWI-Ausfall und Wiederanlauf

- **Sichtbarkeit:** mys zeigt nur Beiträge mit `zustand = veroeffentlicht` und `veroeffentlichungs_status = veroeffentlicht` an. Unveröffentlichte Beiträge bleiben unsichtbar, unabhängig vom RWI-Zustand (ZM2).
- **RWI-Ausfall:** Bekannte Ortsbeiträge bleiben über die mys-Datenbank lesbar (M01); eine vollständige Umkreissuche wird nicht vorgetäuscht. Bei RWI-Ausfall wird ein Beitrag lokal sofort ausgeblendet, wenn der Widerruf nicht bestätigt ist (`widerruf_status = ausstehend`); Text und Verfasserzuordnung werden gemäß M09 entfernt; der Widerruf wird nachgeholt. RWI-Ausfall ist weder SignalR- noch Netzausfall.
- **Wiederanlauf:** Veröffentlichung und Widerruf werden getrennt abgeglichen. Der Abgleichlauf setzt nur Beiträge fort, die ausdrücklich zur Veröffentlichung freigegeben sind (`zustand = unveroeffentlicht` oder `veroeffentlicht` mit `veroeffentlichungs_status` in `nicht_indexiert`, `indexiert`, `fehlgeschlagen`); niemals `entwurf`, `widerrufen` oder `geloescht`. Widerrufe mit `widerruf_status = ausstehend` werden nachgeholt, auch wenn `verfasser_konto_id` leer ist; maßgeblich sind `beitrag_id`, `rwi_kennung` und `widerruf_status`. Ein verspäteter Indexerfolg veröffentlicht nicht wieder. Maßgeblich sind `idempotenz_schluessel` und `rwi_kennung`; es entstehen keine Duplikate.
- **SignalR:** Erst nach erfolgreicher Speicherung und Veröffentlichung wird ein Hinweis ausgelöst (E29). Ein Zustellfehler speichert nicht erneut.

## 33. Beispiele und Gegenbeispiele (Teil 3)

**Beispiel:** A veröffentlicht in Orsbeck einen Aushang (Art Nachricht, Text, `veroeffentlicht_am`). Der Beitrag wird zuerst in mys gesichert, dann indexiert, dann veröffentlicht; erst danach SignalR. B antwortet (`elternbeitrag_id`). Aus einem Gesuch entsteht ein Hilfegesuch (`gesucht`); die suchende Person stellt auf `hilfe_gefunden` und `erledigt`. Ein Termin wird mit `beginn_am`, `ende_am`, `zeitzone` und `sichtbarkeit = oeffentlich` angelegt; eine Absage bleibt am alten Verweis sichtbar.

**Gegenbeispiel 1 (Doppelte Veröffentlichung):** Ein zweiter Anlegeversuch mit demselben `idempotenz_schluessel` und demselben Konto liefert denselben Beitrag; abweichender Inhalt ist ein Konflikt; derselbe Schlüssel bei einem anderen Konto liefert keinen fremden Beitrag. Nach Löschung greift der kurzlebige Idempotenz-Nachweis (IDEMPOTENZ-01, nur während der Schutzfrist); ein verspäteter Anlegeauftrag erzeugt keinen neuen Beitrag.

**Gegenbeispiel 2 (Abbruch nach Indexierung):** Nach der Indexierung bricht der Vorgang ab; der Beitrag bleibt `unveroeffentlicht` und unsichtbar. Der Abgleichlauf veröffentlicht einmal oder widerruft die Karte.

**Gegenbeispiel 3 (RWI-Ausfall):** Bei RWI-Ausfall bleiben bekannte Ortsbeiträge über mys lesbar; neue Beiträge bleiben unveröffentlicht, bis der Abgleichlauf sie veröffentlicht.

**Gegenbeispiel 4 (Antwort auf Antwort):** Eine Antwort auf eine Antwort ist möglich; `elternbeitrag_id` verweist auf die vorherige Antwort; die Sortierung bleibt chronologisch.

**Gegenbeispiel 5 (Zeitzone):** Ein Termin um 23:30 Uhr Ortszeit in `Europe/Berlin` wird in UTC gespeichert und in der Ortszeit angezeigt; eine Zeitraum-Abfrage „heute“ verwendet die Ortszeit, nicht UTC.

**Gegenbeispiel 6 (Absage):** Ein abgesagter Termin bleibt am alten Verweis mit `zustand = abgesagt` und `abgesagt_am` sichtbar.

**Gegenbeispiel 8 (Datenschutz E30):** Die RWI-Karte enthält keine personenbezogene Benutzerkennung; `verfasser_konto_id` liegt nur in mys. Bei Kontolöschung wird die Verfasserzuordnung pseudonymisiert oder entfernt.

**Gegenbeispiel 9 (Hilfegesuch):** Die helfende Person wird nicht öffentlich genannt; die Kontaktanfrage liegt in den privaten Nachrichten (späterer Teil). Nur `gesucht` erscheint in der offenen Liste.

**Gegenbeispiel 10 (spätere Initiative):** Der Beitrag bleibt unverändert; eine spätere Initiative verweist auf `beitrag_id` (Feld in der späteren `initiative`-Tabelle). In diesem Durchgang werden keine Gruppe und keine privaten Nachrichten modelliert.

## 34. Offene Punkte (Teil 3)

| Nr. | Punkt | Stand | Empfehlung | Blockiert |
|---|---|---|---|---|
| BEITRAG-01 | Verhalten der Antworten beim Widerruf des Elternbeitrags | **`[ENT]`** | Antworten bleiben erhalten; der gelöschte Elternbeitrag wird durch einen neutralen Platzhalter ersetzt, ohne Text oder Verfasser des gelöschten Beitrags; keine Wiederherstellung | — |
| BEITRAG-02 | Aufbewahrungsfrist für widerrufene Beiträge und technische Kennungen | `[OFF]` | Frist in der Betriebsdokumentation festlegen | WP-05, WP-09 |
| BEITRAG-03 | Genaue Artenliste (E11) und Startinhalt im RWI (E16) | `[OFF]` | acht Arten aus § 11, ohne Sonderfälle; Startinhalt im RWI | WP-02, WP-05 |
| BEITRAG-04 | Umfang der Bearbeitung (welche Felder, RWI-Sichtbarkeit) | `[OFF]` | Text änderbar; `beitrag_id` und `rwi_kennung` bleiben | WP-05 |
| BEITRAG-05 | Wiederanlaufintervall bei RWI-Ausfall | `[VOR]` | Vorschlag: begrenzte Wiederholung mit wachsenden Abständen; kein dauerhaftes Abfragen | WP-05 |
| BEITRAG-06 | Ein oder mehrere Themen je Beitrag | `[ENT]` | erledigt durch E-MYS-139 (Thema entfällt in Stufe 1) | — |
| BEITRAG-07 | Ganztägige Termine und Sommerzeit | `[ENT]` | `ganztaegig` wird in Ortszeit ausgelegt: Beginn 00:00 und Ende 00:00 des Folgetags in der IANA-Zeitzone, Tageslänge 23–25 h (E-MYS-161, `TerminRegeln.IstGanztagsZeitraumGueltig`) | — |
| BEITRAG-08 | Verknüpfung zur späteren Initiative | `[VOR]` | Vorschlag: eigene Initiativenkennung mit Bezug zum Ursprungsbeitrag (`initiative.ursprung_beitrag_id`); Beitrag bleibt unverändert | WP-05c |
| IDEMPOTENZ-01 | Wiederholungsschutz nach Entfernen der Verfasserzuordnung | `[ENT]` | Zufällige, global eindeutige Anlegekennung. Ab Widerruf oder Löschung zunächst 24 Stunden Schutz, danach automatische Bereinigung. Kein Text und kein Kontobezug im Nachweis (§ 26). | Umsetzung WP-05 |

## 35. Abnahme und Gegenprobe (Teil 3)

- Jede Spalte der Tabellen `beitrag`, `hilfegesuch`, `termin` ist einzeln beschrieben.
- Je Bereich ein Beispiel und ein Gegenbeispiel vorhanden.
- BEITRAG-01, BEITRAG-06, BEITRAG-07 und IDEMPOTENZ-01 sind entschieden; BEITRAG-02 bis BEITRAG-04 sind offen (`[OFF]`); BEITRAG-05 und BEITRAG-08 sind Vorschläge (`[VOR]`).
- Veröffentlichungsreihenfolge E29, Datenschutz E30, stabile Kennungen, Idempotenz, RWI-Ausfall, Bearbeitung, Löschung, Widerruf, chronologische Sortierung, Keyset-Nachladen, Trennung von Veröffentlichungszeit und Terminzeit, Zeitzonen und spätere Initiative sind berücksichtigt.
- Keine privaten Nachrichten und keine Gruppen modelliert.
- Kein SQL, keine Migration, keine Programmierung.
- Gegenprobe in beide Richtungen erfolgt in WP-01/WP-05: keine Spalte im SQL, die hier fehlt, und keine Spalte hier, die im SQL fehlt.

---

# Teil 4: Gespräche und Initiativen

## 36. Zweck und Abgrenzung

Dieser Teil definiert Einzelgespräche, Kontaktanfragen, Initiativen, Gruppenraum, Mitgliedschaft, Zusagen, interne Terminwahl, Meldungen, Sperren und Moderationsentscheidungen für die erste Stufe. **Keine privaten Inhalte, Mitgliedschaften oder Abstimmungen im RWI** (P1, ZM4, E30). Alle Tabellen liegen ausschließlich in mys. **Keine Lesebestätigung, keine Anwesenheitsüberwachung.** Löschfristen werden nicht erfunden; offene Fristen stehen in § 48.

**Rechteprüfung:** Berechtigungen prüft der Dienst bei jedem Zugriff (V4). Eine Echtzeitverbindung ist kein Zugriffsrecht. Vor jedem SignalR-Hinweis werden die aktuellen Rechte geprüft; nach Austritt, Sperre, Sitzungsende oder Kontowechsel werden keine unberechtigten Hinweise zugestellt (M45).

## 37. Tabelle `kontaktanfrage`

**Zweck:** Kontaktanfrage nach M23. **Primärschlüssel:** `kontaktanfrage_id`. **Eindeutig:** aktive Anfrage je `(von_konto_id, an_konto_id, bezug_beitrag_id)`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `kontaktanfrage_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `von_konto_id` | UUIDv7 | nicht leer | Absender | Fremdverweis auf `konto`; nur in mys |
| `an_konto_id` | UUIDv7 | nicht leer | Empfänger | Fremdverweis auf `konto`; nur in mys |
| `bezug_beitrag_id` | UUIDv7 | leer erlaubt | Bezug zum Beitrag | Fremdverweis auf `beitrag`; kein freier Nachrichtentext |
| `zustand` | Text | nicht leer | `offen`, `angenommen`, `abgelehnt`, `zurueckgezogen` oder `beendet` | erst nach Annahme können beide schreiben (M23) |
| `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anfrage | für Sortierung |
| `beantwortet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Annahme oder Ablehnung | bei `angenommen`/`abgelehnt` gesetzt |
| `beendet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Beendens | bei `beendet` gesetzt |
| `hinweis` | Text | leer erlaubt | ergänzender Hinweis | kein freier Nachrichtentext |

**Eindeutigkeit und Wiederholung:** Nach Ablehnung ist keine erneute Anfrage zum selben Kontakt ohne Freigabe möglich. Eine doppelte Betätigung erzeugt keine zweite offene Anfrage. Eine Anfrage zeigt Absender und Bezug, keinen freien Nachrichtentext (M23).

**Löschfolge:** Bei Ablehnung, Rücknahme oder Beenden wird `zustand` gesetzt; die Zeile bleibt für die Nachvollziehbarkeit. Bei Kontolöschung werden die Pflichtverweise `von_konto_id`/`an_konto_id` pseudonymisiert, nicht geleert; die Anfrage bleibt für die Nachvollziehbarkeit.

## 38. Tabellen `gespraech` und `gespraech_teilnehmer`

**Zweck:** Einzelgespräch oder Gruppenraum. **`gespraech`:** Primärschlüssel `gespraech_id`; eindeutig `kontaktanfrage_id` (Einzelgespräch) und `initiative_id` (Gruppenraum). **`gespraech_teilnehmer`:** Primärschlüssel `(gespraech_id, konto_id, gueltig_von)`.

| Tabelle | Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|---|
| `gespraech` | `gespraech_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `gespraech` | `art` | Text | nicht leer | `einzel` oder `gruppe` | Einzelgespräch nach angenommener Kontaktanfrage; Gruppe gehört zu einer Initiative |
| `gespraech` | `kontaktanfrage_id` | UUIDv7 | eindeutig, leer erlaubt | Bezug zur Kontaktanfrage | Fremdverweis auf `kontaktanfrage`; nur bei `art = einzel` |
| `gespraech` | `initiative_id` | UUIDv7 | eindeutig, leer erlaubt | Bezug zur Initiative | Fremdverweis auf `initiative`; nur bei `art = gruppe` |
| `gespraech` | `zustand` | Text | nicht leer | `aktiv`, `beendet` oder `geloescht` | Austritt beendet den Zugriff sofort (M33) |
| `gespraech` | `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anlage | für Nachvollziehbarkeit |
| `gespraech` | `beendet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Beendens | bei `beendet` gesetzt |
| `gespraech_teilnehmer` | `gespraech_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Verweis auf `gespraech` | Fremdverweis |
| `gespraech_teilnehmer` | `konto_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Teilnehmer | Fremdverweis auf `konto`; nur in mys |
| `gespraech_teilnehmer` | `rolle` | Text | nicht leer | `mitglied` oder `leitung` | Leitung nur mit Zustimmung übertragen; sonst Gruppe schließen (M33) |
| `gespraech_teilnehmer` | `gueltig_von` | Zeitpunkt | Teil des Primärschlüssels, nicht leer | Beginn der Teilnahme | beim Beitritt gesetzt |
| `gespraech_teilnehmer` | `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Teilnahme; leer = aktiv | bei Austritt gesetzt; Zugriff endet sofort |
| `gespraech_teilnehmer` | `ausgetreten_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Austritts | bei Austritt gesetzt |
| `gespraech_teilnehmer` | `zuletzt_gelesen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt, bis zu dem der Teilnehmer die Nachrichten dieses Gesprächs gelesen hat | leer = noch nichts gelesen; gesetzt beim Öffnen des Gesprächs, nie zurückgesetzt |

**Rechte:** Nur Mitglieder lesen und schreiben im Gruppenraum (M33). Maßgeblich für die Gruppenmitgliedschaft ist `initiative_mitglied`; `gespraech_teilnehmer` allein gewährt kein Recht. Bei Austritt aus der Initiative wird `gespraech_teilnehmer` ebenfalls beendet. Ein bekannter Verweis öffnet kein fremdes Gespräch (M27). Die Rechte werden bei jedem Zugriff und vor jedem SignalR-Hinweis geprüft.

**Löschfolge:** Bei Austritt wird `gueltig_bis`/`ausgetreten_am` gesetzt; der Zugriff endet sofort. Bei Beenden des Gesprächs bleibt der Verlauf bis zur noch festzulegenden Löschfrist; bei Kontolöschung wird `konto_id` pseudonymisiert, nicht geleert; die Teilnahme bleibt mit `gueltig_bis`/`ausgetreten_am`.

## 39. Tabelle `nachricht`

**Zweck:** Nachricht in einem Gespräch. **Primärschlüssel:** `nachricht_id`. **Eindeutig:** `(gespraech_id, sequenz)` und `(absender_konto_id, idempotenz_schluessel)`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `nachricht_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `gespraech_id` | UUIDv7 | nicht leer | Verweis auf `gespraech` | Fremdverweis |
| `absender_konto_id` | UUIDv7 | nicht leer | Absender | Fremdverweis auf `konto`; bei Kontolöschung pseudonymisiert; bei späterer Entfernung des pseudonymen Kontos auf neutrale Platzhalter-Kennung umgestellt; Text wird entfernt |
| `text` | Text | leer erlaubt; nicht leer, solange `zustand` nicht `geloescht` ist | Nachrichtentext | bei Löschen geleert |
| `gesendet_am` | Zeitpunkt | nicht leer | Zeitpunkt des Sendens | für Sortierung |
| `bearbeitet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der letzten Bearbeitung | Bearbeitung wird gekennzeichnet |
| `geloescht_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Löschens | bei `zustand = geloescht` gesetzt |
| `zustand` | Text | nicht leer | `gesendet`, `bearbeitet` oder `geloescht` | gelöschte Nachricht bleibt als Platzhalter in der Sequenz |
| `idempotenz_schluessel` | Text | eindeutig je `absender_konto_id` und Vorgang, nicht leer | Schlüssel je Schreibauftrag | wiederholbarer Versand ohne Duplikate; abweichender Inhalt ist ein Konflikt |
| `sequenz` | Ganzzahl | eindeutig je `gespraech_id`, nicht leer | fortlaufende Nummer je Gespräch | lückenloses und doppelungsfreies Nachladen; keine Lücken durch Löschen |

**Nachladen:** **Nachholen neuer Nachrichten:** vorwärts über `(gespraech_id, sequenz)` nach der letzten bekannten Sequenz. **Rückwärts gerichtete Verlaufssuche:** ältere Nachrichten vor der ersten bekannten Sequenz, absteigend über `(gespraech_id, sequenz)`. **Neuabgleich nach Verbindungsabbruch:** der geladene Ausschnitt wird erneut abgeglichen; Änderungen (`bearbeitet_am`) und Löschungen (`geloescht_am`, `zustand = geloescht`) werden übernommen; Rechte werden erneut geprüft. Gelöschte Nachrichten behalten ihre Sequenz als Platzhalter. Keine Lesebestätigung, keine Anwesenheitsüberwachung.

**Löschfolge:** Bei Löschen wird `zustand = geloescht`, `text` geleert, `geloescht_am` gesetzt; die Sequenz bleibt. Bei Kontolöschung wird der private Nachrichtentext entfernt; `absender_konto_id` bleibt als Pflichtverweis zunächst pseudonym; bei späterer Entfernung des pseudonymen Kontos wird der Verweis auf eine neutrale Platzhalter-Kennung umgestellt oder die Nachricht gelöscht; keine Frist erfunden.

## 40. Tabellen `initiative` und `initiative_mitglied`

**Zweck:** Initiative und Mitgliedschaft. **`initiative`:** Primärschlüssel `initiative_id`; eindeutig `ursprung_beitrag_id`. **`initiative_mitglied`:** Primärschlüssel `(initiative_id, konto_id, gueltig_von)`; aktive Mitgliedschaft je `(initiative_id, konto_id)` eindeutig.

| Tabelle | Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|---|
| `initiative` | `initiative_id` | UUIDv7 | Primärschlüssel, nicht leer | eigene Initiativenkennung | einmalig erzeugt; unveränderlich |
| `initiative` | `ursprung_beitrag_id` | UUIDv7 | eindeutig, nicht leer | Ursprungsbeitrag | Fremdverweis auf `beitrag`; gelöschten Ursprungsbeitrag nicht wiederherstellen (M33) |
| `initiative` | `titel` | Text | nicht leer | Titel | Vorschlag aus dem Aushang; änderbar |
| `initiative` | `ziel` | Text | nicht leer | Ziel | Vorschlag aus dem Aushang; änderbar |
| `initiative` | `zustand` | Text | nicht leer | `aktiv`, `abgeschlossen` oder `geschlossen` | abgeschlossene Initiativen bleiben als Ergebnis auffindbar (M37) |
| `initiative` | `leitung_konto_id` | UUIDv7 | nicht leer | Leitung | Fremdverweis auf `konto`; Leitung nur mit Zustimmung übertragen, sonst Gruppe schließen (M33) |
| `initiative` | `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Gründung | für Nachvollziehbarkeit |
| `initiative` | `abgeschlossen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Abschlusses | bei `abgeschlossen` gesetzt |
| `initiative` | `geschlossen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Schließens | bei `geschlossen` gesetzt |
| `initiative` | `ergebnis_beitrag_id` | UUIDv7 | leer erlaubt | optionaler öffentlicher Ergebnisbeitrag | Fremdverweis auf `beitrag`; keine automatische Veröffentlichung interner Texte (M37) |
| `initiative_mitglied` | `initiative_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Verweis auf `initiative` | Fremdverweis |
| `initiative_mitglied` | `konto_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Mitglied | Fremdverweis auf `konto`; nur in mys |
| `initiative_mitglied` | `rolle` | Text | nicht leer | `mitglied` oder `leitung` | Leitung nur mit Zustimmung übertragen |
| `initiative_mitglied` | `gueltig_von` | Zeitpunkt | Teil des Primärschlüssels, nicht leer | Beginn der Mitgliedschaft | beim Beitritt gesetzt |
| `initiative_mitglied` | `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Mitgliedschaft; leer = aktiv | bei Austritt gesetzt; Zugriff endet sofort |
| `initiative_mitglied` | `ausgetreten_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des Austritts | bei Austritt gesetzt |
| `initiative_mitglied` | `beitritt_am` | Zeitpunkt | nicht leer | Zeitpunkt des Beitritts | für Sortierung |

**Zusage ist kein Beitritt:** Eine Zusage (`zusage`) öffnet weder Gruppe noch Privatgespräch (M32). Ein gleichzeitiger Doppelbeitritt erzeugt keine zweite aktive Mitgliedschaft; ein erneuter Beitritt nach Austritt legt eine neue Zeile mit neuer `gueltig_von` an, die alte bleibt mit `gueltig_bis`/`ausgetreten_am`. Ein Austritt beendet den Zugriff sofort. Eine abgeschlossene Initiative nimmt keine neuen Mitglieder auf (M37).

**Löschfolge:** Bei Abschluss bleibt die Initiative als Ergebnis auffindbar; bei Schließen werden Mitgliedschaften beendet. Der Ursprungsbeitrag wird nicht wiederhergestellt, wenn er gelöscht wurde. Bei Kontolöschung wird `konto_id` pseudonymisiert, nicht geleert; die Mitgliedschaft bleibt mit `gueltig_bis`/`ausgetreten_am`.

## 41. Tabelle `zusage`

**Zweck:** Teilnahmezusagen (M32). **Primärschlüssel:** `zusage_id`. **Eindeutig:** aktive Zusage je `(beitrag_id, konto_id)`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `zusage_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `beitrag_id` | UUIDv7 | nicht leer | Bezug zum Aushang | Fremdverweis auf `beitrag` |
| `konto_id` | UUIDv7 | nicht leer | zusagende Person | Fremdverweis auf `konto`; nur in mys |
| `zustand` | Text | nicht leer | `zugesagt` oder `zurueckgezogen` | doppelte Betätigung erzeugt keine zweite Zusage |
| `zugesagt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Zusage | für Sortierung |
| `zurueckgezogen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Rücknahme | bei `zurueckgezogen` gesetzt |

**Sichtbarkeit:** Nur die Organisation sieht die Zusageliste (M32). Eine Zusage ist kein Beitritt und öffnet weder Gruppe noch Privatgespräch.

**Löschfolge:** Bei Rücknahme wird `zustand = zurueckgezogen`; die Zeile bleibt für die Nachvollziehbarkeit. Bei Kontolöschung wird `konto_id` pseudonymisiert, nicht geleert; die Zusage bleibt für die Nachvollziehbarkeit.

## 42. Tabellen `terminwahl`, `terminwahl_vorschlag`, `terminwahl_stimme`, `termin_freigabe`

**Zweck:** interne Terminwahl (M36) und getrennte Freigabe eines öffentlichen Termins. **`terminwahl`:** Primärschlüssel `terminwahl_id`; bei `bestaetigt` ist `gewaehlter_vorschlag_id` nicht leer und verweist auf einen Vorschlag derselben Wahl. **`terminwahl_vorschlag`:** Primärschlüssel `vorschlag_id`. **`terminwahl_stimme`:** Primärschlüssel `(vorschlag_id, konto_id)`. **`termin_freigabe`:** Primärschlüssel `freigabe_id`.

| Tabelle | Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|---|
| `terminwahl` | `terminwahl_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `terminwahl` | `initiative_id` | UUIDv7 | nicht leer | Bezug zur Initiative | Fremdverweis auf `initiative` |
| `terminwahl` | `zustand` | Text | nicht leer | `offen`, `bestaetigt` oder `verworfen` | Leitung bestätigt intern (M36) |
| `terminwahl` | `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anlage | für Nachvollziehbarkeit |
| `terminwahl` | `bestaetigt_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Bestätigung | bei `bestaetigt` gesetzt |
| `terminwahl` | `gewaehlter_vorschlag_id` | UUIDv7 | leer erlaubt; bei `zustand = bestaetigt` nicht leer | gewählter Vorschlag | Fremdverweis auf `terminwahl_vorschlag`; muss zur selben `terminwahl_id` gehören; auch ohne Veröffentlichung dauerhaft bestimmbar; fremder Vorschlag wird abgewiesen |
| `terminwahl_vorschlag` | `vorschlag_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `terminwahl_vorschlag` | `terminwahl_id` | UUIDv7 | nicht leer | Verweis auf `terminwahl` | Fremdverweis |
| `terminwahl_vorschlag` | `beginn_am` | Zeitpunkt | nicht leer | Beginn in UTC | mindestens zwei Vorschläge (M36) |
| `terminwahl_vorschlag` | `ende_am` | Zeitpunkt | nicht leer | Ende in UTC | muss nach `beginn_am` liegen |
| `terminwahl_vorschlag` | `zeitzone` | Text | nicht leer | IANA-Zeitzone | für Anzeige und Ortszeit |
| `terminwahl_vorschlag` | `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Anlage | für Nachvollziehbarkeit |
| `terminwahl_stimme` | `vorschlag_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | Verweis auf Vorschlag | Fremdverweis |
| `terminwahl_stimme` | `konto_id` | UUIDv7 | Teil des Primärschlüssels, nicht leer | stimmende Person | Fremdverweis auf `konto`; nur Mitglieder |
| `terminwahl_stimme` | `stimme` | Text | nicht leer | `ja` oder `nein` | je Person und Vorschlag eine Stimme; Änderung überschreibt die eigene Stimme |
| `terminwahl_stimme` | `gestimmt_am` | Zeitpunkt | nicht leer | Zeitpunkt der ersten Stimme | für Nachvollziehbarkeit |
| `terminwahl_stimme` | `geaendert_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der letzten Änderung | bei Änderung gesetzt |
| `termin_freigabe` | `freigabe_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `termin_freigabe` | `terminwahl_id` | UUIDv7 | nicht leer | Verweis auf `terminwahl` | Fremdverweis |
| `termin_freigabe` | `termin_id` | UUIDv7 | eindeutig, nicht leer | öffentlicher Termin | Fremdverweis auf `termin`; ohne Namen oder Stimmen (M36) |
| `termin_freigabe` | `freigegeben_am` | Zeitpunkt | nicht leer | Zeitpunkt der Freigabe | für Nachvollziehbarkeit |
| `termin_freigabe` | `freigegeben_von_konto_id` | UUIDv7 | nicht leer | freigebende Leitung | Fremdverweis auf `konto`; nur in mys |
| `termin_freigabe` | `vorschau_bestaetigt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Vorschau-Bestätigung | gesonderte Vorschau und Bestätigung (M36) |

**Getrennte Freigabe:** Die interne Terminwahl bleibt intern; bei `bestaetigt` ist genau ein `gewaehlter_vorschlag_id` derselben Wahl dauerhaft bestimmt, auch ohne Veröffentlichung. Die Freigabe ist ein eigener Schritt und erzeugt einen öffentlichen `termin` ohne Namen, Stimmen oder interne Angaben; keine automatische Veröffentlichung, keine Vorentscheidung zur Mehrheit. Eine Änderung der eigenen Stimme überschreibt die bisherige Stimme; je Person und Vorschlag zählt eine Stimme.

Tabellen am 26.12.2026 in `db/mys-schema.sql` umgesetzt, `[ENT]` (E-MYS-46).

**Löschfolge:** Stimmen und Vorschläge bleiben intern bis zur noch festzulegenden Löschfrist; die Freigabe bleibt als Nachweis. Bei Kontolöschung wird `konto_id` pseudonymisiert, nicht geleert; die Stimme bleibt intern.

## 43. Tabellen `meldung`, `sperre`, `moderationsentscheidung`

**Zweck:** Melden, Blockieren und Moderation (M25, M26). **`meldung`:** Primärschlüssel `meldung_id`. **`sperre`:** Primärschlüssel `sperre_id`; eindeutig aktive Sperre je `(sperrer_konto_id, gesperrtes_konto_id)`. **`moderationsentscheidung`:** Primärschlüssel `entscheidung_id`.

| Tabelle | Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|---|
| `meldung` | `meldung_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `meldung` | `melder_konto_id` | UUIDv7 | nicht leer | meldende Person | Fremdverweis auf `konto`; nur für Berechtigte sichtbar |
| `meldung` | `ziel_art` | Text | nicht leer | `beitrag`, `nachricht`, `kontaktanfrage` oder `gruppe` | Art des gemeldeten Inhalts |
| `meldung` | `ziel_id` | UUIDv7 | nicht leer | Kennung des gemeldeten Inhalts | Fremdverweis je nach `ziel_art` |
| `meldung` | `grund` | Text | nicht leer | Meldegrund | vertraulich |
| `meldung` | `zustand` | Text | nicht leer | `offen`, `geprueft` oder `entschieden` | nur Berechtigte sehen Meldung und gezielt beigefügten Inhalt (M26) |
| `meldung` | `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Meldung | für Sortierung |
| `meldung` | `bearbeitet_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Bearbeitung | für Nachvollziehbarkeit |
| `meldung` | `entscheidung` | Text | leer erlaubt | Ergebnis der Moderation | bei `entschieden` gesetzt |
| `meldung` | `entschieden_von_konto_id` | UUIDv7 | leer erlaubt | entscheidende Person | Fremdverweis auf `konto`; nur Berechtigte |
| `meldung` | `entschieden_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Entscheidung | bei `entschieden` gesetzt |
| `sperre` | `sperre_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `sperre` | `sperrer_konto_id` | UUIDv7 | nicht leer | blockierende Person | Fremdverweis auf `konto` |
| `sperre` | `gesperrtes_konto_id` | UUIDv7 | nicht leer | blockiertes Konto | Fremdverweis auf `konto` |
| `sperre` | `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Sperre | wirkt sofort gegen neue Anfragen, Einladungen und direkte Nachrichten (M25) |
| `sperre` | `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Sperre; leer = aktiv | bei Aufhebung gesetzt |
| `sperre` | `aufgehoben_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Aufhebung | bei Aufhebung gesetzt |
| `moderationsentscheidung` | `entscheidung_id` | UUIDv7 | Primärschlüssel, nicht leer | einmalig erzeugte Kennung | beim Anlegen einmalig erzeugt |
| `moderationsentscheidung` | `meldung_id` | UUIDv7 | nicht leer | Bezug zur Meldung | Fremdverweis auf `meldung` |
| `moderationsentscheidung` | `moderator_konto_id` | UUIDv7 | nicht leer | entscheidende Person | Fremdverweis auf `konto`; nur Berechtigte |
| `moderationsentscheidung` | `entscheidung` | Text | nicht leer | `ausblenden`, `sperren` oder `keine_massnahme` | protokolliert |
| `moderationsentscheidung` | `begruendung` | Text | nicht leer | Begründung | für Berechtigte |
| `moderationsentscheidung` | `erstellt_am` | Zeitpunkt | nicht leer | Zeitpunkt der Entscheidung | für Nachvollziehbarkeit |
| `moderationsentscheidung` | `gueltig_bis` | Zeitpunkt | leer erlaubt | Ende der Maßnahme; leer = unbefristet | bei Aufhebung gesetzt |

**Blockieren:** Wirkt sofort gegen neue Anfragen, Einladungen und direkte Nachrichten. Im gemeinsamen Raum werden Beiträge des blockierten Kontos für die blockierende Person ausgeblendet; auf die verbleibende gemeinsame Sichtbarkeit wird hingewiesen (M25). Unberechtigte können weder Meldung noch meldende Person abrufen (M26).

**Leseabfrage eigene Sperren (WP-12-26, keine Schemaänderung):** `SperreRepository.EigeneAktiveAsync` liest `sperre` mit `sperrer_konto_id = eigenes Konto`, `aufgehoben_am IS NULL` und (`gueltig_bis IS NULL` oder `gueltig_bis > jetzt`), absteigend nach `erstellt_am`, dann `sperre_id`; der Anzeigename der Gegenseite kommt aus `konto`. Keine neue Spalte, kein neuer Index.

**Löschfolge:** Meldungen und Moderationsentscheidungen bleiben bis zur noch festzulegenden Löschfrist; Löschfristen sind offen (GESPRAECH-01, GESPRAECH-02). Bei Kontolöschung werden die Pflichtverweise `melder_konto_id`, `sperrer_konto_id`, `gesperrtes_konto_id` und `moderator_konto_id` pseudonymisiert, nicht geleert; die Zeilen bleiben für die Nachvollziehbarkeit.

## 44. Rechte, Sichtbarkeit und SignalR

- **Lesen und Schreiben:** Berechtigungen prüft der Dienst bei jedem Zugriff (V4). Gäste lesen nur öffentliche Inhalte; Schreiben und Mitmachen erfordern ein freigeschaltetes Konto (M27). Bei Gruppen wird die Mitgliedschaft aus `initiative_mitglied` geprüft; `gespraech_teilnehmer` allein gewährt kein Recht. Ein bekannter Verweis öffnet kein fremdes Gespräch.
- **Vor SignalR-Hinweisen:** Vor jedem Hinweis werden die aktuellen Rechte geprüft. Nach Austritt, Sperre, Sitzungsende oder Kontowechsel werden keine unberechtigten Hinweise zugestellt (M45). Eine Echtzeitverbindung ist kein Zugriffsrecht.
- **Keine Lesebestätigung, keine Anwesenheitsüberwachung:** Es gibt keine Tabelle für Lesebestätigungen, „zuletzt online“ oder Anwesenheit (M19, P5).
- **Keine privaten Inhalte im RWI:** Gespräche, Nachrichten, Mitgliedschaften, Zusagen, Stimmen, Meldungen und Sperren liegen ausschließlich in mys; keine Indexkarte (P1, ZM4, E30).

## 45. Suchwege, Indizierung, Sortierung und Nachladen (Teil 4)

| Suchweg | Zweck | Zugriff | Suchindex (fachlich) |
|---|---|---|---|
| Kontaktanfragen an ein Konto | offene/beantwortete Anfragen | `kontaktanfrage` | `kontaktanfrage(an_konto_id, zustand, erstellt_am, kontaktanfrage_id)` |
| Kontaktanfragen eines Kontos | gesendete Anfragen | `kontaktanfrage` | `kontaktanfrage(von_konto_id, zustand, erstellt_am, kontaktanfrage_id)` |
| Gespräche eines Kontos | aktive Gespräche | `gespraech_teilnehmer` | `gespraech_teilnehmer(konto_id, gueltig_bis)` |
| Gruppenraum einer Initiative | Gespräch zur Initiative | `gespraech` | `gespraech(initiative_id)` |
| Nachrichten eines Gesprächs | lückenloses Nachladen | `nachricht` | `nachricht(gespraech_id, sequenz)` |
| Ungelesene Nachrichten je Gespräch | Zählung ungelesener Nachrichten | `nachricht` | `nachricht(gespraech_id, gesendet_am)` |
| Initiativen | aktive/abgeschlossene Initiativen | `initiative` | `initiative(zustand, erstellt_am, initiative_id)` |
| Initiative zum Ursprungsbeitrag | Bezug | `initiative` | `initiative(ursprung_beitrag_id)` |
| Mitgliedschaften eines Kontos | eigene Initiativen | `initiative_mitglied` | `initiative_mitglied(konto_id, gueltig_bis)` |
| Mitglieder einer Initiative | Mitgliederliste | `initiative_mitglied` | `initiative_mitglied(initiative_id, rolle, gueltig_bis)` |
| Zusagen eines Beitrags | Zusageliste | `zusage` | `zusage(beitrag_id, zustand, konto_id)` |
| Terminwahl einer Initiative | interne Abstimmung | `terminwahl` | `terminwahl(initiative_id, zustand)` |
| Stimmen eines Vorschlags | Summen intern | `terminwahl_stimme` | `terminwahl_stimme(vorschlag_id, konto_id)` |
| Offene Meldungen | Moderation | `meldung` | `meldung(zustand, erstellt_am, meldung_id)` |
| Aktive Sperren | Blockierung | `sperre` | `sperre(sperrer_konto_id, gesperrtes_konto_id, gueltig_bis)` |

**Stabile Sortierung:** Kontaktanfragen nach `erstellt_am` absteigend, dann `kontaktanfrage_id`; Nachrichten nach `sequenz` aufsteigend; Initiativen nach `erstellt_am` absteigend, dann `initiative_id`; Mitglieder nach `beitritt_am` aufsteigend, dann `konto_id`; Zusagen nach `zugesagt_am` aufsteigend, dann `zusage_id`; Meldungen nach `erstellt_am` absteigend, dann `meldung_id`.

**Nachrichten ohne Lücken oder Doppelungen:** Nachholen neuer Nachrichten vorwärts über `(gespraech_id, sequenz)` nach der letzten bekannten Sequenz; rückwärts gerichtete Verlaufssuche absteigend über `(gespraech_id, sequenz)` vor der ersten bekannten Sequenz. Nach Verbindungsabbruch wird der geladene Ausschnitt neu abgeglichen; Änderungen und Löschungen werden übernommen; Rechte werden erneut geprüft. Gelöschte Nachrichten behalten ihre Sequenz als Platzhalter. Ein doppelter Versand mit demselben `idempotenz_schluessel` erzeugt keine zweite Nachricht.

## 46. Löschfolgen und Datenschutz (Teil 4)

- **Kontaktanfrage:** Ablehnung, Rücknahme, Beenden setzen `zustand`; keine erneute Anfrage nach Ablehnung ohne Freigabe.
- **Gespräch und Nachricht:** Austritt beendet den Zugriff sofort; gelöschte Nachricht bleibt als Platzhalter in der Sequenz; bei Kontolöschung wird der private Nachrichtentext entfernt; der Pflichtverweis bleibt pseudonym und wird bei späterer Entfernung des pseudonymen Kontos neutral umgestellt oder die Nachricht gelöscht; keine Frist erfunden; keine Lesebestätigung.
- **Initiative:** Abschluss bleibt als Ergebnis auffindbar; Schließen beendet Mitgliedschaften; gelöschter Ursprungsbeitrag wird nicht wiederhergestellt.
- **Zusage:** Rücknahme setzt `zustand`; Zusage ist kein Beitritt.
- **Terminwahl:** Stimmen bleiben intern; Freigabe erzeugt öffentlichen Termin ohne interne Angaben.
- **Meldung, Sperre, Moderation:** vertraulich; nur Berechtigte; Löschfristen offen.
- **Pflichtverweise:** Bei Kontolöschung werden Pflichtverweise pseudonymisiert, nicht geleert; Texte werden geleert; keine Aufbewahrungsfrist erfunden.
- **Keine privaten Inhalte im RWI:** alle Tabellen nur in mys; keine Indexkarte (P1, ZM4, E30).

## 47. Beispiele und Gegenbeispiele (Teil 4)

**Beispiel:** A sendet B eine Kontaktanfrage mit Bezug auf einen Aushang; B nimmt an; ein Einzelgespräch entsteht; Nachrichten werden mit fortlaufender `sequenz` gespeichert. Aus einem Aushang wird eine Initiative mit eigener `initiative_id` und `ursprung_beitrag_id`; B tritt bei (`initiative_mitglied`), A sagt nur zu (`zusage`, kein Beitritt). Die Leitung schlägt zwei Termine vor; Mitglieder stimmen ab und ändern ihre Stimme; die Leitung bestätigt intern und gibt einen öffentlichen Termin ohne Namen oder Stimmen frei. Eine Meldung wird vertraulich bearbeitet; eine Sperre wirkt sofort.

**Gegenbeispiel 1 (Ablehnung):** Eine abgelehnte Kontaktanfrage erzeugt kein Gespräch; eine erneute Anfrage zum selben Kontakt ist ohne Freigabe nicht möglich.

**Gegenbeispiel 2 (Austritt bei offener Verbindung):** Nach Austritt wird `gueltig_bis`/`ausgetreten_am` gesetzt; die Rechteprüfung bei jedem Zugriff und vor jedem SignalR-Hinweis verhindert weitere Zustellungen.

**Gegenbeispiel 3 (doppelter Beitritt):** Ein zweiter Beitritt zur selben Initiative erzeugt keine zweite aktive Mitgliedschaft.

**Gegenbeispiel 4 (doppelte Stimme):** Eine zweite Stimme derselben Person zum selben Vorschlag überschreibt die eigene Stimme; es entsteht keine zweite Stimme.

**Gegenbeispiel 5 (Löschen während RWI-Ausfall):** Ein Beitrag wird lokal sofort ausgeblendet, Text und Verfasserzuordnung werden gemäß M09 entfernt, `widerruf_status = ausstehend`; der Beitrag bleibt als neutraler Platzhalter ohne Verfasser; nach Neustart wird der RWI-Widerruf nachgeholt; keine Wiederveröffentlichung, auch nicht durch verspäteten Indexerfolg.

**Gegenbeispiel 6 (Entwurf beim Wiederanlauf):** Der Abgleich setzt nur ausdrücklich zur Veröffentlichung freigegebene Beiträge fort; Entwürfe und Gelöschtes werden nicht fortgesetzt.

**Gegenbeispiel 7 (Zusage ist kein Beitritt):** Eine Zusage öffnet weder Gruppe noch Privatgespräch; `initiative_mitglied` bleibt unberührt.

**Gegenbeispiel 8 (gelöschter Ursprungsbeitrag):** Die Initiative bleibt bestehen; der gelöschte Ursprungsbeitrag wird nicht wiederhergestellt.

**Gegenbeispiel 9 (keine Lesebestätigung):** Es gibt keine Tabelle für Lesebestätigungen oder Anwesenheit; die Oberfläche übermittelt keine Lesezeiten (M19).

**Gegenbeispiel 10 (keine privaten Inhalte im RWI):** Gespräche, Nachrichten, Mitgliedschaften, Zusagen, Stimmen, Meldungen und Sperren liegen nur in mys; keine Indexkarte.

**Gegenbeispiel 11 (Terminwahl):** Zwei Termine, ein fremder Vorschlag und Neustart: der gewählte Vorschlag bleibt derselben Wahl zugeordnet; ein fremder Vorschlag wird abgewiesen; keine automatische Veröffentlichung; keine Vorentscheidung zur Mehrheit.

**Gegenbeispiel 12 (Nachrichten):** Nach Verbindungsabbruch wird eine neue Nachricht nachgeholt, eine ältere rückwärts geladen, eine geänderte oder gelöschte Nachricht im geladenen Ausschnitt aktualisiert; Rechte werden erneut geprüft.

## 48. Offene Punkte (Teil 4)

| Nr. | Punkt | Stand | Empfehlung | Blockiert |
|---|---|---|---|---|
| GESPRAECH-01 | Löschfristen für Nachrichten und Gespräche (E25) | `[OFF]` | Frist in der Betriebsdokumentation festlegen; nicht erfinden | WP-05a, WP-09 |
| GESPRAECH-02 | Aufbewahrung von Meldungen und Moderationsentscheidungen | `[OFF]` | Frist in der Betriebsdokumentation festlegen | WP-05a, WP-09 |
| GESPRAECH-03 | Dauer und Aufhebung einer Blockierung | `[ENT]` | unbefristet bis Aufhebung; sofortige Wirkung (E-MYS-24) | WP-05a |
| INITIATIVE-01 | Löschfristen für Gruppeninhalte (E25) | `[OFF]` | Frist in der Betriebsdokumentation festlegen | WP-05c, WP-09 |
| INITIATIVE-02 | Leitungswechsel: genaue Zustimmung | `[OFF]` | Zustimmung der Leitung und der Gruppe; sonst Gruppe schließen | WP-05c |
| INITIATIVE-03 | Abschluss und Ergebnisbeitrag: Sichtbarkeit | `[ENT]` | öffentlicher Ergebnisbeitrag nur nach ausdrücklicher Freigabe (E-MYS-34) | WP-05c |
| TERMINWAHL-01 | Stimmberechtigung und Quorum | `[ENT]` | nur Mitglieder; die Leitung bestätigt; keine automatische Mehrheit/kein Quorum (E-MYS-46) | WP-05c |
| MELDUNG-01 | Moderationsrechte und Rollen (E14) | `[ENT]` | Moderationsrecht ist die aktive Rolle `moderator` über `rolle`/`konto_rolle` (`gueltig_bis IS NULL`), geprüft mit `RolleRepository.RollenJeKontoAsync`; nur Berechtigte (E-MYS-25) | WP-05a |

## 49. Abnahme und Gegenprobe (Teil 4)

- Jede Spalte der Tabellen `kontaktanfrage`, `gespraech`, `gespraech_teilnehmer`, `nachricht`, `initiative`, `initiative_mitglied`, `zusage`, `terminwahl`, `terminwahl_vorschlag`, `terminwahl_stimme`, `termin_freigabe`, `meldung`, `sperre`, `moderationsentscheidung` ist einzeln beschrieben.
- Je Bereich ein Beispiel und ein Gegenbeispiel vorhanden.
- Offene Punkte sind als GESPRAECH-01 und GESPRAECH-02, INITIATIVE-01 und INITIATIVE-02, TERMINWAHL-01 und MELDUNG-01 geführt und mit `[OFF]` markiert; GESPRAECH-03 ist entschieden (`[ENT]`, E-MYS-24).
- Rechte beim Lesen und Schreiben sowie vor SignalR-Hinweisen geprüft; Nachrichten ohne Lücken oder Doppelungen nachladbar; keine Lesebestätigung, keine Anwesenheitsüberwachung; keine privaten Inhalte im RWI.
- Kein SQL, keine Migration, keine Programmierung.
- Gegenprobe in beide Richtungen erfolgt in WP-01/WP-05: keine Spalte im SQL, die hier fehlt, und keine Spalte hier, die im SQL fehlt.

## 50. Tabelle `weiterleitung`

**Zweck:** Umzugslauf bei Adresswechsel (README § 5.6, E22, ZM9): ordnet jeder alten, aus der alten Heimatadresse gebildeten Adresse eines öffentlichen Objekts die neue Adresse und die neue RWI-Kennung zu. **Primärschlüssel:** `alte_adresse`.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `alte_adresse` | Text | Primärschlüssel, nicht leer | die alte, aus der alten Heimatadresse gebildete Adresse des Objekts | Permalink aus der alten Heimatadresse und `beitrag_id`; einmalig je Objekt |
| `neue_adresse` | Text | nicht leer | die neue Adresse desselben Objekts | Permalink aus der neuen Heimatadresse und `beitrag_id` |
| `neue_kennung` | Text | leer erlaubt | die neue RWI-Kennung (UUIDv5) | leer, wenn das Objekt keine Karte hat; sonst aus `neue_adresse` nachgerechnet |
| `beitrag_id` | UUIDv7 | Fremdverweis auf `beitrag`, leer erlaubt | betroffener Beitrag, sofern vorhanden | Fremdverweis auf `beitrag`; nur öffentliche Beiträge |
| `angelegt_am` | Zeitpunkt | nicht leer | Zeitpunkt des Eintrags (Umzugslauf) | in UTC |

**Schlüssel und Eindeutigkeit:** `alte_adresse` ist Primärschlüssel. Je öffentlichem Objekt entsteht höchstens eine Zeile; ein erneuter Lauf aktualisiert dieselbe Zeile.

**Löschfolge:** Die Weiterleitung ist ein Umzugsnachweis und wird nicht mit dem Beitrag gelöscht; sie bleibt für die Dauer der Weiterleitung bestehen. Private Objekte (Konten, Nachrichten) erhalten keine Zeile.

## 51. Abnahme und Gegenprobe (Teil 5)

- Jede Spalte der Tabelle `weiterleitung` ist einzeln beschrieben.
- Gegenprobe in beide Richtungen: keine Spalte im SQL, die hier fehlt, und keine Spalte hier, die im SQL fehlt.
- Der Umzugslauf ändert nur öffentliche Objekte; Konten und private Nachrichten bleiben unberührt (README § 5.6).

## 52. RWI-Bezug (gebaut: Kommentarverhältnisse; alle übrigen Verknüpfungen bleiben lokal)

**Grundlage:** Betreiberentscheidungen 31.12.2026, E-MYS-140 (jede Verknüpfung öffentlicher Inhalte wird RWI-Verhältnis) und E-MYS-141 (RWI bildet nur Beziehungen ab, keine Inhalte; Knoten sind Verweise auf Datensätze, anwendungsintern über `quelle` + `schluessel`, geschlossene Welt). **Gebaut seit `MYS-12-06A`:** Kommentarverhältnisse (`baum`/`kommentar`) für Antworten auf öffentliche Beiträge. Die übrigen Verhältnisse entstehen nur, wenn zwei verschiedene öffentliche Knoten ohne personenbezogene Kennung zu verknüpfen sind; Gespräche werden nicht exportiert (`[ENT]` E-MYS-151), für Initiative, Termin, Terminwahl, Hilfegesuch und Zusage entstehen keine Verhältnisse (`[ENT]` E-MYS-153).

**Tabelle `rwi_nachhol`:** Nachhol-Liste für RWI-Verhältnisse bei Ausfall. Spalten:

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `id` | bigserial | Primärschlüssel, nicht leer | laufende Nummer des Eintrags | fortlaufend |
| `richtung` | Text | nicht leer | `an` = Mitglied eintragen, `ab` = Mitglied austragen | nur `an` oder `ab` |
| `verhaeltnis_guid` | UUID | nicht leer | Kennung des RWI-Verhältnisses | nach Abschnitt „Rechenweg der Verhältnis-Kennung" |
| `knoten_guid` | UUID | nicht leer | Kennung des Mitglieds-Knotens | `rwi_kennung` der Antwort |
| `rolle` | Text | leer erlaubt | Rolle des Mitglieds | `kommentar` |
| `verhaeltnis_art` | Text | nicht leer | Art des Verhältnisses | `kette`, `baum`, `graph` oder `geometrie` |
| `bezug` | Text | nicht leer | Bezug des Verhältnisses | `kommentar` |
| `bezeichnung` | Text | leer erlaubt | Anzeigename des Verhältnisses | `Kommentar-Thread` |
| `traeger_guid` | UUID | leer erlaubt | Träger-Knoten des Verhältnisses | `rwi_kennung` des Elternbeitrags |
| `eltern_guid` | UUID | leer erlaubt | Eltern-Knoten des Mitglieds | `rwi_kennung` des Elternbeitrags |
| `versuche` | integer | nicht leer, Standard 0 | Zahl der Fehlversuche | bei jedem Fehlversuch +1 |
| `angelegt_am` | Zeitpunkt | nicht leer | Zeitpunkt des Eintrags | in UTC |
| `zuletzt_versucht_am` | Zeitpunkt | leer erlaubt | Zeitpunkt des letzten Versuchs | in UTC |
| `erledigt_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Erledigung | leer = offen |

**Schlüssel und Eindeutigkeit:** `id` ist Primärschlüssel. Der Teilindex `ix_rwi_nachhol_offen` auf `angelegt_am` (nur offene Einträge) beschleunigt das Nachholen. Der eindeutige Teilindex `ux_rwi_nachhol_offen` auf `(richtung, verhaeltnis_guid, knoten_guid)` (nur offene Einträge) lässt dieselbe offene Handlung nicht doppelt zu; ein erneutes Einreihen tut nichts.

**Rechenweg der Verhältnis-Kennung:** `quelle = 'mys'`, `schluessel = 'verhaeltnis:kommentar:<elternbeitrag_id>'` (mit `elternbeitrag_id` in der Form `D`). Die `guid` ist **UUIDv5** über die Zeichenkette `anwendung:mys|verhaeltnis:kommentar:<elternbeitrag_id>` mit dem Namensraum `Kennung.Namensraum` (Z4) — deterministisch, doppelfrei, unabhängig vom Umzug. Öffentliche Beiträge behalten zusätzlich ihre URL-Kennung wie heute (`rwi_kennung`, `rwi_adresse`). Die Welt ist eine **geschlossene Welt**: nur Knoten mit `quelle` + `schluessel` sind bekannt.

**Träger und Mitglied:** Träger des Verhältnisses ist der öffentliche Knoten des Elternbeitrags (`traeger_guid` = `rwi_kennung` des Elternbeitrags), Mitglied ist die Antwort (`knoten_guid` = `rwi_kennung` der Antwort, `eltern_guid` = `rwi_kennung` des Elternbeitrags, `rolle = 'kommentar'`). Die Position vergibt der RWI (`MAX+10`). Die Eintragung erfolgt **erst nach der Veröffentlichung** der Antwort; beim Widerruf/Löschen wird die Antwort wieder ausgetragen.

**Bestand in mys → Zielbild RWI** (je Tabelle: was lokal bleibt und was zum Verhältnis wird):

| Tabelle / Bezug | bleibt lokal (Inhalt) | wird Verhältnis (Bezug) |
|---|---|---|
| `beitrag.elternbeitrag_id` | Antworttext, Verfasser, Zustand | `baum`/`kommentar` (`eltern_guid`, `position` in Zehnerschritten) — **gebaut** |
| `gespraech` / `gespraech_teilnehmer` / `nachricht` | bleibt lokal — kein Verhältnis (P1, E30; `[ENT]` E-MYS-151) | — |
| `initiative` / `initiative_mitglied` | Titel, Ziel, Zustand, Mitgliedschaft — die Initiative **ist** ihr Ursprungsbeitrag (`ursprung_beitrag_id` UNIQUE), Mitglieder sind kontobezogen (E30) | bleibt lokal — kein Verhältnis (`[ENT]` E-MYS-153) |
| `termin` / `terminwahl` | Termin, Vorschläge, Stimmen — der Termin **ist** sein öffentlicher Beitrag (`beitrag_id` UNIQUE), die Terminwahl ist intern (P1) | bleibt lokal — kein Verhältnis (`[ENT]` E-MYS-153) |
| `hilfegesuch` / `zusage` | Stand, Hinweis, Zusage — das Hilfegesuch **ist** sein öffentlicher Beitrag (`beitrag_id` UNIQUE), die Zusage ist kontobezogen (E30) | bleibt lokal — kein Verhältnis (`[ENT]` E-MYS-153) |

**Wahrheit und Rechte:** mys behält die Wahrheit über Inhalte und Rechte; der RWI führt nur Verweise und Verhältnisse. **Private Verhältnisse** (Gruppen, Gespräche, Moderation) werden **nicht** exportiert (P1, ZM4, E30). Gespräche, Teilnehmerlisten und Nachrichten werden **nicht** in den RWI geschrieben; die RWI-Arten `chat_teilnehmer`, `chat_nachricht`, `chat_zu` bleiben im Katalog, mys nutzt sie nicht. Aus demselben Grund entstehen für Initiative, Termin, Terminwahl, Hilfegesuch und Zusage keine Verhältnisse (`[ENT]` E-MYS-153): der öffentliche Knoten ist jeweils der Beitrag selbst, und Mitglieder wie Zusagen sind kontobezogen (E30). Nur Verhältnisse zwischen zwei verschiedenen öffentlichen Knoten und ohne personenbezogene Kennung werden geschrieben; alles andere bleibt lokal.

**Widerruf:** Löschen eines Beitrags trägt ihn aus allen Verhältnissen aus (Zielbild; Nachhol-Liste bei RWI-Ausfall). Die bestehenden Aussagen zu E1/E2 (zwei Ablagen), zum RWI-Ausfall (§ 32) und zu E30 (keine personenbezogene Kennung im RWI) bleiben unverändert gültig.

## 53. Tabelle `konto_voreinstellung` (Stufe 2, E-MYS-144/146)

**Zweck:** persönliche Voreinstellungen eines Kontos für **neue** Beiträge (Art, Ort, Empfängerkreis, übliche Uhrzeit). **Primärschlüssel:** `konto_id`. **Eindeutig:** eine Zeile je Konto.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel |
|---|---|---|---|---|
| `konto_id` | UUIDv7 | Primärschlüssel, nicht leer | Konto der Voreinstellungen | Fremdverweis auf `konto`; **eine Zeile je Konto** |
| `art` | Text | nicht leer, Standard `nicht_bestimmt` | Vorauswahl der Art neuer Beiträge | weiche Liste wie `beitrag.art` (E11, E-MYS-139); der Dienst prüft keine feste Liste |
| `ort_id` | UUIDv7 | leer erlaubt | Vorauswahl des Ortes | Fremdverweis auf `ort`; leer = Heimatort des Kontos (`konto.ort_id`) |
| `empfaengerkreis` | Text | nicht leer, Standard `nachbarschaft` | Sichtbarkeitskreis neuer Beiträge | nur `heimatort` (nur eigener Ort) oder `nachbarschaft` (Heimatort und Nachbarorte) |
| `zeit_von` | Tageszeit | leer erlaubt; nur zusammen mit `zeit_bis` | übliche Uhrzeit ab | **Vorschlag**, nie Pflicht; leer = keine Vorbelegung |
| `zeit_bis` | Tageszeit | leer erlaubt; nur zusammen mit `zeit_von` | übliche Uhrzeit bis | `zeit_bis` ≥ `zeit_von`; über Mitternacht laufende Fenster sind **nicht** zulässig (dann leer lassen) |
| `erstellt_am` | Zeitpunkt | nicht leer | Anlage | UTC |
| `zuletzt_geaendert_am` | Zeitpunkt | nicht leer | letzte Änderung | UTC; für Abgleich |

**Schlüssel und Eindeutigkeit:** `konto_id` ist Primärschlüssel; mehr als eine Zeile je Konto ist ausgeschlossen. **Rechte:** nur das eigene Konto liest und ändert; es gibt **keinen** Kontoparameter im Pfad. **Löschfolge:** Bei Kontolöschung wird die Zeile mit dem Konto gelöscht (keine Reste, keine personenbezogenen Angaben in anderen Tabellen). **Abgrenzung:** private Empfängerkreise und Gespräche gehören zu A8/`gespraech`, nicht hierher; die Zeit eines Beitrags bleibt `beitrag.zeitpunkt_am`.

## 54. Abnahme und Gegenprobe (Stufe 2)

- **Vorgaben ohne Zeile:** Fehlt eine Zeile, liefert der Dienst die Vorgaben (`art = nicht_bestimmt`, `ort_id` = Heimatort des Kontos, `empfaengerkreis = nachbarschaft`, Zeiten leer) — kein `404`.
- **Änderung wirkt nur auf neue Beiträge:** Eine geänderte Voreinstellung verändert bestehende Beiträge nicht; sie gilt nur für künftig angelegte Beiträge.
- **Kontolöschung räumt ab:** Mit dem Konto wird die Zeile in `konto_voreinstellung` gelöscht; es bleiben keine Reste.

## 55. Reichweite eines Beitrags (gebaut mit `MYS-12-14`, E-MYS-158)

**Zweck:** Die Reichweite (`kreis`) eines Beitrags bestimmt, wem er in Liste und Suche angeboten wird. Sie ist **kein Zugriffsschutz**: Ein Beitrag bleibt über seine Adresse für jeden lesbar, auch für Gäste.

**Spalte `beitrag.kreis`:** Text, nicht leer, Standard `nachbarschaft`, nur `heimatort` oder `nachbarschaft` (CHECK). Keine neue Tabelle.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel / Ableitung |
|---|---|---|---|---|
| `kreis` | Text | nicht leer, Standard `nachbarschaft` | Reichweite des Beitrags | nur `heimatort` oder `nachbarschaft`; beim Anlegen aus `konto_voreinstellung.empfaengerkreis` des Verfassers übernommen, fehlt die Voreinstellung gilt `nachbarschaft` |

**Herkunft:** Beim Anlegen eines Beitrags wird `kreis` aus `konto_voreinstellung.empfaengerkreis` des Verfassers übernommen; fehlt die Voreinstellung, gilt `nachbarschaft`. Kein neues Formularfeld in A4.

**Bearbeiten-Schreibweg (gebaut mit `MYS-12-27`, E-MYS-171):** `BeitragRepository.BearbeitenAsync` setzt `kreis = COALESCE(@Kreis, kreis)` im `UPDATE beitrag`; `kreis = null` lässt die Spalte unverändert, `heimatort`/`nachbarschaft` setzt sie. `BeitragAblaeufe.BearbeitenAsync` reicht den Wert durch und behandelt eine reine Kreisänderung wie jede andere Änderung (`bearbeitet_am`/`zuletzt_geaendert_am` neu). Keine Schemaänderung, kein RWI-Aufruf, `rwi_kennung` bleibt.

**Vererbung und Antwort (gebaut mit `MYS-12-28`, E-MYS-172):** Beim Anlegen einer Antwort setzt `BeitragAblaeufe.AntwortenAsync` `Kreis = elternteil.Kreis`; die Antwort erbt die Reichweite ihres Beitrags statt der Voreinstellung des Antwortenden. Im Bearbeiten lehnt `BeitragAblaeufe.BearbeitenAsync` einen gesetzten `kreis` bei einer Antwort (`ElternbeitragId is not null`) mit `ReichweiteGeerbt` ab; der Endpunkt antwortet `400`. Keine Schemaänderung.

**Filterregel (Dienst, nicht Oberfläche):** Liest ein angemeldetes Konto Beiträge eines Ortes, der **nicht** sein Heimatort (`konto.ort_id`) ist, werden nur Beiträge mit `kreis = 'nachbarschaft'` geliefert. Der eigene Heimatort zeigt beide Werte. Gäste (keine Sitzung) und Konten ohne `ort_id` bleiben ungefiltert — sie könnten ohnehin über die Adresse lesen; das ist gewollt. Kein neuer Pflichtparameter, kein neuer Endpunkt.

**Antwortfelder (gebaut mit `MYS-12-15`):** `kreis` wird in der Ortstreffpunktliste, in der Suche und im Verlaufskopf des Einzelbeitrags mitgeliefert.

**Ausdrückliche Grenze:** Kein Zugriffsschutz. Die Adresse (`GET /api/mys/v1/beitraege/{beitrag_id}`) bleibt offen; ein `heimatort`-Beitrag ist als Gast mit 200 lesbar. Die Reichweite ist eine Angebotsregel für Liste und Suche, keine Berechtigung.

## 56. Abnahme und Gegenprobe (Reichweite)

- Spalte `beitrag.kreis` vorhanden, Vorgabewert `nachbarschaft`, CHECK auf `heimatort`/`nachbarschaft`.
- Übernahme aus `konto_voreinstellung.empfaengerkreis`; ohne Voreinstellung `nachbarschaft`.
- Filter in Liste und Suche: fremder Ort nur `nachbarschaft`; eigener Heimatort beide; Gast und Konto ohne `ort_id` ungefiltert.
- `kreis` wird in Liste, Suche und Verlauf mitgeliefert (gebaut mit `MYS-12-15`).
- Grenze: `heimatort`-Beitrag als Gast über die Adresse mit 200 lesbar.

## 57. Tabelle `ort_lesestand` — eigener Lesestand je Ort (Stufe 2, E-MYS-173)

**Zweck:** Eigener Lesestand je Konto und Ort für den Ungelesen-Zähler am Ort (M24, Stufe 2). Der Lesestand dient **nur dem lesenden Konto** und wird **nie einem anderen** gezeigt (keine Lesebestätigung, kein „zuletzt online").

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel |
|---|---|---|---|---|
| `konto_id` | UUIDv7 | Primärschlüssel (mit `ort_id`), nicht leer | lesendes Konto | Fremdverweis auf `konto`; bei Kontolöschung mitgelöscht (`ON DELETE CASCADE`) |
| `ort_id` | UUIDv7 | Primärschlüssel (mit `konto_id`), nicht leer | Ort des Lesestands | Fremdverweis auf `ort` |
| `zuletzt_gelesen_am` | Zeitpunkt | nicht leer | Stand des Lesens | UTC; wird nur vorwärts gesetzt |

**Schlüssel und Eindeutigkeit:** Primärschlüssel `(konto_id, ort_id)` — höchstens eine Zeile je Konto und Ort. **Herkunft:** `POST /api/mys/v1/orte/{ort_id}/gelesen` setzt `zuletzt_gelesen_am` per `INSERT … ON CONFLICT DO UPDATE` mit `GREATEST(ort_lesestand.zuletzt_gelesen_am, EXCLUDED.zuletzt_gelesen_am)` — der Stand wird **nie zurückgesetzt**. **Zählregel:** `GET /api/mys/v1/orte/{ort_id}/ungelesen` zählt veröffentlichte Beiträge des Ortes mit `veroeffentlicht_am > zuletzt_gelesen_am` (ohne Lesestand: alle) **mit** Ausblendung (aktive Moderationsentscheidung `ausblenden`), Sperre (blockierter Verfasser) und Reichweite (E-MYS-158: fremder Ort nur `nachbarschaft`). Ohne diese drei Filter wäre die Zahl eine Falschauskunft. **Rechte:** nur das eigene Konto liest und setzt; kein Kontoparameter im Pfad. **Abgrenzung:** kein Zugriffsschutz, kein RWI-Aufruf, keine Spalte in `beitrag`, `konto` oder `ort`.

## 58. Tabelle `leihangebot` — Fähigkeiten und Leihangebote (Stufe 2, E-MYS-175)

**Zweck:** Strukturierte Ergänzung an einem Beitrag für Fähigkeiten und Leihangebote (M40, Stufe 2). Der öffentliche Knoten bleibt der Beitrag (E-MYS-153); die Tabelle trägt nur die Angebotsangaben und den Stand.

| Spalte | Fachlicher Typ | Schlüssel / Null | Bedeutung | Regel |
|---|---|---|---|---|
| `leihangebot_id` | UUIDv7 | Primärschlüssel, nicht leer | Kennung des Angebots | Vorgabewert `uuidv7()` |
| `beitrag_id` | UUIDv7 | eindeutig, nicht leer | Beitrag, an dem das Angebot hängt | Fremdverweis auf `beitrag`; höchstens ein Angebot je Beitrag |
| `anbietende_konto_id` | UUIDv7 | nicht leer | anbietende Person | Fremdverweis auf `konto`; wird nie in Antworten gezeigt |
| `art` | Text | nicht leer | Art des Angebots | `faehigkeit` oder `leihe` |
| `gegenstand` | Text | nicht leer | Gegenstand oder Fähigkeit | 3 bis 80 Zeichen (nach `Trim()`) |
| `stand` | Text | nicht leer | Zustand des Angebots | `angeboten` oder `zurueckgezogen` |
| `angeboten_am` | Zeitpunkt | nicht leer | Zeitpunkt des Angebots | UTC |
| `zurueckgezogen_am` | Zeitpunkt | leer erlaubt | Zeitpunkt der Rücknahme | bei `zurueckgezogen` gesetzt |

**Schlüssel und Eindeutigkeit:** Primärschlüssel `leihangebot_id`; `beitrag_id` ist eindeutig — ein zweiter Anlegeversuch zum selben Beitrag liefert die bestehende Zeile (`ON CONFLICT (beitrag_id) DO NOTHING`). Index `ix_leihangebot_offen` auf `(stand, angeboten_am DESC, leihangebot_id)` für die offene Liste. **Herkunft:** `POST /api/mys/v1/beitraege/{beitrag_id}/leihangebot` legt an (nur eigener, veröffentlichter Beitrag); `DELETE /api/mys/v1/leihangebote/{leihangebot_id}` zieht zurück (nur eigenes, idempotent); `GET /api/mys/v1/leihangebote` listet offene Angebote mit Ausblendung (aktive Moderationsentscheidung `ausblenden`) und Sperre (blockierter Verfasser, Sicht des aufrufenden Kontos) wie im Ortstreffpunkt (E-MYS-158). **Rechte:** gültige Sitzung; Schreibwege erfordern eine bestätigte Ortszugehörigkeit (`DarfSchreiben`); Antworten tragen keine fremde Konto-Kennung, nur den Anzeigenamen (Rückfall „Unbekannt"). **Abgrenzung:** keine Verfügbarkeitsliste, keine Anschrift, kein RWI-Aufruf, keine Spalte in `beitrag`, `konto` oder `ort`.

## 59. Treffpunkte, Hashtags, Lesungen, Gruppen (Stufe 2.5)

**Gebaut mit `MYS-13-02`:** 59.1 (ohne `ueberschrift`), 59.2 und 59.3. **Gebaut mit `MYS-13-03`:** Leseendpunkt `GET /api/mys/v1/themen/{tag}` auf 59.2. **Gebaut mit `MYS-13-04`:** die beiden Leseendpunkte `GET /api/mys/v1/personen/{kontoId}/beitraege` und `GET /api/mys/v1/personen/{kontoId}` auf 59.1 (ohne Datenbankänderung). **Gebaut mit `MYS-13-05`:** 59.7 (`konto_verbundenheit`) und die Relevanzliste auf 59.3. **Vertrag; umgesetzt in MYS-13-02 (Daten und Dienst), 13-03 (Thementreffpunkt), 13-04 (persönlicher Treffpunkt, Ortstreffpunkt), 13-05 (Relevanz, Lesungen, Filter), 13-06 (Gruppe), 13-07 (Kontakte), 13-08 (Radius, Nachzug).** Zielbild in der Sprache der vorhandenen Abschnitte; kein SQL, das schon gebaut wäre. Grundlage: E-MYS-178 … 185.

### 59.1 `beitrag` — Treffpunktart

- `beitrag.treffpunktart text NOT NULL DEFAULT 'persoenlich_und_ort'`, `CHECK (treffpunktart IN ('persoenlich_und_ort','nur_ort'))`; `nur_ort` = Verlautbarung (E-MYS-183). Gebaut mit `MYS-13-02`.
- **Herkunft:** gelesen von `GET /api/mys/v1/personen/{kontoId}/beitraege` (nur `persoenlich_und_ort`, MYS-13-04) und `GET /api/mys/v1/personen/{kontoId}` (Konto-Kopf, MYS-13-04); `treffpunktart` steht außerdem in `PinnwandZeile` und im Beitragskopf.
- `beitrag.ueberschrift text NULL` (höchstens 120 Zeichen, optional) — die Liste zeigt Überschrift (falls vorhanden) und die ersten 200 Zeichen. `[VOR]` (bleibt offen).

### 59.2 `hashtag` und `beitrag_hashtag`

- `hashtag(hashtag_id uuid PRIMARY KEY DEFAULT uuidv7(), tag text NOT NULL UNIQUE, angelegt_am timestamptz)`; `tag` normiert (klein, nur Buchstaben/Ziffern, ohne `#`). Gebaut mit `MYS-13-02`.
- `beitrag_hashtag(beitrag_id, hashtag_id, quelle text NOT NULL CHECK (quelle IN ('user','ki')), PRIMARY KEY (beitrag_id, hashtag_id))`, Index `ix_beitrag_hashtag_hashtag` auf `(hashtag_id)`, höchstens fünf Zeilen mit `quelle = 'user'` je Beitrag (Regel im Dienst, E-MYS-184). Gebaut mit `MYS-13-02`.
- **Herkunft:** gelesen von `GET /api/mys/v1/themen/{tag}` (MYS-13-03); beide Quellen zählen gleich, `quelle = 'ki'` bleibt ungenutzt.

### 59.3 `beitrag_lesung`

- `beitrag_lesung(beitrag_id, konto_id, gelesen_am, PRIMARY KEY (beitrag_id, konto_id))`, Index `ix_beitrag_lesung_beitrag` auf `(beitrag_id)`; Zähler = `COUNT(*)`, keine Zählspalte (E-MYS-180). Gebaut mit `MYS-13-02`.
- **Auslöser:** `POST /api/mys/v1/beitraege/{beitrag_id}/lesung` wird beim **Öffnen der Beitragsseite** ausgelöst (`beitrag.js`, nur angemeldet und nicht der eigene Beitrag, genau einmal je Seitenaufruf); in Listen wird nicht gezählt (MYS-13-05).

### 59.4 `gruppe` und `gruppe_mitglied`

**Gebaut mit `MYS-13-06`.**

- `gruppe(gruppe_id uuid PRIMARY KEY DEFAULT uuidv7(), name text NOT NULL, name_norm text NOT NULL, sichtbarkeit text NOT NULL CHECK (sichtbarkeit IN ('oeffentlich_kommentierbar','oeffentlich_lesbar','privat')), ersteller_konto_id uuid NOT NULL REFERENCES konto(konto_id), ort_id uuid NOT NULL REFERENCES ort(ort_id), angelegt_am timestamptz NOT NULL, geloescht_am timestamptz NULL)`; eindeutig nur für öffentliche Gruppen: **Teilindex** `ux_gruppe_name_norm` `UNIQUE (name_norm) WHERE sichtbarkeit <> 'privat' AND geloescht_am IS NULL` (E-MYS-185); Index `ix_gruppe_ort` auf `(ort_id)`. `name_norm` = `lower(trim(name))` mit zusammengezogenen Leerzeichen (Umlaute bleiben), dieselbe Regel im Dienst (`GruppenRegeln.NormalisiereName`), nicht in der Datenbank.
- `gruppe_mitglied(gruppe_id uuid NOT NULL REFERENCES gruppe(gruppe_id) ON DELETE CASCADE, konto_id uuid NOT NULL REFERENCES konto(konto_id) ON DELETE CASCADE, rolle text NOT NULL CHECK (rolle IN ('ersteller','moderator','mitglied')), beitritt_am timestamptz NOT NULL, PRIMARY KEY (gruppe_id, konto_id))`.
- `beitrag.gruppe_id uuid NULL REFERENCES gruppe(gruppe_id)` per `ALTER TABLE beitrag ADD COLUMN IF NOT EXISTS`, Index `ix_beitrag_gruppe` auf `(gruppe_id) WHERE gruppe_id IS NOT NULL`. Ein Beitrag mit `gruppe_id` gehört zum Gruppentreffpunkt und erscheint nicht auf A2/A14/Suche/Themen/persönlichem Treffpunkt (dort `gruppe_id IS NULL`).
- **Herkunft:** `POST /api/mys/v1/gruppen` legt an (Ersteller sofort Mitglied `ersteller`); `GET /api/mys/v1/gruppen?ort_id=` listet öffentliche des Ortes plus eigene; `GET /api/mys/v1/gruppen/{id}` Kopf; `GET /api/mys/v1/gruppen/{id}/beitraege` Gruppenbeiträge; `POST`/`DELETE /api/mys/v1/gruppen/{id}/beitritt`; `GET`/`POST /api/mys/v1/gruppen/{id}/mitglieder` und `DELETE …/mitglieder/{kontoId}`. Mitgliedschaft als geschlossenes RWI-Verhältnis `mitglied_von` (Art 15, § 59.5).

### 59.5 RWI-Verhältnisse aus mys (Träger → Mitglied)

**Gebaut mit `MYS-13-02A`:** die drei Verhältnisse `verfasser`, `standort_von` und `thema` samt Knoten und Nachhol-Liste `rwi_knoten_nachhol`. Die übrigen Verhältnisse (`kontakt`, `blockiert`, `chat_teilnehmer`, `chat_nachricht`, `chat_zu`) folgen mit den späteren Paketen.

- `verfasser` (Beitrag → Konto), `standort_von` (Beitrag → Ort), `thema` (Thema-Knoten → Beitrag), `kontakt`, `blockiert`, `chat_teilnehmer`, `chat_nachricht`, `chat_zu`.
- Interne Knoten: `mys|konto:<id>`, `mys|ort:<id>`, `mys|thema:<tag>`, `mys|gruppe:<id>`, `mys|gespraech:<id>`, `mys|beitrag:<id>`; Kennung UUIDv5 über `Kennung.Namensraum` mit `"anwendung:mys|<schluessel>"` (das NuGet-Paket 0.1.0 kennt `Kennung.AusAnwendung` nicht).
- `thema`-Knoten sind `oeffentlich`, alle übrigen `geschlossen` (E-MYS-178).

**Gebaut mit `MYS-13-02A`:**

| Verhältnis | Kennung | `art` | `bezug` | Träger | Mitglied | `rolle` | Bezeichnung |
|---|---|---|---|---|---|---|---|
| Verfasser | `verhaeltnis:verfasser:<beitrag_id>` | `graph` | `verfasser` | RWI-Kennung des Beitrags | `mys|konto:<verfasser_konto_id>` | `verfasser` | `Verfasser` |
| Standort | `verhaeltnis:standort:<beitrag_id>` | `graph` | `standort_von` | RWI-Kennung des Beitrags | `mys|ort:<ort_id>` | `standort` | `Standort` |
| Thema | `verhaeltnis:thema:<tag>` | `graph` | `thema` | `mys|thema:<tag>` | RWI-Kennung des Beitrags | `beitrag` | `Thema` |

- **Sichtbarkeit:** `mys|konto:<id>` und `mys|ort:<id>` sind `geschlossen`, `mys|thema:<tag>` ist `oeffentlich`. Im Rumpf der Verhältnisse bleibt `sichtbarkeit = oeffentlich`; das RWI leitet `geschlossen` aus geschlossenen Mitgliedern ab (Z12) — mys rechnet das nicht selbst.
- **Anhängen statt Ersetzen:** `NachholenAsync` hängt beim `an` zuerst an und legt das Verhältnis nur bei `NichtGefunden` an; für `thema` ist das zwingend, weil ein `PUT` mit vollständiger Mitgliederliste alle früheren Beiträge des Themas austragen würde. Vor den Verhältniszeilen werden die offenen Knotenzeilen gesichert.
- **Widerruf/Löschen:** je Verhältnis eine `ab`-Zeile (Mitglied austragen); Knoten bleiben stehen.
- **Nachhol-Liste `rwi_knoten_nachhol`:** `id bigserial PRIMARY KEY`, `knoten_guid uuid NOT NULL`, `quelle text NOT NULL`, `schluessel text NOT NULL`, `sichtbarkeit text NOT NULL CHECK (sichtbarkeit IN ('oeffentlich','geschlossen'))`, `versuche integer NOT NULL DEFAULT 0`, `angelegt_am timestamptz NOT NULL`, `zuletzt_versucht_am timestamptz`, `erledigt_am timestamptz`; eindeutiger Teilindex `ux_rwi_knoten_nachhol_offen` auf `(knoten_guid) WHERE erledigt_am IS NULL`. Eigene Tabelle, weil `rwi_nachhol` `verhaeltnis_art` und `bezug` verlangt (E-MYS-188).
- **Kein Inhalt:** nur Kennungen, Schlüssel, Rollen; kein Text, kein Anzeigename, keine Adresse.

### 59.6 Hinweis

`rwi_nachhol` bleibt die Nachhol-Liste; Inhalte gehen nie hinaus (E-MYS-178).

### 59.7 `konto_verbundenheit`

- `konto_verbundenheit(konto_id uuid PRIMARY KEY REFERENCES konto(konto_id) ON DELETE CASCADE, verbindungen integer NOT NULL DEFAULT 0 CHECK (verbindungen >= 0), stand_am timestamptz NOT NULL)`. Gebaut mit `MYS-13-05`.
- **Herkunft:** Spiegel aus `verbindungen` des RWI-Knotens (`GET /api/v1/rwi/{guid}` mit `X-Rwi-Schluessel`, Kennung `KnotenKennung.Konto(kontoId)`), keine eigene Wahrheit, keine Zählspalte am Beitrag. Bei einer Relevanz-Anfrage werden die Verfasser der gelieferten Seite (höchstens 20 verschiedene) einmal je Anfrage nachgeschlagen und per Upsert auf `konto_id` mit `stand_am = jetzt` geschrieben; höchstens 20 Abrufe je Relevanzseite, 1 s Zeitgrenze je Abruf, keine Wiederholungsschleife.
- **Ausfall:** Ausfall, `401`, `403`, `404`, fremde oder unlesbare Antwort ⇒ der gespeicherte Wert bleibt (Vorgabe `0`); der Leser bekommt keinen Fehler. Die Sortierung läuft mit `LEFT JOIN konto_verbundenheit` und `COALESCE(verbindungen, 0)`.
- **Verwendung:** dritte Stufe der Relevanzreihenfolge auf A14 (E-MYS-181); kein Zugriffsschutz, keine Auswertung über die Zahl hinaus.

## 60. Kontaktliste und Sperre im RWI `[ENT]`

**Gebaut mit `MYS-13-07` (E-MYS-195).**

- **Kontakt = beidseitig angenommene Kontaktanfrage** (`kontaktanfrage.zustand = 'angenommen'`). Keine eigene Tabelle, keine Spalte `kontakt`; ein Kontakt entsteht nur über eine Annahme.
- **Index:** `ix_kontaktanfrage_angenommen` auf `kontaktanfrage (von_konto_id, an_konto_id) WHERE zustand = 'angenommen'`.
- **Endpunkte:** `GET /api/mys/v1/kontakte` (angemeldet, sonst `401`; Liste nach Anzeigename, dann Konto-Kennung; `limit` Standard 100, höchstens 200; Antwort `{"kontakte":[{"kontoId","anzeigename","ort","gespraechId","schreibbar","gesperrtVonGegenueber"}],"hatMehr":…}`; `schreibbar = false`, wenn eine Sperre in irgendeiner Richtung aktiv ist; Kontakte bleiben auch gesperrt sichtbar). `POST /api/mys/v1/kontakte/{kontoId}/gespraech` (sucht die angenommene Anfrage, gibt das vorhandene Einzelgespräch zurück oder legt es über `GespraechRepository.AnlegenAsync` samt beiden Teilnehmern an; idempotent dank `ux_gespraech_kontaktanfrage`; `200` mit `{"gespraechId":…}`; kein Kontakt → `404`; aktive Sperre → `403`; ohne Sitzung → `401`).
- **RWI-Verhältnisse** (alle über `RwiVerhaeltnisAblaeufe` und die Nachhol-Liste `rwi_knoten_nachhol`, `NachholenAsync`; RWI-Ausfall lässt die lokale Handlung nie scheitern):
  - `kontakt` (Art 22, symmetrisch): Kennung `verhaeltnis:kontakt:<kleinere konto-id>:<groessere konto-id>`, Träger = Konto der kleineren Kennung, Mitglieder = beide Konten, `rolle = kontakt`, `bezug = kontakt`. Eintragen beim Annehmen, widerrufen beim Beenden (`zustand = 'beendet'`).
  - `blockiert` (Art 23): Kennung `verhaeltnis:blockiert:<sperrer>:<gesperrter>`, Träger = sperrendes Konto, Mitglied = gesperrtes Konto, `rolle = blockiert`, `bezug = blockiert`. Eintragen bei `POST /sperren`, widerrufen bei `DELETE /sperren/{id}`.
  - `chat_teilnehmer` (Art 17): Kennung `verhaeltnis:chat_teilnehmer:<gespraech_id>`, Träger = Gesprächsknoten `mys|gespraech:<id>` (geschlossen), Mitglied = Konto-Knoten je Teilnehmer, `rolle = teilnehmer`, `bezug = chat_teilnehmer`. Eintragen beim Anlegen eines Einzelgesprächs (beide Konten) und eines Gruppenraums (Leitung und beitretende Mitglieder), widerrufen beim Austritt und beim Beenden des Gesprächs.
  - `chat_zu` (Art 19): Kennung `verhaeltnis:chat_zu:<gespraech_id>`, Träger = Gesprächsknoten, Mitglied = öffentlicher Beitragsknoten (RWI-Kennung des Bezugsbeitrags), `rolle = beitrag`, `bezug = chat_zu`. Nur wenn das Einzelgespräch über eine Kontaktanfrage mit `bezug_beitrag_id` entstanden ist; ohne Bezug kein Verhältnis.
- **`chat_nachricht` (Art 18) bleibt ungenutzt:** Nachrichten sind Inhalte und bleiben in mys (E-MYS-178/195).
- **Bestandsnachzug** vorhandener Kontakte, Sperren und Gespräche ist nicht Teil dieses Pakets und folgt mit `MYS-13-08`.

**Änderungsprotokoll:** 0.31 · 01.01.2027 — `MYS-13-07`: neuer Abschnitt 60 „Kontaktliste und Sperre im RWI" (Kontakt = angenommene Kontaktanfrage, Index `ix_kontaktanfrage_angenommen`, Endpunkte `GET /kontakte` und `POST /kontakte/{kontoId}/gespraech`, RWI-Verhältnisse `kontakt`/`blockiert`/`chat_teilnehmer`/`chat_zu`, `chat_nachricht` ungenutzt, Bestandsnachzug mit `MYS-13-08`). 0.30 · 01.01.2027 — `MYS-13-05`: neuer Unterabschnitt 59.7 `konto_verbundenheit` (Spalten, Herkunft als Spiegel aus `verbindungen` des RWI-Knotens, höchstens 20 Abrufe je Relevanzseite, Ausfall ⇒ gespeicherter Wert), Verweis bei 59.3 auf den Auslöser „Öffnen der Beitragsseite".

## 61. Nachbarschaftsradius und Bestandsnachzug `[ENT]`

**Gebaut mit `MYS-13-08` (E-MYS-196, E-MYS-197).** Keine neue Tabelle, keine neue Spalte.

- **Systemeinstellung `MeetYourStreet:Nachbarschaft:RadiusM`** (E-MYS-196): ganze Zahl in Metern, Vorgabe **8000**, erlaubt **1000 bis 50000**; leer/fehlend ergibt 8000; jeder andere Wert verweigert den Start mit deutscher Meldung (wie eine fehlende Heimatadresse). Geprüft in `Nachbarschaftsradius.Pruefe` (`src/Mys.Core/Nachbarschaftsradius.cs`), als Singleton `NachbarschaftsradiusEinstellung` bereitgestellt. Kein Konto-Radius, keine Nutzereinstellung.
- **Wirkung auf `GET /api/mys/v1/orte/{ortId}/nachbarn`:** zusätzlich `ort_nachbar.entfernung_m <= Radius`; weiterhin höchstens 20, Ordnung `rang`. Der Radius ersetzt nicht die Anzeigegrenze, er schneidet ab.
- **`GET /api/mys/v1/meta`** nennt den Wert additiv als `nachbarschaft.radiusM`; `mys` und `rwi` bleiben unverändert.
- **Startübersicht „Für dich" und Relevanzliste:** der Radius wird nur dort angewandt, wo tatsächlich Nachbarorte herangezogen werden. Heute ist das nicht der Fall (die Relevanz liest genau einen `ort_id`); es wurde nichts umgebaut. Die einzige Stelle, die den Radius liest, ist `OrteEndpunkte.NachbarnAsync` (und `MetaEndpunkte.MetaAsync` für die Ausgabe).
- **Werkzeug `tools/Mys.Nachzug`** (E-MYS-197): Logik in `src/Mys.Data/NachzugAblauf.cs`, Aufruf `dotnet run --project tools/Mys.Nachzug -c Release -- [--probelauf] [--grenze N] [--art <name>]`. Ermittelt den Bestand per SQL und reiht fehlende Knoten und Verhältnisse über die vorhandenen Abläufe und Nachhol-Listen (`rwi_nachhol`, `rwi_knoten_nachhol`) ein. Bezugsarten: `beitrag` (veröffentlichte Beiträge ohne `rwi_kennung`), `kontakt` (angenommene `kontaktanfrage` ohne `kontakt`-Verhältnis), `mitglied_von` (`gruppe_mitglied` ohne `mitglied_von`), `blockiert` (aktive `sperre` ohne `blockiert`), `kommentar` (Antworten ohne `kommentar`-Verhältnis), `thema` (Hashtag-Bezüge ohne `thema`), `standort_von` (Verlautbarungen ohne `standort_von`). `--probelauf` zählt nur und schreibt nichts; `--grenze` Vorgabe **200** je Art; `--art` beschränkt auf eine Bezugsart. Ausgabe je Art `art;offen;eingereiht;fehler`, am Ende `summe;offen;eingereiht;fehler`. Rückgabewert `0`, solange `fehler = 0` — auch bei RWI-Ausfall (die Einträge bleiben in der Nachhol-Liste); `1` bei Fehlern, `2` bei Argumentfehlern.
- **Idempotenz:** Ein Bezug gilt als eingereiht, sobald eine `an`-Zeile in `rwi_nachhol` mit passendem `bezug` und passender `verhaeltnis_guid` existiert (offen oder erledigt). Ein zweiter Lauf reiht nichts Neues ein. Keine Inhalte, keine Löschungen, kein Widerruf im Nachzug.
- **Kein Einbau in den Dienststart, kein Timer, kein Endpunkt** — der Betreiber ruft das Werkzeug auf.

**Änderungsprotokoll:** 0.32 · 02.01.2027 — `MYS-13-08`: neuer Abschnitt 61 „Nachbarschaftsradius und Bestandsnachzug" (Einstellung, Grenzen, Wirkung auf `/orte/{id}/nachbarn`, Werkzeug samt Rückgabewerten, Idempotenz, kein Dienststart-Einbau); ORT-05 fortgeschrieben.
