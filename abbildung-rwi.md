# MeetYourStreet · abbildung-rwi.md

**Fassung:** 0.8 · **Stand:** 24.12.2026 · **Rolle:** Schnittstellen · **Rang:** erklärt die Zuordnung, definiert den RWI-Vertrag nicht (README § 5.1)

**Geltungsbereich:** WP-00d, erster Durchgang: Abbildung der mys-Fachbegriffe auf die RWI-Klassen. `docs/01-mys-schnittstelle.md` folgt in einem eigenen Durchgang. Kein Programmcode, kein SQL, keine Änderung am RWI.

**RWI-Quellen (nur gelesen):** `~/webprojects/rwi/docs/02-api-vertrag.md` (API-Vertrag v1, Stand 17.12.2026) und `~/webprojects/rwi/datastructure.md` (Fassung 2.1, Stand 17.12.2026). Was dort nicht belegt ist, ist hier als **ungeprüft** oder **Vorschlag** markiert.

**Grundsatz:** Der RWI ist eine Kartei (Finder), mys ist die Quelle. Öffentliche Indexkarten nur für Aushänge, ausdrücklich veröffentlichte Termine und öffentliche Ergebnisse. Private Gespräche, Zusagen, Mitgliedschaften, Abstimmungen, Meldungen und interne Treffpunkte nie ins RWI. **Keine personenbezogene Benutzerkennung im RWI** (E30).

## 1. Die neun RWI-Klassen (belegt)

| Klasse | liegt in | Aufgabe | mys-Bezug |
|---|---|---|---|
| **RWI** | Tabelle `rwi` | Objekt: Kennung, URL, Suchschlüssel | Indexkarte eines öffentlichen Beitrags |
| **Time** | Spalten `time_von`, `time_bis` in `rwi` | Zeitpunkt oder Spanne (Unix-Sekunden UTC) | Veröffentlichungszeit oder Terminzeit |
| **TimeExtended** | Tabelle `time_extended` | Serien, Regeln, Ausnahmen, Zeitzone, Dauer | wiederkehrende oder mehrtägige Termine |
| **Location** | Spalten `loc_lat`, `loc_lon`, `loc_lat2`, `loc_lon2` in `rwi` | Koordinate (Grad, WGS 84) | Anker des Ortes |
| **LocationExtended** | Tabelle `location_extended` | Geometrie, Adresse, Verwaltungsnamen | nur wenn ein Ort genauer belegt ist |
| **ObjectType** | Tabelle `object_type` | grobe, schnell filterbare Einteilung | Art des Beitrags |
| **ObjectRelation** | Spalten `vorgaenger_guid`, `nachfolger_guid`, `gruppe_guid` in `rwi` | Vorgänger, Nachfolger, Gruppe | Antwort auf Elternbeitrag; Themenseite |
| **ObjectRelationExtended** | `relation_extended` + `rel_mitglied` | Kette, Baum, Graph, Geometrie | nur wenn eine geordnete Relation belegt ist |
| **MetaData** | Spalten `meta_*` in `rwi` | Eigner, Knoten, Verweise auf Zusatzklassen | Herkunft, Erstellzeit, Widerruf |

**Belegte Endpunkte (API-Vertrag v1):** `GET /api/v1/meta`, `GET /api/v1/rwi/{guid}`, `GET /api/v1/rwi/by-url?url=…`, `PUT /api/v1/rwi`, `DELETE /api/v1/rwi/{guid}`, `GET /api/v1/feed`, `GET /api/v1/now`, `GET /api/v1/relations/{relGuid}`, `GET /api/v1/relations/{relGuid}/subtree`, `GET /api/v1/types`. **Nicht belegt:** Anmeldung, Volltextsuche, Schreibweg für den Typ-Katalog, Empfehlungen/Ranking (API-Vertrag § 4).

## 2. Abbildung der mys-Fachbegriffe (Tabelle aus README § 5.3)

| mys-Fachbegriff | RWI-Klasse | URL-Muster (mys-Adresse, Vorschlag) | Mitgegebene Felder | Bewusst nicht im RWI |
|---|---|---|---|---|
| **Öffentlicher Beitrag (Aushang)** | `RWI` + `Time` + `Location` + `ObjectType` + `MetaData` | `https://<heimatadresse>/b/<zufallskennzeichen>` (Vorschlag, ungeprüft) | `url` = Permalink; `time.von`/`time.bis` = Veröffentlichung als Zeitpunkt; `location.lat`/`lon` = Anker des Ortes; `typeId` = Art; `meta.owner` = keine personenbezogene Kennung (E30; optional technische Instanzkennung, falls der Vertrag sie verlangt); `meta.erstellt` = Zeitpunkt der Karte | Text, Verfasser, Zustand, Anzeigename, Kontokennung, Volltext, Anhänge, Lesebestätigung, Anwesenheit |
| **Antwort** | `RWI` + `ObjectRelation` (`vorgaengerGuid`) | `https://<heimatadresse>/b/<zufallskennzeichen>` (Vorschlag) | `url` = Permalink der Antwort; `time.von`/`time.bis` = Veröffentlichung; `location` = Anker; `typeId` = Art; `relations.vorgaengerGuid` = Elternbeitrag; `meta.owner` = keine personenbezogene Kennung | Text, Verfasser, Zustand, Kontokennung |
| **Öffentlicher Termin** | `RWI` + `Time` + `Location` + `ObjectType` + `MetaData`; bei Serie/Zeitraum `TimeExtended` | `https://<heimatadresse>/t/<zufallskennzeichen>` (Vorschlag) | `url` = Permalink; `time.von`/`time.bis` = tatsächlicher Beginn/Ende in UTC; `location` = Anker; `typeId` = Termin; `extended.time` = Serie/Regel/Zeitzone/Dauer, wenn belegt; `meta.owner` = keine personenbezogene Kennung | Veröffentlichungszeit (bleibt in mys), interne Terminwahl, Stimmen, Mitglieder, private Absprachen |
| **Öffentliches Ergebnis** | `RWI` + `Time` + `Location` + `ObjectType` + `MetaData` | `https://<heimatadresse>/e/<zufallskennzeichen>` (Vorschlag) | `url` = Permalink; `time.von`/`time.bis` = Veröffentlichung; `location` = Anker; `typeId` = Art; `meta.owner` = keine personenbezogene Kennung | interne Texte, Mitglieder, Stimmen, Zusagen, private Absprachen |
| **Thema (Stufe 1)** | `ObjectRelation` (`gruppeGuid`) am Beitrag | `https://<heimatadresse>/thema/<zufallskennzeichen>` (Vorschlag) | `relations.gruppeUrl` = URL der Themenseite; das RWI trägt nur die Auffindbarkeit; gelesen wird das Bündel aus mys | Beitragstexte, Mitgliedschaften, Abonnements |
| **Thema (Stufe 2)** | kein zusätzlicher RWI-Schreibweg | — | öffentliche Beiträge bleiben einzeln auffindbar; Themen abonnieren und Beiträge bündeln übernimmt mys | — |
| **Hilfegesuch** | `RWI` nur für den Aushang (Gesuch) | wie öffentlicher Beitrag | `url`, `time`, `location`, `typeId`, `meta.owner` = keine personenbezogene Kennung | Stand (`gesucht`, `hilfe_gefunden`, `erledigt`), helfende Person, Kontaktanfrage, private Absprachen |
| **Initiative** | `RWI` nur für den Ursprungsbeitrag und das öffentliche Ergebnis | wie öffentlicher Beitrag/Ergebnis | `url`, `time`, `location`, `typeId`, `meta.owner` = keine personenbezogene Kennung | Mitgliedschaft, Leitung, Zusagen, interne Terminwahl, Gruppenraum, private Absprachen |
| **Ort** | kein RWI-Objekt | — | — | der Ort ist ein Anker und eine Ansicht, kein Aushang |
| **Private Nachricht** | kein RWI-Objekt | — | — | P1: private Inhalte nie ins RWI |
| **Konto** | kein RWI-Objekt | — | — | keine personenbezogene Benutzerkennung (E30) |
| **Zusage, Mitgliedschaft, Abstimmung, Meldung, Sperre, interner Treffpunkt** | kein RWI-Objekt | — | — | private oder interne Inhalte; keine Indexkarte |

**URL-Muster:** Die konkreten mys-Adressen sind in README § 5.3/§ 5.6 nicht festgelegt. Die genannten Muster sind **Vorschläge** und in WP-00d/README zu bestätigen. Der RWI-Vertrag verlangt nur eine kanonische `http`/`https`-URL mit Rechnernamen; die Kennung entsteht daraus als UUIDv5. Adressen tragen Zufallskennzeichen, keine Personennamen (ZM6).

## 3. Veröffentlichen, Widerrufen, Wiederanlauf und RWI-Ausfall (E29)

### 3.1 Reihenfolge beim Veröffentlichen

1. **Lokal sichern:** Beitrag in mys anlegen (`zustand = unveroeffentlicht`, `idempotenz_schluessel`, Text, Verfasser, Ort, Art). Noch nicht sichtbar.
2. **Karte anlegen:** `PUT /api/v1/rwi` mit `url`, `time`, `location`, `typeId`, `relations`, `meta.owner` (keine personenbezogene Kennung). Antwort `201` (neu), `200` (vorhanden und ergänzt) oder `409` (Kollision). Die Karte ist die Indexkarte; der Text bleibt in mys.
3. **In mys sichtbar:** `zustand = veroeffentlicht`, `veroeffentlicht_am` setzen. Die Unsichtbarkeit vorher gewährleistet mys (ZM2).
4. **SignalR:** Erst nach erfolgreicher Speicherung und Veröffentlichung `Changed` mit Bereich `board`, `calendar` oder `poll` senden; keine Texte, Namen oder Kennungen im Hinweis (README § 3.8).

**Wiederholte Kartenanlage:** `PUT /api/v1/rwi` ist doppelfrei; dieselbe URL ergibt dieselbe `guid` und dasselbe Objekt. Ein zweiter Anlegeversuch mit demselben `idempotenz_schluessel` und demselben Konto liefert denselben Beitrag; abweichender Inhalt ist ein Konflikt. Ein verspäteter Anlegeauftrag nach Löschung wird über den kurzlebigen Idempotenz-Nachweis (IDEMPOTENZ-01, entschieden: 24 Stunden, `[ENT]`) abgefangen.

### 3.2 Widerrufen

- **Löschen heißt widerrufen:** `DELETE /api/v1/rwi/{guid}` (Antwort `204` oder `404`). Das Objekt verschwindet aus Suchen, bleibt aber über seine Kennung lesbar (RWI Z10).
- **In mys:** Text und Verfasserzuordnung werden entfernt (M09, ZM5); `zustand = widerrufen`, `widerruf_status = ausstehend`; nach bestätigtem Widerruf `widerruf_status = bestaetigt` und `rwi_widerrufen_am`.
- **RWI-Ausfall:** Beitrag lokal sofort ausblenden; Text und Verfasserzuordnung gemäß M09 entfernen; den Widerruf dauerhaft als `widerruf_status = ausstehend` erkennen und nachholen. Ein verspäteter Indexerfolg veröffentlicht nicht wieder.
- **Keine personenbezogene Kennung:** Die RWI-Karte trägt keine Kontokennung (E30); die leere Fundstelle bleibt lesbar.

### 3.3 Wiederanlauf

- Der Abgleich setzt nur Beiträge fort, die ausdrücklich zur Veröffentlichung freigegeben sind (`zustand = unveroeffentlicht` oder `veroeffentlicht` mit `veroeffentlichungs_status` in `nicht_indexiert`, `indexiert`, `fehlgeschlagen`).
- **Entwürfe werden nie durch Abgleich veröffentlicht.** `widerrufen` und `geloescht` werden nicht fortgesetzt.
- Widerrufe mit `widerruf_status = ausstehend` werden nachgeholt, auch wenn `verfasser_konto_id` leer ist; maßgeblich sind `beitrag_id`, `rwi_kennung` und `widerruf_status`.
- Maßgeblich für die Idempotenz sind `idempotenz_schluessel` und `rwi_kennung`; es entstehen keine Duplikate.

### 3.4 RWI-Ausfall

- Bekannte Ortsbeiträge bleiben über die mys-Datenbank lesbar; eine vollständige Umkreissuche wird nicht vorgetäuscht (M01).
- RWI-Ausfall ist weder SignalR- noch Netzausfall.
- Neue Beiträge bleiben unveröffentlicht, bis der Abgleich sie veröffentlicht; Entwürfe bleiben Entwürfe.

## 4. Kennung und Abgleich (ZM1)

- **`guid` ist immer die UUIDv5 der Adresse.** Der RWI berechnet sie aus der kanonischen URL; mys kann sie mit `ItKuemmerer.Rwi.Core` vorrechnen. Dieselbe URL ergibt dieselbe Kennung (RWI Z4).
- **Abgleich über `GET /api/v1/rwi/by-url?url=…`:** Die URL wird kanonisiert, die Kennung berechnet, das Objekt geliefert (`200`), `404` wenn nichts indiziert ist, `400` wenn die URL unbrauchbar ist.
- **ZM1 als Prüffall:** mys rechnet dieselbe Kennung wie `GET /api/v1/rwi/by-url`. Die Prüfung erfolgt in WP-04/WP-05.
- **Kollision:** Gleiche `guid` mit anderer `url` ist ein `409` und wird abgewiesen, nicht überschrieben (RWI Z5).
- **Wiederholte Kartenanlage:** `PUT /api/v1/rwi` ist idempotent; `200` bei vorhandenem Objekt, `201` bei neuem, `409` bei Kollision.

## 5. Offener RWI-Schreibweg (RWI-O3) als Betriebsgrenze

Der RWI-Vertrag v1 hat **keine Anmeldung** und damit einen offenen Schreibweg (RWI-O3). mys beherrscht das nur, solange der RWI nicht frei erreichbar ist. Daraus folgen drei Betriebsgrenzen, die nicht umgangen werden:

1. Der RWI wird **nicht** ins offene Netz gestellt, sondern nur für den mys-Dienst erreichbar gebunden.
2. Der RWI erlaubt **kein CORS**; der Browser spricht ihn nie an.
3. **Vor** dem ersten öffentlichen Betrieb ist die RWI-Entscheidung O3 zu treffen. Bis dahin ist mys nur lokal oder im Tailnet zu betreiben.

**Keine Umgehung:** Kein zweiter Schreibweg, kein direkter Browserzugriff, keine gemeinsame Datenbank, keine Änderung am RWI. mys ist Verbraucher des RWI, nicht dessen Betreiber.

## 6. Beispiele je Zuordnung

1. **Öffentlicher Beitrag:** A veröffentlicht in Orsbeck einen Aushang. mys sichert lokal, legt die Karte mit `url = https://<heimatadresse>/b/<zufallskennzeichen>`, `time.von = time.bis = Veröffentlichungszeit`, `location.lat/lon = Anker Orsbeck`, `typeId = Nachricht`, `meta.owner = null` (keine personenbezogene Kennung) an, setzt in mys sichtbar und sendet danach `Changed` Bereich `board`.
2. **Antwort:** B antwortet. Die Antwort erhält eine eigene Karte mit `relations.vorgaengerGuid` = Karte des Elternbeitrags; der Text bleibt in mys.
3. **Öffentlicher Termin:** Ein Termin am Samstag 10:00–12:00 Uhr Ortszeit wird mit `time.von`/`time.bis` in UTC und `location` = Anker angelegt; die Veröffentlichungszeit bleibt in mys; die interne Terminwahl bleibt in mys.
4. **Öffentliches Ergebnis:** Die Leitung veröffentlicht einen Ergebnistext; er erhält eine eigene Karte; Mitglieder, Stimmen und interne Absprachen bleiben in mys.
5. **Thema:** Ein Beitrag wird einem Thema zugeordnet; `relations.gruppeUrl` verweist auf die Themenseite; das Bündel wird aus mys gelesen.
6. **Hilfegesuch:** Der Aushang (Gesuch) hat eine Karte; der Stand und die helfende Person bleiben in mys; die Kontaktanfrage ist privat und hat keine Karte.
7. **Initiative:** Der Ursprungsbeitrag und das öffentliche Ergebnis haben Karten; Mitgliedschaft, Leitung, Zusagen und interne Terminwahl haben keine Karte.
8. **Private Nachricht:** Keine Karte; der Inhalt bleibt in mys (P1).
9. **Ort:** Kein RWI-Objekt; der Ort ist ein Anker und eine Ansicht.
10. **Zusage, Mitgliedschaft, Abstimmung, Meldung, Sperre:** Keine Karte; diese Inhalte bleiben in mys.

## 7. Ungeprüfte Punkte und offene Entscheidungen

| Nr. | Punkt | Stand | Vorschlag | Blockiert |
|---|---|---|---|---|
| RWI-01 | Konkrete mys-URL-Muster für Beiträge, Termine, Ergebnisse, Themen | `[OFF]` | Vorschläge `/b/`, `/t/`, `/e/`, `/thema/` mit Zufallskennzeichen; in WP-00d/README bestätigen | WP-00d, WP-05 |
| RWI-02 | Genaue `typeId`-Werte für die mys-Arten | `[OFF]` | Arten aus README § 11; Startinhalt im RWI (E16) | WP-02, WP-05 |
| RWI-03 | Ob `meta.owner` eine technische Instanzkennung trägt | `[OFF]` | leer lassen; keine personenbezogene Kennung (E30); technische Kennung nur, falls der Vertrag sie verlangt | WP-05 |
| RWI-04 | RWI-O3 vor öffentlichem Betrieb | `[OFF]` | Betriebsgrenzen aus § 5 einhalten; O3 vor öffentlichem Betrieb entscheiden | WP-09 |
| RWI-05 | `extended.time` für Serien/Zeiträume | `[OFF]` | nur setzen, wenn der Termin es belegt; sonst `time.von`/`time.bis` | WP-05 |

## 8. Abnahme und Gegenprobe

- Die Tabelle aus README § 5.3 ist je mys-Fachbegriff ausgeführt: RWI-Klasse, URL-Muster (Vorschlag), mitgegebene Felder, bewusst nicht im RWI.
- Öffentliche Indexkarten nur für Aushänge, ausdrücklich veröffentlichte Termine und öffentliche Ergebnisse; private Gespräche, Zusagen, Mitgliedschaften, Abstimmungen, Meldungen und interne Treffpunkte nie ins RWI; keine personenbezogene Benutzerkennung (E30).
- Veröffentlichen, Widerrufen, Wiederanlauf und RWI-Ausfall in der Reihenfolge E29 beschrieben; Entwürfe werden nie durch Abgleich veröffentlicht.
- `guid` ist immer die UUIDv5 der Adresse; Abgleich über `GET /api/v1/rwi/by-url`; ZM1 als Prüffall; wiederholte Kartenanlage idempotent.
- RWI-O3 als Betriebsgrenze benannt, nicht umgangen; je Zuordnung ein Beispiel.
- Keine Endpunkte oder Felder erfunden; was nicht belegt ist, ist als ungeprüft oder Vorschlag markiert.
- Kein Programmcode, kein SQL, keine Änderung am RWI.
