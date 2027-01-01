# MeetYourStreet · Schnittstelle von mys

**Fassung:** 0.43 · **Stand:** 01.01.2027 · **Rolle:** Schnittstellen · **Geltungsbereich:** WP-00d, zweiter Durchgang; Einbau-Abschnitt aus WP-07; RWI-Anbindung (Zielbild) aus WP-11; Konto-Voreinstellungen aus WP-12-02; Start „Für dich" mit Lesestand aus WP-12-04; Kommentarverhältnisse aus WP-12-06A; Reichweite eines Beitrags aus WP-12-14; Reichweite sichtbar aus WP-12-15; Benachrichtigungen aus WP-12-16; Termine aus dem Composer mit Ganztags-Regel aus WP-12-17; Termin im Beitrag sichtbar und Absage durch den Verfasser aus WP-12-18; Termin ändern aus WP-12-19; A11 zeigt nur lesbare Termine aus WP-12-20; Absage erreicht die Zusager aus WP-12-21; Erinnerung vor dem Termin aus WP-12-22; Antwort auf den eigenen Beitrag aus WP-12-23; Kontaktanfrage in der Benachrichtigungsliste aus WP-12-24; Kontaktanfrage annehmen oder ablehnen aus WP-12-25; RWI-Vertrag 2.5 und private Beziehungen im RWI aus WP-13-01; Treffpunktart, Hashtags und Lesungen aus WP-13-02; RWI-Knoten und Treffpunkt-Verhältnisse aus WP-13-02A; Thementreffpunkt aus WP-13-03; persönlicher Treffpunkt und Konto-Kopf aus WP-13-04. Kein SQL, keine Änderung am RWI, keine Änderung an `datastructure.md` oder `uistructure.md`.

**Quellen:** README §§ 3.2–3.9, 5, 7; VORAB-PLAN.md WP-00d; `uistructure.md` A1–A11 (nur für die Zuordnung der Ansichten); `abbildung-rwi.md` (RWI-Zuordnung). **Was nicht belegt ist, bleibt als Vorschlag markiert.** Die Endpunkte sind teils offen (UI-01); die hier genannten Pfade sind Vorschläge, keine erfundenen Zusagen.

## 1. Grundlagen

- **Basis:** `/api/mys/v1`; beim Einbau in einen Wirt konfigurierbar (M48, README § 3.3). Die Oberfläche spricht nur mys an, nie den RWI.
- **Format:** JSON (`application/json; charset=utf-8`); Fehler als Problem Details (`application/problem+json`) mit `type`, `title`, `status`, `detail`, `instance`. Jeder Fehler erscheint in der Oberfläche als Satz in einfacher Sprache mit Vorschlag; der technische Code steht klein darunter (M16).
- **Schreibweise der Anfragefelder:** Anfragefelder tragen die hier genannten Namen in Kleinschreibung mit Unterstrich (`ursprung_beitrag_id`, `ergebnis_beitrag_id`, `idempotenz_schluessel`); die abweichende Schreibweise ohne Unterstrich wird nicht angenommen (`400`).
- **Art, Ort und Zeit des Aushangs (`[ENT]`, E-MYS-139):** `art` ist optional; fehlt, leer oder nur Leerraum → `nicht_bestimmt` (Standard, „keine Art gewählt"); jeder andere nicht-leere Wert wird übernommen (die acht bisherigen Arten bleiben gültig, der Dienst prüft keine feste Liste). `ort` ist optional als Objekt `{ "name": "…", "lat": 51.1, "lon": 6.15 }`: `name` 1–120 Zeichen nach Trim, `lat`/`lon` nur beide zusammen (`lat` −90..90, `lon` −180..180); nur `lat` oder nur `lon` → `400` `eingabe`. `zeitpunktAm` ist optional, ISO 8601 mit oder ohne Offset, wird auf UTC normalisiert und mit `Z` zurückgegeben; zulässiger Bereich 2000-01-01 bis 2100-01-01, sonst `400` `eingabe`. Antwortfelder in Einzelbeitrag, Ortstreffpunkt und Suche: `art`, `ortNennung`, `geoLat`, `geoLon`, `zeitpunktAm` (jeweils `null`, wenn nicht angegeben).
- **Treffpunktart, Hashtags und Lesungen (`[ENT]`, E-MYS-180/183/184, WP-13-02):** `POST /api/mys/v1/beitraege` nimmt optional `treffpunktart` (`persoenlich_und_ort` | `nur_ort`, Standard `persoenlich_und_ort`; anderer Wert → `400` `eingabe`) und gibt es in der Antwort zurück. Die Antworten von `GET /api/mys/v1/beitraege` (Ortstreffpunkt), `GET /api/mys/v1/suche` und `GET /api/mys/v1/beitraege/{beitrag_id}` (Verlaufskopf) tragen zusätzlich `treffpunktart`, `hashtags` (Liste der normierten Tags ohne `#`) und `lesungen` (Zahl). Hashtags werden beim Anlegen und Bearbeiten aus dem Text gelesen (höchstens fünf, `quelle = user`); die Zahl der Lesungen wird in der Abfrage mitgezählt, keine Zählspalte.
- **Reichweite (`kreis`, `[ENT]`, E-MYS-158):** Jeder Beitrag trägt `kreis` (`heimatort` | `nachbarschaft`). Beim Anlegen wird der Wert aus `konto_voreinstellung.empfaengerkreis` des Verfassers übernommen; fehlt die Voreinstellung, gilt `nachbarschaft`. Kein Pflichtfeld in der Anfrage. Die Antworten auf `POST /api/mys/v1/beitraege` und `POST /api/mys/v1/beitraege/{beitrag_id}/antworten` liefern `kreis` mit; ebenso die Antworten von `GET /api/mys/v1/beitraege` (Ortstreffpunkt), `GET /api/mys/v1/suche` und `GET /api/mys/v1/beitraege/{beitrag_id}` (Verlaufskopf) (WP-12-15). Filterregel: Ein angemeldetes Konto sieht in einem Ort, der nicht sein Heimatort (`konto.ort_id`) ist, in Liste und Suche nur `nachbarschaft`-Beiträge; der eigene Heimatort zeigt beide, Gäste und Konten ohne `ort_id` bleiben ungefiltert. **Kein Zugriffsschutz:** Die Adresse bleibt offen.
- **Entfallenes Feld `thema`:** Das freie Thema (M14) entfällt in Stufe 1 (Betreiberentscheidung 31.12.2026, E-MYS-139). Ein mitgesendetes Feld `thema` in `POST /api/mys/v1/beitraege` oder `PATCH /api/mys/v1/beitraege/{beitrag_id}` wird **ignoriert** (nicht gespeichert, nicht weiterverarbeitet); die Antwortfelder `thema_id`/`thema_name` entfallen.
- **Wiederholte Aufträge:** einheitlicher `idempotenz_schluessel`, **global eindeutig** für den Vorgang `anlegen` (nicht je Konto und Vorgang); gleicher Schlüssel mit demselben Inhalt liefert dasselbe Ergebnis; abweichender Inhalt ist `409`; derselbe Schlüssel liefert einem anderen Konto nie einen fremden Beitrag; für `bearbeiten` und `widerrufen` gilt die `beitrag_id`.
- **Kein zweiter Schreibweg:** Änderungen nur über die Webschnittstelle; SignalR ist nur ein Hinweis nach erfolgreicher Speicherung (V4). Keine Datenbank von außen, kein direkter RWI-Zugriff aus dem Browser.
- **Rechte:** Der Dienst prüft bei jedem Zugriff (V4). Eine Echtzeitverbindung ist kein Zugriffsrecht.
- **Keine Zugangsdaten, keine feste Betreiber-Domain:** Die Heimatadresse ist Konfiguration der Instanz (A1–A5, ZM8); Betreiberangaben sind Konfiguration (O1).

## 2. Vorgänge

Die Spalten folgen dem Auftrag: Aufrufer, Recht, Eingabe, Erfolg, Wiederholung, Fehler, Sichtbarkeit, Hinweisbereich. **Endpunkte sind Vorschläge**, soweit nicht belegt (`GET /api/mys/v1/meta` ist durch M01 belegt; `realtime` durch README § 3.8).

| Vorgang | Vorschlag Endpunkt | Aufrufer | Recht | Eingabe | Erfolg | Wiederholung | Fehler | Sichtbarkeit | Hinweisbereich |
|---|---|---|---|---|---|---|---|---|---|
| **Anlegen (Beitrag)** | `POST /api/mys/v1/beitraege` | Nachbar | Konto mit bestätigter Ortszugehörigkeit | Text 10–2.000 Zeichen, `idempotenz_schluessel`; optional `art` (Standard `nicht_bestimmt`), optional `ort` (`{name, lat, lon}`), optional `zeitpunktAm` (E-MYS-139) | `201` mit `beitrag_id`; zuerst lokal gesichert, dann indexiert, dann veröffentlicht (E29) | Schlüssel global eindeutig für `anlegen`; gleicher Schlüssel + gleicher Inhalt → derselbe Beitrag; abweichender Inhalt → `409`; anderem Konto nie fremder Beitrag | `400` Eingabe, `401` nicht angemeldet, `403` nicht bestätigt, `409` Konflikt, `503` RWI-Ausfall (lokal gesichert) | öffentlich nach Veröffentlichung; vorher unsichtbar | `board` nach Veröffentlichung |
| **Beiträge lesen** | `GET /api/mys/v1/beitraege?ort_id=&limit=&vor_veroeffentlicht_am=&vor_beitrag_id=&art=&von=&bis=` (bestätigt, E-MYS-51, E-MYS-52) | Gast/Nachbar | keine | `ort_id`, `limit` (1–50), Keyset des letzten Eintrags, `art` (mehrfach), `von` und `bis` (halboffen) | `200`; `{beitraege, vor}`, veröffentlichte Beiträge des Ortes, neueste zuerst | wiederholbar, Keyset ohne Doppeleinträge | `400` | öffentlich | `board` |
| **Thementreffpunkt** | `GET /api/mys/v1/themen/{tag}?ort_id=&ueberall=&limit=&vor_veroeffentlicht_am=&vor_beitrag_id=` (MYS-13-03, E-MYS-184) | Gast/Nachbar | keine | `tag` im Pfad (normiert: nur Buchstaben/Ziffern, klein, höchstens 50 Zeichen; unbrauchbar → `400`); `ort_id` Pflicht, wenn `ueberall` nicht `true`; `ueberall=true` ignoriert `ort_id`; `limit` 1–50 (Vorgabe 20); Keyset nur gemeinsam | `200`; `{beitraege, vor, tag, hatMehr}`, Zeilen wie Ortstreffpunkt, neueste zuerst; unbekannter Tag → `200` mit leerer Liste, kein `404` | wiederholbar, Keyset ohne Doppeleinträge | `400` (Tag, `ort_id`, `limit`, Keyset) | öffentlich; Ausblendung und Sperre gelten immer, Reichweite E-MYS-158 bei gesetztem `ort_id` | keiner (nur Lesen, kein RWI, kein SignalR) |
| **Persönlicher Treffpunkt** | `GET /api/mys/v1/personen/{kontoId}/beitraege?limit=&vor_veroeffentlicht_am=&vor_beitrag_id=` (MYS-13-04, E-MYS-182/183) | Gast/Nachbar | keine | `kontoId` im Pfad (GUID; unbrauchbar → `404` durch die Routenbindung); `limit` 1–50 (Vorgabe 20); Keyset nur gemeinsam | `200`; `{beitraege, vor, hatMehr}`, Zeilen wie Ortstreffpunkt (inklusive `treffpunktart`), nur `zustand = veroeffentlicht` und `treffpunktart = persoenlich_und_ort` (Verlautbarungen fehlen), neueste zuerst; unbekanntes Konto → `200` mit leerer Liste | wiederholbar, Keyset ohne Doppeleinträge | `400` (`limit`, Keyset) | öffentlich; Ausblendung und Sperre gelten immer, keine Reichweitenprüfung (E-MYS-158) | keiner (nur Lesen, kein RWI, kein SignalR) |
| **Konto-Kopf** | `GET /api/mys/v1/personen/{kontoId}` (MYS-13-04, E-MYS-191) | Gast/Nachbar | keine | `kontoId` im Pfad (GUID) | `200`; genau `{konto_id, anzeigename, ort_name}` (`ort_name` = Heimatort-Name aus `ort`, `null` wenn kein Ort gesetzt); kein `email`, kein `zustand` | wiederholbar | `404` bei unbekanntem oder gelöschtem Konto | öffentlich | keiner (nur Lesen, kein RWI, kein SignalR) |
| **Beitrag lesen (Permalink)** | `GET /api/mys/v1/beitraege/{beitrag_id}` (bestätigt, E-MYS-55) | Gast/Nachbar | keine | `beitrag_id` (Kopf oder Antwort) | `200`; `{ beitrag, antworten }`, Antworten chronologisch aufsteigend; der Kopf trägt zusätzlich `initiative_id`, `initiative_titel` (nur beim Ursprungsbeitrag einer Initiative) und `initiative_mitglied` (nur für den Anrufer; Gast `false`) (E-MYS-78); bei `art = Termin` zusätzlich `termin` (`termin_id`, `titel`, `beschreibung`, `beginn_am`, `ende_am`, `ganztaegig`, `zeitzone`, `sichtbarkeit`, `zustand`, `abgesagt_am`, `absage_grund`), sonst `null` (E-MYS-162, E-MYS-163); zusätzlich `leihangebot` (`leihangebot_id`, `art`, `gegenstand`, `angeboten_am`) oder `null`, nur für angemeldete Konten, keine Konto-Kennung (E-MYS-177); zusätzlich `treffpunktart`, `hashtags`, `lesungen` (WP-13-02); zusätzlich `verfasser_konto_id` (GUID, `null` bei gelöschtem/entferntem Verfasser) (MYS-13-04) | wiederholbar | `404` bei unbekannt/nicht veröffentlicht | öffentlich | `board` |
| **Lesung vermerken** | `POST /api/mys/v1/beitraege/{beitrag_id}/lesung` (E-MYS-180, WP-13-02) | Nachbar | gültige Sitzung; Beitrag veröffentlicht | — | `204`, kein Inhalt; je Konto und Beitrag eine Zeile; eigener Beitrag zählt nicht (keine Zeile) | wiederholtes Setzen idempotent (`ON CONFLICT DO NOTHING`) | `401` ohne Sitzung, `404` unbekannt oder nicht veröffentlicht | `no-store`; kein RWI | keiner |
| **Bearbeiten** | `PATCH /api/mys/v1/beitraege/{beitrag_id}` (bestätigt, E-MYS-40, E-MYS-139) | Verfasser | nur eigener Beitrag | Text; optional `art`, `ort`, `zeitpunktAm`, `kreis` (`heimatort`\|`nachbarschaft`; Feld fehlt = unverändert, `null`/ungültig → `400`; bei einer Antwort ist `kreis` nicht änderbar → `400`; `null`/leer = leeren; `art` leer → `nicht_bestimmt`) | `200`; `bearbeitet_am` gesetzt; `beitrag_id` und `rwi_kennung` bleiben | über `beitrag_id`; gleicher Inhalt → dasselbe Ergebnis | `400`, `401`, `403`, `404`, `409` | öffentlich; Bearbeitung gekennzeichnet | `board` |
| **Löschen/Widerrufen** | `DELETE /api/mys/v1/beitraege/{beitrag_id}` (bestätigt, E-MYS-38) | Verfasser | nur eigener Beitrag | Bestätigung | `204`; Text und Verfasserzuordnung entfernt; RWI widerrufen; `widerruf_status` | über `beitrag_id`; wiederholtes Löschen ist idempotent | `401`, `403`, `404`; bei RWI-Ausfall lokal sofort ausgeblendet, Widerruf nachgeholt | sofort aus dem Ortstreffpunkt; RWI-Karte widerrufen | `board` |
| **Antworten** | `POST /api/mys/v1/beitraege/{beitrag_id}/antworten` (bestätigt, E-MYS-37) | Nachbar | Konto mit bestätigter Ortszugehörigkeit | Text, `idempotenz_schluessel`; Art, Ort und Reichweite erben vom Elternteil | `201` mit `beitrag_id` der Antwort; `elternbeitrag_id` gesetzt | gleicher Schlüssel + gleicher Inhalt → dieselbe Antwort | `400`, `401`, `403`, `404` (auch nicht veröffentlichter Elternteil), `409` | öffentlich; Antwort auf Antwort möglich | `board` |
| **Zusagen** | `POST /api/mys/v1/beitraege/{beitrag_id}/zusagen` (bestätigt, E-MYS-32) | Nachbar | Konto mit bestätigter Ortszugehörigkeit | — | `201` neu / `200` schon zugesagt; Zusage, kein Beitritt | doppelte Betätigung erzeugt keine zweite Zusage; erneutes Zusagen reaktiviert dieselbe Zeile | `401`, `403`, `404` | nur Organisation sieht die Zusageliste | `board` |
| **Zusage zurücknehmen** | `DELETE /api/mys/v1/beitraege/{beitrag_id}/zusagen` (bestätigt, E-MYS-32) | Nachbar | eigene Zusage | — | `204`; `zustand = zurueckgezogen` | wiederholte Rücknahme idempotent | `401`, `403`, `404` | Zusageliste der Organisation | `board` |
| **Hilfegesuch eröffnen** | `POST /api/mys/v1/beitraege/{beitrag_id}/hilfegesuch` (bestätigt, E-MYS-31) | Verfasser | nur eigener, veröffentlichter Beitrag | optional `hinweis` | `201` neu / `200` schon vorhanden mit `hilfegesuch_id` | zweiter Aufruf liefert dasselbe Hilfegesuch, kein zweites | `401`, `403`, `404`, `409` | öffentlich in der offenen Liste | `board` |
| **Offene Hilfegesuche** | `GET /api/mys/v1/hilfegesuche` (bestätigt, E-MYS-31) | Nachbar | gültige Sitzung | — | `200`; Liste nur `stand = gesucht`, neueste zuerst | wiederholbar | `401` | öffentlich | `board` |
| **Hilfegesuch: Stand setzen** | `PATCH /api/mys/v1/hilfegesuche/{hilfegesuch_id}` (bestätigt, E-MYS-31) | suchende Person | nur suchende Person | `stand` (`hilfe_gefunden`, `erledigt`, `gesucht`) | `200`; Stand gesetzt; `erledigt` setzt `geschlossen_am` | unzulässiger Übergang → `409` | `400`, `401`, `403`, `404`, `409` | öffentlich nur `gesucht` | `board` |
| **Zusageliste** | `GET /api/mys/v1/beitraege/{beitrag_id}/zusagen` (bestätigt, E-MYS-32) | Organisation (Verfasser) | nur Verfasser | — | `200`; Liste aktiver Zusagen | wiederholbar | `401`, `403`, `404` | nur Organisation | `board` |
| **Beitreten** | `POST /api/mys/v1/initiativen/{initiative_id}/mitglieder` | Nachbar | Konto mit bestätigter Ortszugehörigkeit; Initiative aktiv | keine Eingabe | `201` neu / `200` schon Mitglied mit `{ initiative_id }`; aktive Mitgliedschaft | gleichzeitiger Doppelbeitritt erzeugt keine zweite aktive Mitgliedschaft | `401`, `403`, `404`, `409` | Mitgliederliste nur intern; Gruppenraum nur für Mitglieder | `inbox`/`board` |
| **Austreten** | `DELETE /api/mys/v1/initiativen/{initiative_id}/mitglieder/{konto_id}` | Mitglied | eigene Mitgliedschaft | — | `204`; `gueltig_bis`/`ausgetreten_am`; Zugriff endet sofort | wiederholter Austritt idempotent | `401`, `403`, `404` | Zugriff sofort beendet; keine weiteren Hinweise | `inbox`/`board` |
| **Kontakt anfragen** | `POST /api/mys/v1/kontaktanfragen` | Nachbar | Konto mit bestätigter Ortszugehörigkeit | Empfänger, optional Bezug, kein freier Nachrichtentext; `anKontoId` darf fehlen, wenn `bezugBeitragId` gesetzt ist — dann ist der Empfänger der Verfasser dieses Beitrags (eigener Beitrag → `400`) | `201`; `zustand = offen` | doppelte Betätigung erzeugt keine zweite offene Anfrage | `400`, `401`, `403`, `404`, `409` | Absender und Bezug sichtbar; kein freier Text | `inbox`; Oberflächenweg: `kontaktanfragen.html` |
| **Kontakt annehmen** | `POST /api/mys/v1/kontaktanfragen/{id}/annehmen` | Empfänger | nur Empfänger | — | `200`; `zustand = angenommen`; Gespräch entsteht | wiederholte Annahme idempotent | `401`, `403`, `404`, `409` | erst nach Annahme können beide schreiben | `inbox`; Oberflächenweg: `kontaktanfragen.html` |
| **Kontakt ablehnen** | `POST /api/mys/v1/kontaktanfragen/{id}/ablehnen` | Empfänger | nur Empfänger | — | `200`; `zustand = abgelehnt`; kein Gespräch | wiederholte Ablehnung idempotent | `401`, `403`, `404` | keine erneute Anfrage ohne Freigabe | `inbox`; Oberflächenweg: `kontaktanfragen.html` |
| **Kontakt zurückziehen** | `POST /api/mys/v1/kontaktanfragen/{id}/zurueckziehen` | Absender | nur Absender | — | `200`; `zustand = zurueckgezogen` | wiederholte Rücknahme idempotent | `401`, `403`, `404` | keine erneute Anfrage ohne Richtungswechsel | `inbox`; Oberflächenweg: `kontaktanfragen.html` |
| **Eigene Kontaktanfragen** | `GET /api/mys/v1/kontaktanfragen` | Nachbar | Konto mit bestätigter Ortszugehörigkeit | — | `200`; Liste eigener offener Anfragen (eingehend und ausgehend); die Antwort trägt zusätzlich `gegenueberAnzeigename` (Anzeigename der anderen Seite, `null`, wenn nicht ermittelbar) | wiederholbar | `401`, `403` | nur eigene; keine fremde Anfrage | `inbox`; Oberflächenweg: `kontaktanfragen.html` |
| **Eigene Gespräche** | `GET /api/mys/v1/gespraeche` | Nachbar | Konto mit bestätigter Ortszugehörigkeit | — | `200`; Liste eigener aktiver Gespräche samt letzter Sequenz; die Antwort trägt zusätzlich `gegenueberAnzeigename` (Anzeigename der anderen Seite, `null`, wenn nicht ermittelbar), `ungelesen` (Ganzzahl), `letzteNachricht` (Text, auf 140 Zeichen gekürzt, `null` wenn die letzte Nachricht gelöscht ist oder es keine gibt), `letzteNachrichtAm` (Zeitpunkt, `null` möglich) und `titel` (bei Einzelgespräch Anzeigename der Gegenseite, bei Gruppenraum Titel der Initiative) | wiederholbar | `401`, `403` | nur eigene aktive Gespräche | `inbox` |
| **Benachrichtigungen lesen** | `GET /api/mys/v1/benachrichtigungen` (E-MYS-160, WP-12-16; E-MYS-165, WP-12-21; E-MYS-166, WP-12-22; E-MYS-167, WP-12-23; E-MYS-168, WP-12-24) | Nachbar | gültige Sitzung; Ort aus dem Konto, kein Parameter | — | `200`; `{ gesehen_am, nachrichten, anfragen, antworten, erinnerungen, absagen, neuigkeiten, gesamt }`; `gesehen_am` ist die gespeicherte Schwelle oder `null`; `nachrichten`, `anfragen`, `antworten`, `erinnerungen`, `absagen` und `neuigkeiten` sind Listen mit je höchstens einer Zeile `{ art, anzahl, titel, zeit }` (`art` = `nachricht`, `anfrage`, `antwort`, `erinnerung`, `absage` bzw. `neuigkeit`); `anfragen` erscheint nur, wer Empfänger einer offenen Kontaktanfrage ist, seit dem Lesestand; `antworten` erscheint nur, wessen eigener Beitrag beantwortet wurde, seit dem Lesestand; `erinnerungen` erscheint nur, wer zugesagt hat, und nur für Termine innerhalb der nächsten 24 Stunden; `absagen` erscheint nur, wer zugesagt hat; `gesamt` = Summe aller sechs `anzahl`; Reihenfolge strukturell: `nachrichten` vor `anfragen` vor `antworten` vor `erinnerungen` vor `absagen` vor `neuigkeiten` | wiederholbar | `401` | nur eigenes Konto; keine Gastvariante | — |
| **Benachrichtigungen als gelesen markieren** | `POST /api/mys/v1/benachrichtigungen/gesehen` (E-MYS-160, WP-12-16) | Nachbar | gültige Sitzung | — | `204`, kein Inhalt; `konto.benachrichtigungen_gesehen_am` gesetzt | wiederholtes Setzen idempotent | `401` | nur eigenes Konto | — |
| **Lesestand setzen** | `POST /api/mys/v1/gespraeche/{id}/gelesen` | Teilnehmer | aktiver Teilnehmer | — | `204`, kein Inhalt | wiederholtes Setzen idempotent | `401`, `403`, `404` | nur aktive Teilnehmer; bekannter Verweis öffnet kein fremdes Gespräch | `inbox` |
| **Nachricht senden** | `POST /api/mys/v1/gespraeche/{id}/nachrichten` | Teilnehmer | aktiver Teilnehmer | Text, `idempotenz_schluessel` | `201` mit `nachricht_id` und `sequenz` | gleicher Schlüssel + gleicher Inhalt → dieselbe Nachricht; abweichender Inhalt → `409` | `400`, `401`, `403`, `404`, `409` | nur aktive Teilnehmer; kein fremdes Gespräch | `inbox` |
| **Nachricht bearbeiten** | `PATCH /api/mys/v1/nachrichten/{id}` | Absender | nur Absender, aktiver Teilnehmer | Text | `200`; `bearbeitet_am` gesetzt | über `nachricht_id`; gleicher Inhalt → dasselbe Ergebnis | `400`, `401`, `403`, `404` | nur aktive Teilnehmer | `inbox` |
| **Nachricht löschen** | `DELETE /api/mys/v1/nachrichten/{id}` | Absender | nur Absender, aktiver Teilnehmer | — | `204`; `zustand = geloescht`, Text geleert; Platzhalter bleibt in der Sequenz | wiederholtes Löschen idempotent | `401`, `403`, `404` | Platzhalter ohne Text; Sequenz bleibt | `inbox` |
| **Nachrichtenverlauf/Nachholen** | `GET /api/mys/v1/gespraeche/{id}/nachrichten?vorSequenz=&nachSequenz=&limit=` | Teilnehmer | aktiver Teilnehmer | — | `200`; Liste (vorwärts nach `nachSequenz`, rückwärts vor `vorSequenz`); gelöschte/ausgeblendete Nachrichten als Platzhalter ohne Text | wiederholbar | `401`, `403`, `404` | nur aktive Teilnehmer; bekannter Verweis öffnet kein fremdes Gespräch | `inbox` |
| **Gespräch beenden** | `POST /api/mys/v1/gespraeche/{id}/beenden` | Teilnehmer | aktiver Teilnehmer | — | `200`; Gespräch und Teilnahmen beendet; Zugriff endet sofort | wiederholtes Beenden idempotent | `401`, `403`, `404` | Zugriff endet sofort | `inbox` |
| **Melden** | `POST /api/mys/v1/meldungen` | Nachbar | Konto mit bestätigter Ortszugehörigkeit | Ziel-Art, Ziel-ID, Grund | `201`; vertraulich | doppelte Meldung erzeugt keine zweite offene Meldung | `400`, `401`, `403`, `404` | nur Berechtigte sehen Meldung und beigefügten Inhalt | `inbox` (nur Berechtigte) |
| **Blockieren** | `POST /api/mys/v1/sperren` | Nachbar | Konto mit bestätigter Ortszugehörigkeit | blockiertes Konto | `201`; wirkt sofort | doppelte Sperre erzeugt keine zweite aktive Sperre | `400`, `401`, `403`, `404`, `409` | wirkt sofort gegen Anfragen, Einladungen, direkte Nachrichten | `inbox`; Oberflächenweg: `blockierungen.html` |
| **Blockierung aufheben** | `DELETE /api/mys/v1/sperren/{sperre_id}` | Blockierender | eigene Sperre | — | `204`; `aufgehoben_am` | wiederholte Aufhebung idempotent | `401`, `403`, `404` | Wirkung endet | `inbox`; Oberflächenweg: `blockierungen.html` |
| **Eigene Blockierungen** | `GET /api/mys/v1/sperren` (WP-12-26) | Nachbar | gültige Sitzung; **keine** bestätigte Ortszugehörigkeit nötig | — | `200`; Liste eigener aktiver Sperren, absteigend nach `erstelltAm`; je Eintrag `{ sperreId, anzeigename, erstelltAm }` (`anzeigename` `null`, wenn nicht ermittelbar); keine Konto-Kennung, kein fremder Eintrag | wiederholbar | `401` | nur eigene aktive Sperren | `inbox`; Oberflächenweg: `blockierungen.html` |
| **Meldeeingang** | `GET /api/mys/v1/meldungen` | Moderation | aktive Rolle `moderator` | — | `200`; Liste offener Meldungen (Grund, meldende Person, `ziel_art`, `ziel_id`, Zustand, Zeiten) | wiederholbar | `401`, `403` | nur Berechtigte; keine Meldung und keine meldende Person für Nicht-Berechtigte | `inbox` (nur Berechtigte) |
| **Meldung ansehen** | `GET /api/mys/v1/meldungen/{meldung_id}` | Moderation | aktive Rolle `moderator` | — | `200`; eine Meldung | wiederholbar | `401`, `403`, `404` | nur Berechtigte | `inbox` (nur Berechtigte) |
| **Entscheiden** | `POST /api/mys/v1/meldungen/{meldung_id}/entscheidung` | Moderation | aktive Rolle `moderator` | `entscheidung` (`ausblenden`/`sperren`/`keine_massnahme`), `begruendung` (Pflicht) | `200`; Entscheidung protokolliert; bei `sperren` Konto gesperrt | zweiter Entscheid abgewiesen | `400`, `401`, `403`, `404`, `409` | nur Berechtigte; Ausblenden wirkt für alle | `inbox` (nur Berechtigte) |
| **Terminwahl: Stimme** | `PUT /api/mys/v1/terminwahl/{terminwahl_id}/stimmen/{vorschlag_id}` | Mitglied | nur Mitglieder der Initiative | `{ stimme: 'ja' \| 'nein' }` | `200`; eigene Stimme gesetzt oder geändert | je Person und Vorschlag eine Stimme; Änderung überschreibt | `400`, `401`, `403`, `404` | Summen nur für die Gruppe | `poll` |
| **Terminwahl: bestätigen** | `POST /api/mys/v1/terminwahl/{terminwahl_id}/bestaetigen` | Leitung | nur Leitung | `{ gewaehlter_vorschlag_id }` derselben Wahl | `200`; `zustand = bestaetigt`; gewählter Vorschlag dauerhaft bestimmt | wiederholte Bestätigung idempotent; fremder Vorschlag → `400`/`409` | `400`, `401`, `403`, `404`, `409` | intern; keine automatische Veröffentlichung | `poll` |
| **Terminwahl: Vorschläge** | `POST /api/mys/v1/initiativen/{initiative_id}/terminwahl/vorschlaege` (Vorschlag, E-MYS-47) | Leitung | nur Leitung | `{ vorschlaege: [ { beginn_am, ende_am, zeitzone } ] }` (zwei oder mehr Vorschläge) | `200`; Wahl `offen`, Vorschläge angelegt | erneuter Aufruf nutzt die offene Wahl | `400`, `401`, `403`, `404` | intern | `poll` |
| **Terminwahl: verwerfen** | `POST /api/mys/v1/terminwahl/{terminwahl_id}/verwerfen` (Vorschlag, E-MYS-47) | Leitung | nur Leitung | — | `200`; `zustand = verworfen` | wiederholtes Verwerfen idempotent | `400`, `401`, `403`, `404`, `409` | intern | `poll` |
| **Terminwahl: lesen** | `GET /api/mys/v1/terminwahl/{terminwahl_id}` (Vorschlag, E-MYS-47) | Mitglied | nur Mitglieder der Initiative | — | `200`; Wahl, Vorschläge, interne Summen | wiederholbar | `401`, `403`, `404` | Summen nur für die Gruppe | `poll` |
| **Veröffentlichen (Termin)** | `POST /api/mys/v1/terminwahl/{terminwahl_id}/freigeben` (bestätigt, E-MYS-89) | Leitung | nur Leitung; Wahl `bestaetigt`; Vorschau bestätigt | `{ vorschau_bestaetigt_am, titel, beschreibung }` | `201` neu / `200` `{ terminwahl_id, termin_id, neu }`; öffentlicher Termin ohne Namen/Stimmen; Karte nach E29 | wiederholte Freigabe idempotent; derselbe `termin_id` | `400`, `401`, `403`, `404`, `409` | öffentlich; keine internen Angaben | `calendar` |
| **Zustand im Kopf** | `GET /api/mys/v1/meta` (bestätigt, E-MYS-54) | jeder | keines | — | `200`; `{ mys: true, rwi: <bool> }` | wiederholbar | `503` bei Ausfall der eigenen Datenbank | öffentlich | — |
| **Echtzeit** | `realtime` unter der API-Basis (gebaut, `[ENT]`, E-MYS-91; Standard `/api/mys/v1/realtime`, README § 3.8) | angemeldetes Fenster | gültige Sitzung (Cookie `mys_sitzung`, wie `SitzungFilter`; keine neue Anmeldung, keine Kennung im Aufruf) | — | Verbindung; Ereignis `Changed` mit genau **einem** Feld `bereich` und **keinen** Inhalten; Empfänger bestimmt allein der Dienst; erst nach erfolgreicher Speicherung | Wiederanschluss mit wachsenden Abständen | Verbindungsfehler; fehlende/ungültige Sitzung → Verbindung abgelehnt; REST bleibt maßgeblich | Empfänger serverseitig nach Rechten; Rechteprüfung bei jeder Zustellung | `inbox` (gebaut); `board`, `calendar`, `poll` folgen (Teil 2) |
| **Konto anlegen** | `POST /api/mys/v1/konten` | Gast | keines | lokal: E-Mail, Passwort (zweimal), Anzeigename, Ort; Wirt: Quelle + externe Kennung, Anzeigename, Ort; kein Idempotenzschlüssel; doppelte E-Mail → `409` | `201` mit `konto_id`; lokal E-Mail-Bestätigung und zusätzlich eine offene Ortsbestätigung für den gewählten Ort angelegt (`weg` leer); bei Wirt keine zweite Registrierung | doppelte E-Mail → `409` nur für lokale Konten (`betriebsart = eigenstaendig`); bei Wirt keine E-Mail-Pflicht; gleicher Schlüssel + gleicher Inhalt → dasselbe Konto | `400`, `409`, `422` (Ort fehlt) | Konto privat; keine personenbezogene Kennung im RWI | keiner |
| **E-Mail bestätigen** | `POST /api/mys/v1/konto/email-bestaetigen` | Gast/Nachbar | gültiger Token | Token | `200`; `email_bestaetigt_am` gesetzt; Token verbraucht | Token kurze Gültigkeit, einmalig verwendbar; neuer Token macht alten ungültig | `400`, `404`, `409` | privat | keiner |
| **Passwort zurücksetzen** | `POST /api/mys/v1/konto/passwort-reset` | Gast | gültiger Token | Token, neues Passwort | `200`; `passwort_hash` und `sicherheits_stempel` neu; alle Sitzungen widerrufen | Token kurze Gültigkeit, einmalig verwendbar; neuer Token macht alten ungültig | `400`, `404`, `409` | privat | keiner |
| **Ort bestätigen** | `POST /api/mys/v1/konto/ort-bestaetigen` | Nachbar | eigenes Konto; Bestätigungsweg | `ort_id`, Weg (Bürgschaft/Postkarte/mündlich), Token/Kennzeichen | `200`; `ortszugehoerigkeit_status = bestaetigt`; an `ort_id` gebunden | Token einmalig; Wohnortwechsel macht alte Bestätigung ungültig | `400`, `401`, `403`, `404`, `409` | privat | keiner |
| **Wohnort wechseln** | `POST /api/mys/v1/konto/wohnort` | Nachbar | eigenes Konto (gültige Sitzung) | `neueOrtId`; `weg` entfällt/bleibt leer (Selbsterklärung ohne Nachweis) | `200` mit `kontoId`, `bestaetigungId`; offene Ortsbestätigung für den neuen Ort | wiederholter Wechsel legt neue Bestätigung an, alte wird ungültig | `400` `eingabe` bei unbekanntem Weg, `401` | privat | keiner |
| **Anmelden** | `POST /api/mys/v1/sitzungen` | Gast/Nachbar | keines | lokal: E-Mail + Passwort; Wirt: Wirtsauthentifizierung | `200`; Sitzung mit Ablauf und `geraet_kennung` | mehrere Sitzungen je Konto erlaubt | `400`, `401`, `403` (gesperrt/gelöscht) | Sitzung privat | keiner |
| **Abmelden** | `DELETE /api/mys/v1/sitzungen/{sitzung_id}` | angemeldetes Konto | eigene Sitzung | — | `204`; Sitzung widerrufen; gezieltes Abmelden je Gerät | wiederholtes Abmelden idempotent | `401`, `404` | privat | keiner |
| **Angemeldet bleiben** | `GET /api/mys/v1/sitzungen/aktuell` | angemeldetes Konto | gültige Sitzung | — | `200`; Sitzung gültig bis Ablauf | wiederholbar | `401` | privat | keiner |
| **Eigenes Konto lesen** | `GET /api/mys/v1/konto` (bestätigt, E-MYS-56) | Nachbar | nur eigenes Konto (gültige Sitzung) | — | `200`; `{ konto_id, anzeigename, ort_id, ort, ortszugehoerigkeit_status, zustand, ortsbestaetigungId }`; `ortsbestaetigungId` ist die offene Ortsbestätigung oder `null` | wiederholbar | `401` | nur eigenes Konto | — |
| **Konto-Voreinstellungen lesen** | `GET /api/mys/v1/konto/voreinstellungen` (§ 11) | Nachbar | nur eigenes Konto (gültige Sitzung) | — | `200`; `{ art, ortId, ortName, empfaengerkreis, zeitVon, zeitBis, zuletztGeaendertAm }`; ohne gespeicherte Zeile die Vorgaben (`art: "nicht_bestimmt"`, `ortId` = Heimatort, `empfaengerkreis: "nachbarschaft"`, Zeiten `null`) | wiederholbar | `401` | nur eigenes Konto | — |
| **Konto-Voreinstellungen ändern** | `PATCH /api/mys/v1/konto/voreinstellungen` (§ 11) | Nachbar | nur eigenes Konto (gültige Sitzung) | teilweise Änderung: `art`, `ortId`, `empfaengerkreis`, `zeitVon`, `zeitBis` | `200`; derselbe Körper wie `GET` | idempotent | `400` bei unbekanntem Feld, `empfaengerkreis` außerhalb `heimatort`/`nachbarschaft`, nur einer der beiden Zeiten, `zeitBis < zeitVon`; `401` ohne Sitzung | nur eigenes Konto | — |
| **Initiative gründen** | `POST /api/mys/v1/initiativen` | Verfasser eines bestehenden Aushangs | nur Verfasser | `ursprung_beitrag_id`, Titel, Ziel | `201` mit `initiative_id`; Gruppe und Mitgliedschaft in mys; öffentliche Karte nur nach E29 (Ursprungsbeitrag bleibt) | je Ursprungsbeitrag eine Initiative; gleicher Schlüssel → dieselbe Initiative | `400`, `401`, `403`, `404`, `409` | öffentliche Einladung bleibt der Ursprungsbeitrag; Mitgliedschaft intern | `board`/`inbox` |
| **Initiative lesen** | `GET /api/mys/v1/initiativen/{initiative_id}` (bestätigt, E-MYS-81) | Gast/Nachbar | keine | `initiative_id` | `200`; `{ initiative_id, titel, ziel, zustand, ursprung_beitrag_id, ergebnis_beitrag_id, erstellt_am, abgeschlossen_am, geschlossen_am, mitglied, leitung, terminwahl_id }`; leere Zeitpunkte und fehlender Ergebnisbeitrag `null`; `mitglied`/`leitung` nur für den Anrufer wahr (Gast `false`); `terminwahl_id` nur für Mitglied/Leitung belegt, sonst `null` (auch ohne Wahl oder nach `verworfen`); `200` auch bei `abgeschlossen`/`geschlossen` (M37); keine Mitgliederliste, keine Mitgliederzahl, keine Konto-Kennung | wiederholbar | `404` unbekannt | öffentlich | `board` |
| **Termin anlegen** | `POST /api/mys/v1/termine` (bestätigt, E-MYS-43) | Nachbar | Konto mit bestätigter Ortszugehörigkeit | `titel`, `beschreibung`, `beginn_am`, `ende_am`, `zeitzone`, `ganztaegig`, optional `kostenlos`, `veranstalter`, `sichtbarkeit`, `idempotenz_schluessel`; bei `ganztaegig = true` Beginn 00:00 und Ende 00:00 des Folgetags in `zeitzone` (23–25 h, E-MYS-161) | `201` mit `termin_id` und `beitrag_id`; öffentliche Karte nur nach E29 | gleicher Schlüssel + gleicher Inhalt → derselbe Termin | `400`, `401`, `403`, `404`, `409` | öffentlich nach Freigabe | `calendar` |
| **Termin bearbeiten** | `PATCH /api/mys/v1/termine/{termin_id}` (bestätigt, E-MYS-43) | Verfasser/Leitung | eigener Termin oder Leitung | Felder | `200`; Änderungen ersetzen den Eintrag; vom Beitrag genutzt (E-MYS-163) | über `termin_id`; gleicher Inhalt → dasselbe Ergebnis | `400`, `401`, `403`, `404`, `409` | öffentlich | `calendar` |
| **Termin absagen** | `POST /api/mys/v1/termine/{termin_id}/absagen` (bestätigt, E-MYS-43) | Verfasser/Leitung | eigener Termin oder Leitung | Grund | `200`; `zustand = abgesagt`; Absage am alten Verweis sichtbar | wiederholte Absage idempotent | `401`, `403`, `404` | öffentlich; Absage sichtbar | `calendar` |
| **Öffentlicher Ortskalender (Tagesliste/Zeitraum)** | `GET /api/mys/v1/termine?ort_id=&von=&bis=&zeitzone=` (bestätigt, E-MYS-45) | Nachbar | gültige Sitzung | `ort_id` Pflicht; lokale Daten `von`/`bis` (Standard: heute), optionale `zeitzone` (Standard `Europe/Berlin`) | `200`; `{ "termine": [ … ] }`, überlappende öffentliche Termine, nächster Beginn zuerst, abgesagte inklusive (`absage_grund`); nur Termine veröffentlichter, nicht ausgeblendeter Beiträge, ohne gesperrte Verfasser und in der Reichweite des Lesers (E-MYS-164) | wiederholbar | `400`, `401` | öffentlich | `calendar` |
| **Ergebnis veröffentlichen** | `POST /api/mys/v1/initiativen/{initiative_id}/ergebnis` | Leitung | nur Leitung | `text`, `vorschau_bestaetigt_am`, `idempotenz_schluessel` | `201`/`200`; öffentlicher Ergebnisbeitrag; öffentliche Karte nach E29 | gleicher Schlüssel + gleicher Inhalt → dasselbe Ergebnis | `400`, `401`, `403`, `404`, `409` | öffentlich; keine internen Angaben | `board` |
| **Initiative abschließen** | `POST /api/mys/v1/initiativen/{initiative_id}/abschliessen` | Leitung | nur Leitung | optional `ergebnis_beitrag_id` | `200`; `zustand = abgeschlossen`; verschwindet aus „Mitmachen“, bleibt als Ergebnis auffindbar; keine neuen Mitglieder | wiederholtes Abschließen idempotent | `401`, `403`, `404`, `409` | öffentlich als Ergebnis | `board`/`inbox` |
| **Initiative weiterführen** | `POST /api/mys/v1/initiativen/{initiative_id}/weiterfuehren` | Leitung | nur Leitung; Zustand `abgeschlossen` | — | `200`; `zustand = aktiv`; `abgeschlossen_am` geleert | wiederholtes Weiterführen idempotent | `401`, `403`, `404`, `409` | intern; keine automatische Veröffentlichung | `board` |
| **Stichwortsuche** | `GET /api/mys/v1/suche?q=…&ort_id=…&von=…&bis=…` (bestätigt, E-MYS-90) | Gast/Nachbar | öffentliche Inhalte | `q` Pflicht (nach Trim 2–100 Zeichen), `ort_id` Pflicht (UUID), `von`/`bis` optional (ISO-Zeitpunkte, `von` einschließlich, `bis` ausschließlich) | `200`; `{ treffer: [ … ] }` in derselben Zeilenform wie der Ortstreffpunkt (`beitrag_id`, `art`, `text`, `anzeigename`, `veroeffentlicht_am`, `elternbeitrag_id`, `ortNennung`, `geoLat`, `geoLon`, `zeitpunktAm`, `kreis`); nur veröffentlichte Beiträge des Ortes, Teilzeichenkette im Text ohne Beachtung der Groß-/Kleinschreibung, neueste zuerst, höchstens 50 Treffer; kein RWI-Aufruf, kein SignalR | wiederholbar | `400` bei ungültiger Eingabe (`q` fehlt/zu kurz/zu lang, `ort_id` fehlt/ungültig, `von`/`bis` nicht lesbar oder `von > bis`) | öffentlich | keiner |
| **Ortskatalog: Orte suchen** | `GET /api/mys/v1/orte?land=&plz=\|name=` (bestätigt, E-MYS-53, E-MYS-125, E-MYS-127) | Gast/Nachbar | keine | `land` Pflicht (zwei Buchstaben A–Z), genau einer von `plz` (höchstens 16 Zeichen) oder `name` (normalisiert, höchstens 100 Zeichen); die Namenssuche liefert nur bewohnte Orte (`feature_class = 'P'`), die PLZ-Suche unverändert alle über `ort_plz` gefundenen Orte | `200`; `{ orte: [ { ort_id, land, name, plz, landkreis, region } ] }`, höchstens 20 Treffer; `plz` ist die aufsteigende Liste der zugeordneten Postleitzahlen (leer, wenn keine), `landkreis` (`admin3_name`, sonst `admin2_name`) und `region` (`admin1_name`) sind `null`, wenn leer | wiederholbar | `400` | öffentlich | keiner |
| **Ortskatalog: Orte in der Nähe** | `GET /api/mys/v1/orte/{ort_id}/nachbarn` (bestätigt, E-MYS-53, E-MYS-125) | Gast/Nachbar | keine | `ort_id` (UUID) | `200`; `{ nachbarn: [ { ort_id, land, name, entfernung_m, rang, plz, landkreis, region } ] }`, nach `rang`, höchstens 20; `plz`, `landkreis`, `region` wie bei der Ortssuche | wiederholbar | `400`, `404` | öffentlich | keiner |
| **Ungelesen am Ort** | `GET /api/mys/v1/orte/{ort_id}/ungelesen` (E-MYS-173, WP-12-29) | Nachbar | gültige Sitzung | `ort_id` (UUID) | `200`; `{ anzahl, seit }` — Anzahl veröffentlichter Beiträge des Ortes nach dem eigenen Lesestand (mit Ausblendung, Sperre und Reichweite E-MYS-158), `seit` ist der gespeicherte Lesestand oder `null`; keine fremde Konto- oder Verfasserkennung | wiederholbar | `401`, `404` | nur eigenes Konto; `no-store`; kein RWI | keiner |
| **Ort als gelesen markieren** | `POST /api/mys/v1/orte/{ort_id}/gelesen` (E-MYS-173, WP-12-29) | Nachbar | gültige Sitzung | `ort_id` (UUID) | `204`; setzt den eigenen Lesestand auf jetzt, nie zurück (GREATEST) | wiederholtes Setzen idempotent | `401`, `404` | nur eigenes Konto; `no-store`; kein RWI | keiner |
| **Leihangebot anlegen** | `POST /api/mys/v1/beitraege/{beitrag_id}/leihangebot` (E-MYS-175, WP-12-31) | Nachbar | gültige Sitzung; `403` bei fehlender Bestätigung; nur eigener, veröffentlichter Beitrag | `art` (`faehigkeit`/`leihe`), `gegenstand` (3–80 Zeichen) | `201` neu / `200` bestehend; `{ leihangebotId, beitragId, art, gegenstand, angebotenAm, anzeigename }`; keine fremde Konto-Kennung | zweiter Aufruf zum selben Beitrag liefert dieselbe Zeile | `400`, `401`, `403`, `404` | `no-store`; kein RWI | keiner |
| **Leihangebot zurückziehen** | `DELETE /api/mys/v1/leihangebote/{leihangebot_id}` (E-MYS-175, WP-12-31) | Nachbar | gültige Sitzung; `403` bei fehlender Bestätigung; nur eigenes Angebot | `leihangebot_id` (UUID) | `204`; `stand = zurueckgezogen` | wiederholtes Zurückziehen idempotent (`204`) | `401`, `403`, `404` | `no-store`; kein RWI | keiner |
| **Offene Leihangebote** | `GET /api/mys/v1/leihangebote?art=&ort=&suche=` (E-MYS-175, WP-12-31) | Nachbar | gültige Sitzung | `art` optional (`faehigkeit`/`leihe`), `ort` optional (UUID), `suche` optional (1–80 Zeichen) | `200`; Liste offener Angebote `{ leihangebotId, beitragId, art, gegenstand, angebotenAm, anzeigename }`, neueste zuerst; mit Ausblendung und Sperre (E-MYS-158); keine fremde Konto-Kennung | wiederholbar | `400`, `401` | `no-store`; kein RWI | keiner |

Die drei Zeilen „Terminwahl: Vorschläge", „Terminwahl: verwerfen" und „Terminwahl: lesen" stammen aus E-MYS-47.

**Nur bei Testbetrieb:** Ist `MeetYourStreet:Testbetrieb=true`, enthält die Antwort von `POST /api/mys/v1/konto/registrierung` (201) zusätzlich `bestaetigungsLink` und die von `POST /api/mys/v1/konto/passwort-reset` (202) zusätzlich `resetLink` (vollständige Adresse auf der Heimatadresse); in Produktion fehlen beide Felder.

**Zeitpunkte in Anfragen (`[ENT]`, E-MYS-136):** ISO 8601 mit oder ohne Zeitzonen-Offset; ein mitgegebener Offset wird auf UTC normalisiert. Gespeichert und zurückgegeben wird derselbe Zeitpunkt (`Z`) – ein Offset ist kein Fehlerfall und erzeugt nie `500`. Gilt für `terminwahl/vorschlaege`, `POST /termine`, `PATCH /termine/{id}` sowie `zeitpunktAm` in `POST /beitraege` und `PATCH /beitraege/{id}` (E-MYS-139).

**Ganztägige Termine (`[ENT]`, E-MYS-161):** Bei `ganztaegig = true` muss der Beginn in `zeitzone` genau 00:00 sein und das Ende genau 00:00 des folgenden Kalendertags; die Tageslänge darf 23, 24 oder 25 Stunden betragen (Zeitumstellung). Die Regel `TerminRegeln.IstGanztagsZeitraumGueltig` wird zweifach angewendet: in `POST /termine` vor dem Aufruf mit eigener `400`-Antwort („Bei einem ganztägigen Termin müssen Beginn und Ende auf Mitternacht in der Zeitzone des Termins liegen.") und in `TerminAblaeufe.AnlegenAsync` sowie `BearbeitenAsync` als `TerminAblaufFehler.Eingabe`. Die allgemeine `400`-Antwort bei fehlenden oder ungültigen Pflichtfeldern bleibt „Titel, Zeitraum, Zeitzone, Sichtbarkeit und idempotenz_schluessel sind Pflicht.".

**Beispiele Beitrag (`[ENT]`, E-MYS-139):**
- Ohne Art: `{ "text": "…", "idempotenz_schluessel": "…" }` → `art` ist `nicht_bestimmt`.
- Mit Ort und Zeit: `{ "text": "…", "idempotenz_schluessel": "…", "ort": { "name": "Marktplatz", "lat": 51.1, "lon": 6.15 }, "zeitpunktAm": "2026-12-31T18:00:00+01:00" }` → Antwort `zeitpunktAm` mit `Z` (`2026-12-31T17:00:00Z`).
- Nur `lat` ohne `lon` → `400` `eingabe`.
- Bearbeiten: `{ "text": "…", "art": "Biete", "ort": null, "zeitpunktAm": null }` setzt die Art und leert Ort und Zeit; fehlende Felder bleiben unverändert.

**Nach einer Ablehnung (`[ENT]`, E-MYS-136):** Eine erneute Kontaktanfrage an dasselbe Konto antwortet `403` `blockiert` – auch zu einem anderen Beitrag (`datastructure.md` § 715/912, Schutz vor wiederholtem Bedrängen).

**Gegenrichtung mitgedacht:** Anlegen, Bearbeiten, Löschen/Widerrufen, Antworten, Zusagen, Beitreten/Austreten, Kontakt anfragen/annehmen/ablehnen, Melden, Blockieren, Terminwahl, Veröffentlichen sowie Konto anlegen, E-Mail bestätigen, Passwort zurücksetzen, Ort bestätigen, Anmelden/Abmelden/angemeldet bleiben, Initiative gründen, Initiative lesen, Termin anlegen/bearbeiten/absagen, Ergebnis veröffentlichen/Initiative abschließen und Stichwortsuche sind je mit Aufrufer, Recht, Eingabe, Erfolg, Wiederholung, Fehler, Sichtbarkeit und Hinweisbereich beschrieben. Sitzungs- und Zugangsvorgänge setzen `Changed` nur, wo README einen Hinweisbereich vorsieht; hier keiner.

## 3. Zuordnung der Muss-Funktionen M01–M48

**Prio:** M = Muss, S = Soll, K = Kann. Der Auftrag verlangt die Zuordnung jeder Muss-Funktion zu einem Vorgang oder einer reinen Ansicht. Lücken werden benannt, nicht erfunden.

| M | Prio | Zuordnung | Lücke? |
|---|---|---|---|
| M01 | M | Vorgang „Zustand im Kopf“ (`GET /api/mys/v1/meta`); reine Anzeige in A2/A3 | nein |
| M02 | M | Vorgang „Konto anlegen“ (A1) | nein |
| M03 | M | Vorgang „Ort bestätigen“ (A1/A6) | nein |
| M04 | M | Vorgänge „Anmelden“, „Abmelden“, „angemeldet bleiben“ (A1/A6) | nein |
| M05 | M | reine Ansicht A2 (Beiträge, „Ältere laden“) | nein |
| M06 | M | Vorgang „Anlegen (Beitrag)“ (A4) | nein |
| M07 | M | reine Ansicht A3 (Permalink) | nein |
| M08 | M | Vorgang „Antworten“ (A3) | nein |
| M09 | M | Vorgang „Löschen/Widerrufen“ (A3) | nein |
| M10 | M | reine Ansicht A5 (fremder Ort) | nein |
| M11 | M | reine Ansicht A2/A5 (Orte in der Nähe) | nein |
| M12 | M | reine Ansicht A2 (Zeitachse) | nein |
| M13 | M | reine Ansicht A2 (Art-Filter) | nein |
| M14 | — | **entfällt** (Betreiberentscheidung 31.12.2026, E-MYS-139) | — |
| M15 | M | reine Ansicht A6 (Erscheinungsbild) | nein |
| M16 | M | Querschnitt: Fehlerformat in allen Vorgängen und Ansichten | nein |
| M17 | M | reine Ansicht A11 (Heute im Ort) | nein |
| M18 | S | Vorgang „Stichwortsuche“ (eigene Ablage) | nicht Muss |
| M19 | S | Querschnitt: keine Lesezeiten/Anwesenheit | nicht Muss |
| M20 | S | Abnahme mit Person über 60 | nicht Muss |
| M21 | M | Eigenschaft der Naht (Paket, Pfad, Abschnitt `MeetYourStreet:`) | nein (Eigenschaft, kein Vorgang) |
| M22 | S | **entfällt** (E-MYS-139) | — |
| M23 | M | Vorgänge „Kontakt anfragen/annehmen/ablehnen“ (A3/A8) | nein |
| M24 | S | reine Ansicht A2 (Ungelesen am Ort, Stufe 2) | nicht Muss |
| M25 | M | Vorgänge „Melden“, „Blockieren“, „Blockierung aufheben“ (A3/A8/A9) | nein |
| M26 | M | Vorgang „Melden“ + Moderation (A9); sichtbarer Empfängerkreis vor dem Senden | nein |
| M27 | M | Querschnitt: Zutritt (Gast/Nachbar) in allen Vorgängen | nein |
| M28 | M | Eigenschaft/Verbraucherprobe (Einbau in fremdes Projekt) | nein (Eigenschaft, kein Vorgang) |
| M29 | K | mobile App nutzt dieselbe Schnittstelle | nicht Muss |
| M30 | K | Föderation | nicht Muss |
| M31 | S | Ortskatalog weitere Länder | nicht Muss |
| M32 | M | Vorgänge „Zusagen“, „Zusage zurücknehmen“ (A2/A3) | nein |
| M33 | M | Vorgänge „Initiative gründen“, „Beitreten“, „Austreten“ (A10) | nein |
| M34 | M | Vorgang „Kontakt anfragen“ (Ich helfe) + Stand des Hilfegesuchs (A3) | nein |
| M35 | M | Vorgänge „Termin anlegen/bearbeiten/absagen“ (A11) | nein |
| M36 | M | Vorgänge „Terminwahl: Stimme“, „Terminwahl: bestätigen“ (A10) | nein |
| M37 | M | Vorgänge „Ergebnis veröffentlichen“, „Initiative abschließen“ (A10) | nein |
| M38 | S | Vorlage „Wer hat Lust auf …?“ (A4) | nicht Muss |
| M39 | S | Aufgaben teilen (intern) | nicht Muss |
| M40 | S | Fähigkeiten und Leihangebote | nicht Muss |
| M41 | S | Bürgerideen | nicht Muss |
| M42 | K | Brücke zur Bürgerlobby | nicht Muss |
| M43 | M | Echtzeit `Changed` (A2/A3/A8/A10/A11) | nein |
| M44 | M | Wiederanschluss (A2/A3/A8/A10/A11) | nein |
| M45 | M | Rechtewechsel (A2/A3/A6/A8/A9/A10) | nein |
| M46 | M | Installation (A1/A2/A3) | nein (Eigenschaft, kein Vorgang) |
| M47 | M | Netzausfall und Aktualisierung (A2/A3) | nein (Eigenschaft, kein Vorgang) |
| M48 | M | Fremdeinbau (alle Ansichten) | nein (Eigenschaft, kein Vorgang) |

**Lücken:** Keine Muss-Funktion ist ohne Vorgang oder reine Ansicht. Die Eigenschaften M21, M28, M46, M47 und M48 sind keine Vorgänge, sondern Naht-, Einbau- und PWA-Eigenschaften; sie werden in WP-01/WP-06/WP-07 geprüft. Die Soll-/Kann-Funktionen sind nicht Teil der Muss-Abnahme.

## 4. Rechte und Rollen

| Rolle | Darf | Darf nicht |
|---|---|---|
| **Gast** | öffentliche Aushänge, Einladungen, Termine und Ergebnisse lesen | schreiben, mitmachen, private Gespräche öffnen |
| **Nachbar** | schreiben, antworten, zusagen, beitreten, Kontakt anfragen; private Gespräche nach Zustimmung | fremde Gespräche öffnen; ohne Bestätigung schreiben |
| **Mitglied** | im Gruppenraum lesen und schreiben; Terminwahl-Stimme abgeben | Mitgliederliste veröffentlichen; interne Angaben nach außen tragen |
| **Leitung** | Terminwahl bestätigen; öffentlichen Termin freigeben; Ergebnis verfassen; Leitung mit Zustimmung übertragen | ohne Zustimmung übertragen; interne Texte automatisch veröffentlichen |
| **Moderation** | Meldung und beigefügten Inhalt sehen; Inhalte ausblenden; Konten sperren; begründen | das ganze private Gespräch lesen; unberechtigt Meldung oder meldende Person abrufen |

- **Moderationsrecht:** Die Rolle **Moderation** wird über die aktive Rolle `moderator` in `rolle`/`konto_rolle` (`gueltig_bis IS NULL`) geprüft; nur Berechtigte sehen Meldung und meldende Person (E-MYS-25).
- **Sichtbarer Empfängerkreis vor dem Senden (M26):** „Öffentlich für alle“, „Nur für Mitglieder“ oder Name des Gegenübers; beim Wechsel kein fremder Text.
- **Gelöschte Elternbeiträge:** neutraler Platzhalter ohne Namen und Text; Antworten bleiben erhalten (BEITRAG-01).
- **Rechteprüfung:** bei jedem Zugriff und vor jedem SignalR-Hinweis (V4, M45).

## 5. Echtzeit

- **Endpunkt:** SignalR `realtime` unter der API-Basis (Standard `/api/mys/v1/realtime`, README § 3.8); eine Verbindung je geöffnetem, angemeldetem Fenster, nicht je Raum. **Gebaut** (`[ENT]`, E-MYS-91).
- **Anmeldung:** nur über die vorhandene Sitzung (Cookie `mys_sitzung`, wie `SitzungFilter`: `LadenNachSchluesselAsync`, `SitzungRegeln.IstGueltig`, `KontoRegeln.DarfAnmelden`). Keine neue Anmeldung, keine Kennung im Aufruf; fehlende oder ungültige Sitzung → die Verbindung wird abgelehnt. Keine vom Browser aufrufbare Schreibmethode.
- **Ereignis:** `Changed` mit **genau einem** Bereich: `inbox`, `board`, `calendar` oder `poll`. **Keine Texte, Namen, Orts-, Gruppen-, Empfänger- oder Beitragskennungen.** Der Bereich `inbox` ist gebaut (privater Weg, Nachricht im Gespräch); `board`, `calendar` und `poll` folgen in Teil 2.
- **Empfänger:** bestimmt allein der Dienst aus gültiger Sitzung, Instanz und aktuellen Rechten. Keine freie Raumwahl per Kennung. Gruppen sind ein Zustellungsweg, keine Berechtigung. Für private Vorgänge keine Rundsendung.
- **Rechteprüfung je Zustellung:** vor dem Senden wird die Sitzung des Empfängers erneut geprüft; ist sie nicht mehr gültig, wird die Verbindung beendet und nichts gesendet. Ein Verbindungsende allein entzieht keine Rechte (M45).
- **Zeitpunkt:** erst nach erfolgreicher Speicherung und Veröffentlichung (E29), genau einmal; bei idempotenter Wiederholung kein zweiter Hinweis, bei Fehlschlag kein Hinweis und kein zweites Speichern. Ein Zustellfehler speichert nicht erneut.
- **Abmeldung und Rechtewechsel:** Nach Abmeldung, Sitzungsende, Austritt oder Sperre Zustellung beenden, lokale Anzeige bereinigen, ausstehende Antworten der alten Sitzung verwerfen (M45). Keine Lesebestätigung.
- **Wiederanschluss:** beim ersten Verbindungsfehler und nach Abbruch begrenzt mit wachsenden Abständen neu verbinden; bei Rückkehr in den Vordergrund, Wiederverbindung und manuellem Aktualisieren aktuellen Stand über REST laden (M44). SignalR-Ausfall ist nicht Netzausfall; bei erreichbarer API bleibt Schreiben möglich.

## 6. Wiederholbarkeit und Ausfälle

- **Idempotenz:** `idempotenz_schluessel` ist **global eindeutig** für den Vorgang `anlegen` (nicht je Konto und Vorgang); gleicher Schlüssel mit demselben Inhalt liefert dasselbe Ergebnis; abweichender Inhalt ist `409`; derselbe Schlüssel liefert einem anderen Konto nie einen fremden Beitrag; für `bearbeiten` und `widerrufen` gilt die `beitrag_id`. Nach Löschung greift der kurzlebige Idempotenz-Nachweis (IDEMPOTENZ-01, entschieden: 24 Stunden, `[ENT]`).
- **Keyset-Nachladen:** Ortstreffpunkt und Antworten über den letzten Eintrag (kein Offset); keine Doppeleinträge; Nachrichten über `(gespraech_id, sequenz)`; gelöschte Nachrichten bleiben als Platzhalter in der Sequenz.
- **RWI-Ausfall:** bekannte Ortsbeiträge über mys lesbar; keine vollständige Umkreissuche; neue Beiträge bleiben unveröffentlicht, bis der Abgleich sie veröffentlicht; Entwürfe werden nie durch Abgleich veröffentlicht.
- **Unterbrochene Echtzeit:** Anwendung bedienbar; REST bleibt maßgeblich; Wiederanschluss mit wachsenden Abständen; Abgleich nach Wiederkehr.
- **Fehlendes Netz:** neutrale Ersatzseite nur bei echtem Netzfehler; kein Versand und keine Warteschlange ohne Netz; keine privaten Speicherreste; Serverfehler bleiben erkennbar (M47).
- **PWA-Regeln (README § 3.9):** Browser zuerst; Installation freiwillig; Manifest, Startadresse und `sw.js` unter dem freigegebenen Anwendungspfad; keine Übernahme von `/`; keine Änderung eines vorhandenen Hintergrunddienstes des Wirts; bei Konflikt nur Browserbetrieb.

## 7. Offene Punkte

| Nr. | Punkt | Stand | Vorschlag | Blockiert |
|---|---|---|---|---|
| API-01 | Genaue mys-Endpunkte und Pfade | `[ENT]` für Melden/Blockieren/Moderation, privaten Kontaktweg sowie Nachbarschaftshilfe und Zusagen | Vorschläge aus § 2; für Melden, Blockieren, Aufheben, Meldeeingang, Ansehen und Entscheiden bestätigt (E-MYS-26); für Kontakt anfragen/annehmen/ablehnen/zurückziehen, eigene Kontaktanfragen, eigene Gespräche, Nachricht senden/bearbeiten/löschen, Nachrichtenverlauf/Nachholen und Gespräch beenden bestätigt (E-MYS-27, E-MYS-28); für Hilfegesuch eröffnen, offene Hilfegesuche, Hilfegesuch: Stand setzen, Zusagen, Zusage zurücknehmen und Zusageliste bestätigt (E-MYS-31, E-MYS-32); übrige Vorschläge offen | WP-01, WP-06 |
| API-02 | Genaue Fehler-Codes und Meldungstexte | `[OFF]` | Problem Details + M16-Muster; technischer Code klein darunter | WP-06 |
| API-04 | Genaue Rechte-Matrix je Vorgang | `[ENT]` für Melden/Blockieren/Moderation, privaten Kontaktweg sowie Nachbarschaftshilfe und Zusagen | Rollen aus § 4; für Melden/Blockieren bestätigte Ortszugehörigkeit, für Moderation aktive Rolle `moderator` (E-MYS-25, E-MYS-26); für den privaten Kontaktweg bestätigte Ortszugehörigkeit, für Annehmen/Ablehnen nur der Empfänger, für Zurückziehen nur der Absender, für Nachrichten nur aktive Teilnehmer und für Bearbeiten/Löschen nur der Absender (E-MYS-27, E-MYS-28); für Nachbarschaftshilfe bestätigte Ortszugehörigkeit beim Schreiben, Eröffnen nur aus eigenem veröffentlichten Beitrag, Stand setzen nur die suchende Person, offene Liste für angemeldete Konten; für Zusagen bestätigte Ortszugehörigkeit, Zusageliste nur der Verfasser (E-MYS-31, E-MYS-32); übrige Vorgänge offen | WP-03, WP-05 |
| API-05 | Genaue SignalR-Bereiche je Vorgang | `[ENT]` (E-MYS-91, E-MYS-93) | `inbox` ← Nachricht senden; `board` ← Beitrag anlegen/antworten/löschen; `calendar` ← Termin anlegen/absagen, Terminwahl freigeben; `poll` ← Stimme setzen (nur Mitglieder) | — |
| API-06 | Genaue PWA-Pfade und Manifest-Werte | `[OFF]` | README § 3.9; Einbaupfad konfigurierbar (M48) | WP-06c, WP-06e |
| API-07 | Genaue RWI-Ausfallanzeige und Wiederanlaufintervall | `[OFF]` | M01/M44; begrenzte Wiederholung mit wachsenden Abständen | WP-05, WP-06 |
| API-08 | Genaue Zuordnung der Soll-/Kann-Funktionen | `[OFF]` | nicht Teil der Muss-Abnahme; später | WP-06 |

**Entschieden (nicht offen):** API-03 — `idempotenz_schluessel`-Lebensdauer nach Löschung: 24 Stunden (IDEMPOTENZ-01, `[ENT]`).

**Keine Zugangsdaten, keine feste Betreiber-Domain.** Die Heimatadresse ist Konfiguration der Instanz (A1–A5, ZM8); Betreiberangaben sind Konfiguration (O1).

## 8. Abnahme und Gegenprobe

- Grundlagen: Basis `/api/mys/v1` (konfigurierbar, M48), JSON, Problem Details, `idempotenz_schluessel`, kein zweiter Schreibweg, keine Datenbank von außen.
- Je Vorgang (einschließlich Konto anlegen, E-Mail bestätigen, Passwort zurücksetzen, Ort bestätigen, Anmelden/Abmelden/angemeldet bleiben, Initiative gründen, Termin anlegen/bearbeiten/absagen, Ergebnis veröffentlichen/Initiative abschließen, Stichwortsuche): Aufrufer, Recht, Eingabe, Erfolg, Wiederholung, Fehler, Sichtbarkeit, Hinweisbereich; Gegenrichtung mitgedacht.
- Jede Muss-Funktion M01–M48 ist einem Vorgang oder einer reinen Ansicht zugeordnet; Lücken sind benannt.
- Rechte: Gast, Nachbar, Mitglied, Leitung, Moderation; sichtbarer Empfängerkreis vor dem Senden; gelöschte Elternbeiträge als neutraler Platzhalter.
- Echtzeit: `realtime`, `Changed` mit genau einem Bereich, keine Inhalte, erst nach Speicherung und Veröffentlichung, Empfänger serverseitig, Abmeldung/Rechtewechsel bereinigen.
- Wiederholbarkeit und Ausfälle: `idempotenz_schluessel` (409), Keyset-Nachladen, RWI-Ausfall, unterbrochene Echtzeit und fehlendes Netz getrennt; PWA-Regeln nach README § 3.9.
- Offene Punkte als Tabelle mit Vorschlag und Blockiert-Spalte; keine Zugangsdaten, keine feste Betreiber-Domain.
- Kein Programmcode, kein SQL, keine Änderung am RWI, keine Änderung an `datastructure.md` oder `uistructure.md`.

## 9. Einbau in einen Wirt (WP-07)

Die Pakete `ItKuemmerer.MeetYourStreet.Core`, `.Data` und `.Web` (Fassung 0.1.0) werden als NuGet-Pakete referenziert; `.Web` zieht `.Data` und `.Core` transitiv. Der Wirt braucht keine Quelldateien von mys.

**Fassade in `ItKuemmerer.MeetYourStreet.Web`:**

```csharp
builder.Services.AddMeetYourStreet(builder.Configuration); // prueft Heimatadresse, verdrahtet Data und Web
var app = builder.Build();
app.UseMeetYourStreet();   // frueh: Pfadbasis und statische Oberflaeche, vor Routing und Wirts-Inhalten
app.UseRateLimiter();      // Drosselung der mys-Endpunkte (falls der Wirt sie nicht schon einhaengt)
app.MapMeetYourStreet();   // mys-Endpunkte und Echtzeit-Hub
```

- `AddMeetYourStreet` verweigert den Start ohne gueltige `MeetYourStreet:Heimatadresse` (A5).
- `UseMeetYourStreet` setzt `MeetYourStreet:Pfadbasis` per `UsePathBase` und liefert die Oberflaeche nur unter diesem Unterpfad aus. Ohne Pfadbasis im Aufruf bleibt `/api/mys/...` unerreichbar; die Wurzel des Wirts bleibt frei (README § 3.9). Ohne gueltige Pfadbasis bleibt mys an der Wurzel (eigenstaendiger Betrieb).
- `MapMeetYourStreet` meldet die Endpunkte aus § 2 und den Hub `realtime` an.

**Konfigurationsschluessel (`MeetYourStreet:`):**

| Schluessel | Pflicht | Bedeutung |
|---|---|---|
| `Heimatadresse` | ja | absolute `http`/`https`-Adresse der Instanz (A1–A5, ZM8) |
| `Pfadbasis` | nein | Unterpfad beim Einbau, z. B. `/verein/mys`; leer = Wurzel |
| `RwiAdresse` | nein | absolute Adresse der RWI-Webschnittstelle; fehlt sie, startet mys und meldet RWI-Ausfall |
| `Drosselung:Anmeldung:Anzahl` / `:FensterSekunden` | nein | Vorgabe 10 / 300 |
| `Drosselung:Registrierung:Anzahl` / `:FensterSekunden` | nein | Vorgabe 5 / 3600 |
| `Drosselung:PasswortReset:Anzahl` / `:FensterSekunden` | nein | Vorgabe 5 / 3600 |
| `Betreiber:Name`, `:Anschrift`, `:Impressum`, `:Kontakt` | nein | Betreiberangaben (O1) |

**Datenbank:** eigene mys-Datenbank, Verbindungszeichenfolge `ConnectionStrings:Mys`; Schema aus `db/mys-schema.sql`. Keine Migration beim Start, keine gemeinsame Datenbank mit dem Wirt (V1, V3).

## 10. RWI-Anbindung (Kommentarverhältnisse und Treffpunkt-Verhältnisse gebaut; alle übrigen Verknüpfungen folgen mit WP-13)

**Grundlage:** E-MYS-140, E-MYS-141, E-MYS-178; die mys-Seite des Vertrags steht in `datastructure.md` § 52 und § 59. **Gebaut seit `MYS-12-06A`:** Kommentarverhältnisse (`baum`/`kommentar`) für Antworten auf öffentliche Beiträge. Die übrigen Verhältnisse: Gespräche werden nicht exportiert (`[ENT]` E-MYS-151) — **abgelöst durch E-MYS-178 (01.01.2027):** private Beziehungen (Kontakt, Gesprächsteilnehmer, Gruppenmitglied, Sperre) werden als geschlossene RWI-Verhältnisse zwischen pseudonymen anwendungsinternen Knoten abgebildet; Inhalte, Texte, Konten, Rechte und Moderation bleiben in mys. Für Initiative, Termin, Terminwahl, Hilfegesuch und Zusage entstehen keine Verhältnisse, weil der öffentliche Knoten jeweils der Beitrag selbst ist und Mitglieder wie Zusagen kontobezogen sind (E30, `[ENT]` E-MYS-153).

**Heutiger Stand:** `IRwiZugriff.KarteAnlegenAsync` sendet nur `url`, `time`, `location` (Indexkarte eines öffentlichen Beitrags). Seit `MYS-12-06A` schreibt mys zusätzlich Kommentarverhältnisse über die Naht `IRwiVerhaeltnisse` (`VerhaeltnisAnlegenAsync`, `MitgliedAnhaengenAsync`, `MitgliedAustragenAsync`): beim Veröffentlichen einer Antwort ein Verhältnis `baum`/`kommentar` mit der Antwort als Mitglied, beim Widerruf/Löschen wird sie wieder ausgetragen. Seit `MYS-13-02A` kommen die internen Knoten und die Verhältnisse `verfasser`, `standort_von` und `thema` hinzu: `KnotenSichernAsync` sendet `PUT /api/v1/rwi` mit `quelle` + `schluessel` (und `sichtbarkeit`), `VerhaeltnisAnlegenAsync` `PUT /api/v1/relations/{guid}`, `MitgliedAnhaengenAsync` `POST …/mitglieder`, `MitgliedAustragenAsync` `DELETE …/mitglieder/{rwiGuid}`. Die Eintragung erfolgt **erst nach der Veröffentlichung**; bei RWI-Ausfall merken die Nachhol-Listen `rwi_nachhol` und `rwi_knoten_nachhol` den Vorgang vor und `NachholenAsync` holt ihn nach (Knoten vor Verhältnis). Der **RWI-Vertrag 2.5** (E-MYS-145, fortgeschrieben) liefert die Wege.

**RWI-Vertrag 2.5** (E-MYS-140/141/145/178) — vorhanden:

- **Schema:** `meta.schema` 2.5, **23 Bezugsarten** (`verfasser`, `thema`, `kontakt` symmetrisch, `blockiert` u. a.).
- **Anwendungsinterne Knoten:** `quelle` + `schluessel` (UUIDv5 mit Präfix `anwendung:`), Welt `sichtbarkeit = geschlossen` **oder** `oeffentlich` (Z13: interne Knoten dürfen öffentlich sein); nur Knoten mit `quelle` + `schluessel` sind bekannt.
- **Verhältnisse:** `relation_art`-Katalog (`GET /api/v1/relation-arten`), `PUT/DELETE /api/v1/relations/{guid}`, `GET /api/v1/relations/{guid}` mit `ordnung=ab`, `seitPosition`, `gesamt`, `hatMehr`, `GET /api/v1/relations?rwi=…`.
- **Mitglieder:** **`POST/DELETE /api/v1/relations/{guid}/mitglieder`** — einzelnes Anhängen und Austragen, idempotent, Position `MAX+10`.
- **Knotenabruf:** `verbindungen`/`verbindungen_oeffentlich` im Knotenabruf.
- **Schlüssel:** `X-Rwi-Schluessel` (`Rwi:Dienstschluessel`) weist den Dienst aus; `PUT` mit `quelle` nur mit `X-Rwi-Schluessel` (sonst `401`).

Fundstellen im RWI: `datastructure.md` Fassungszeile 2.5 und Z13, `docs/02-api-vertrag.md` (`X-Rwi-Schluessel`). Unbelegtes ist als Vorschlag zu behandeln.

**Gebaute mys-Erweiterung** (`[ENT] E-MYS-150`):

- `KnotenSichernAsync(RwiKnoten knoten)` — `PUT api/v1/rwi` mit `{ quelle, schluessel, sichtbarkeit }` (entweder `url` oder `quelle` + `schluessel`, nicht beides); `201` → `Neu`, `200` → `Vorhanden`, `400`/`401`/`409` → `Unbrauchbar`, `404` → `NichtGefunden`, sonst/Netz → `Ausfall`. `401` ohne Dienstschlüssel.
- `VerhaeltnisAnlegenAsync(RwiVerhaeltnis verhaeltnis)` — `PUT api/v1/relations/{guid}` mit leerer Mitgliederliste; `201` → `Neu`, `200` → `Vorhanden`, `400` → `Unbrauchbar`, `404` → `NichtGefunden`, sonst/Netz → `Ausfall`.
- `MitgliedAnhaengenAsync(RwiMitglied mitglied)` — `POST api/v1/relations/{guid}/mitglieder`; `201` → `Neu`, `200` → `Vorhanden`, `400` → `Unbrauchbar`, `404` → `NichtGefunden`, sonst → `Ausfall`.
- `MitgliedAustragenAsync(RwiMitglied mitglied)` — `DELETE api/v1/relations/{guid}/mitglieder/{knotenGuid}`; `204`/`404` → `Vorhanden` (erledigt), `400` → `Unbrauchbar`, sonst → `Ausfall`.
- Die Kopfzeile `X-Rwi-Schluessel` wird bei jedem Aufruf gesetzt, wenn `MeetYourStreet:RwiDienstschluessel` konfiguriert ist; ohne Schlüssel bleibt sie weg.

**Was jetzt noch fehlt** `[OFF]`: ein **Schlüssel je Anwendung** (heute ein gemeinsamer Dienstschlüssel).

**Kennungen:** deterministisch nach `datastructure.md` § 52 und § 59 — `quelle = 'mys'`, `schluessel = 'verhaeltnis:kommentar:<elternbeitrag_id>'`, `guid = UUIDv5` über `anwendung:mys|verhaeltnis:kommentar:<elternbeitrag_id>` (Z4); öffentliche Beiträge behalten zusätzlich ihre URL-Kennung. Die Welt ist eine **geschlossene Welt**: nur Knoten mit `quelle` + `schluessel` sind bekannt.

**Idempotenz:** Gleicher Aufruf zweimal = ein Verhältnis, ein Mitglied — kein `409`-Fehler im Normalfall.

**Verhalten bei RWI-Ausfall:** Speichern in mys gelingt weiter; der Export wird vorgemerkt und nachgeholt; der Nutzer sieht keinen Fehler. **Widerruf** trägt aus allen Verhältnissen aus (Nachhol-Liste bei RWI-Ausfall). Die bestehenden Aussagen zu E1/E2 (zwei Ablagen), zum RWI-Ausfall (§ 6) und zu E30 (keine personenbezogene Kennung im RWI) bleiben unverändert gültig.

**Thementreffpunkt (MYS-13-03):** `GET /api/mys/v1/themen/{tag}` ist rein lesend; er löst keinen RWI-Aufruf und keinen SignalR-Hinweis aus. Ausblendung und Sperre gelten immer, die Reichweite E-MYS-158 bei gesetztem `ort_id`.

**Persönlicher Treffpunkt und Konto-Kopf (MYS-13-04):** `GET /api/mys/v1/personen/{kontoId}/beitraege` und `GET /api/mys/v1/personen/{kontoId}` sind rein lesend; sie lösen keinen RWI-Aufruf und keinen SignalR-Hinweis aus. Ausblendung und Sperre gelten immer; der persönliche Treffpunkt hat keine Reichweitenprüfung (E-MYS-158), weil A13 keinen Ortsbezug des Lesers hat.

## 11. Konto-Voreinstellungen

**Grundlage:** Stufe 2, E-MYS-144/146; Datenhaltung in `datastructure.md` § 53. Beide Endpunkte nur mit gültiger Sitzung (`mys_sitzung`), ohne Kontoparameter im Pfad; das Konto ergibt sich aus der Sitzung.

- **`GET /api/mys/v1/konto/voreinstellungen`** → `200` mit `art`, `ortId`, `ortName`, `empfaengerkreis`, `zeitVon`, `zeitBis`, `zuletztGeaendertAm`. Ohne gespeicherte Zeile liefert der Dienst die **Vorgaben** (`art: "nicht_bestimmt"`, `ortId` = Heimatort, `empfaengerkreis: "nachbarschaft"`, Zeiten `null`) — kein `404`.
- **`PATCH /api/mys/v1/konto/voreinstellungen`** → teilweise Änderung, `200` mit demselben Körper wie `GET`, idempotent. `400` bei unbekanntem Feld, bei `empfaengerkreis` außerhalb der zwei Werte (`heimatort`, `nachbarschaft`), bei nur einer der beiden Zeiten und bei `zeitBis < zeitVon`. `401` ohne Sitzung.
- Die Seite A6 (‚Meine Voreinstellungen') nutzt genau diese beiden Endpunkte (gebaut mit `MYS-12-08`).

Antwortfeldnamen in camelCase wie die übrigen Konto-Endpunkte. Keine erfundene Versionierung, kein neuer Präfix.
