# WP-09l · Stufe-1-Durchlauf über die HTTP-Schnittstelle

**Kennung:** MYS-09-08 · **Stand:** 29.12.2026 · **Rolle:** Prüf- und Nachweisarbeit
**Testinstanz:** `mys-demo` auf `127.0.0.1:5088` (Heimatadresse `http://100.84.91.21:5088`), `meta` = `{"mys":true,"rwi":true}`, RWI-Demo auf `localhost:5080`.
**Prüfskript:** `/home/bernd/mys-demo/durchlauf0908.py` (Python 3, nur Standardbibliothek; Passwörter nur dort, nicht in diesem Protokoll).
**Konten:** A „Anna Durchlauf“ (Ort Baal, `01a2b970-ed09-7eab-b0ba-c385bd066696`), B „Bernd Durchlauf“ (Ort Birgden, `01a2b970-ec2f-7f98-bc70-be94b70dc4ea`), C „Clara Durchlauf“ (Ort Baal). E-Mail-Muster `durchlauf0908-<A|B|C>-<zeit>-<zufall>@example.test`. Beide Orte vorher per SQL gegen `ort_plz`/`ort` geprüft: `land='DE'`, `feature_class='P'`, `admin3_name='Kreis Heinsberg'`.

## 1. Aufbau

Der Durchlauf fährt die vier Wege über die HTTP-Schnittstelle der laufenden Instanz. Jeder Schritt nennt Methode, Pfad, Status und die geprüfte Wirkung. Abweichungen stehen als **Befund** mit wörtlicher Antwort und Fundstelle. Der erste Lauf (mit `+01:00`-Offsets in der Terminwahl) ist als Befund B1 festgehalten; der zweite Lauf nutzt UTC (`Z`), wie die Oberfläche (`toISOString()` in `terminwahl.js`).

## 2. Schritt 1 · Zwei frische Konten

| Aufruf | Status | Wirkung |
|---|---|---|
| `POST /api/mys/v1/konto/registrierung` (A, B, C) | 201 | `kontoId`, `bestaetigungId`; Testbetrieb liefert `bestaetigungsLink` |
| `POST /api/mys/v1/konto/bestaetigung` | 204 | E-Mail bestätigt |
| `POST /api/mys/v1/konto/anmeldung` | 200 | Sitzung, Cookie gesetzt |
| `GET /api/mys/v1/konto` | 200 | `ortsbestaetigungId` vorhanden, `ortszugehoerigkeit_status = unbestaetigt` |
| `POST /api/mys/v1/konto/ortsbestaetigung` | 204 | Ort bestätigt |
| `GET /api/mys/v1/konto` | 200 | `ortszugehoerigkeit_status = bestaetigt`, `ortsbestaetigungId = null` |

## 3. Schritt 2 · Hilfe und Zusage

| Aufruf | Status | Wirkung |
|---|---|---|
| `POST /api/mys/v1/beitraege` (A, Art `nachbarschaftshilfe`) | 201 | `beitrag_id`, `zustand = veroeffentlicht` |
| `POST /api/mys/v1/beitraege/{id}/hilfegesuch` (A) | 201 | `hilfegesuchId`, `stand = gesucht` |
| `POST /api/mys/v1/beitraege/{id}/zusagen` (B) | 201 | `zusageId` |
| `DELETE /api/mys/v1/beitraege/{id}/zusagen` (B) | 204 | Zusage zurückgenommen |
| `POST /api/mys/v1/beitraege/{id}/zusagen` (B, zweites Mal) | 200 | dieselbe `zusageId` (reaktiviert) |
| `POST /api/mys/v1/beitraege/{id}/zusagen` (B, doppelt) | 200 | dieselbe `zusageId`, keine zweite Zusage |
| `GET /api/mys/v1/beitraege/{id}/zusagen` (A) | 200 | genau ein Eintrag, `zustand = zugesagt`, `anzeigename = Bernd Durchlauf` |

**Befund B3 (Hilfegesuch-Antwort):** Die Antwort auf `POST .../hilfegesuch` trägt `eroeffnetAm` und `standGeaendertAm` als `0001-01-01T00:00:00+00:00` (Default), obwohl das Hilfegesuch angelegt wurde. Fundstelle: `docs/01-mys-schnittstelle.md` § 2 „Hilfegesuch eröffnen“ (201 mit `hilfegesuch_id`); die Zeitpunkte sind in der Antwort nicht belegt. Kein Datenverlust, aber die Antwort ist irreführend.

## 4. Schritt 3 · Gruppe mit Termin

| Aufruf | Status | Wirkung |
|---|---|---|
| `POST /api/mys/v1/beitraege` (A, Art `gemeinsame_aktion`) | 201 | `beitrag_id` |
| `POST /api/mys/v1/initiativen` (A) | 201 | `initiativeId` |
| `POST /api/mys/v1/initiativen/{id}/mitglieder` (B) | 201 | Mitgliedschaft aktiv |
| `POST /api/mys/v1/initiativen/{id}/terminwahl/vorschlaege` (A, UTC) | 200 | `terminwahl_id`, zwei Vorschläge |
| `GET /api/mys/v1/terminwahl/{tw}` (B) | 200 | Vorschläge und Summen (0/0) |
| `PUT /api/mys/v1/terminwahl/{tw}/stimmen/{vid}` (B, `ja`) | 200 | Stimme gesetzt |
| `DELETE /api/mys/v1/initiativen/{id}/mitglieder/{B}` (B) | 204 | Austritt |
| `GET /api/mys/v1/initiativen/{id}` (A) | 200 | `mitglied=true`, `leitung=true`, `terminwahl_id` gesetzt; **keine** Mitgliederliste, **keine** Stimmen, **kein** Austritt |
| `GET /api/mys/v1/initiativen/{id}` (ohne Sitzung) | 200 | `mitglied=false`, `leitung=false`, `terminwahl_id=null`; keine internen Angaben |
| `GET /api/mys/v1/terminwahl/{tw}` (ohne Sitzung) | 401 | Summen nur für Mitglieder |
| `GET /api/mys/v1/beitraege/{ursprung}` (ohne Sitzung) | 200 | nur öffentlicher Beitrag, `initiative_mitglied=false` |

**Befund B1 (Terminwahl-Vorschläge mit Offset):** Im ersten Lauf mit `beginn_am`/`ende_am` als `2027-01-10T09:00:00+01:00` antwortete `POST /api/mys/v1/initiativen/{id}/terminwahl/vorschlaege` mit **500** und leerem Rumpf. Im Log: `System.InvalidCastException: Could not bind parameter 'BeginnAm' of CLR type 'System.DateTimeOffset' to PostgreSQL type 'timestamp with time zone' … Cannot write DateTimeOffset with Offset=01:00:00, only offset 0 (UTC) is supported.` (Fundstelle: `TerminwahlRepository.VorschlagAnlegenAsync`, `src/Mys.Data/TerminwahlRepository.cs:81`). Die Oberfläche sendet `toISOString()` (UTC), daher ist der Weg der Seite mit `Z` erfolgreich (200). Die Schnittstelle sollte einen Offset normalisieren oder mit `400` ablehnen, nicht mit `500`. Fundstelle der Zusage: `docs/01-mys-schnittstelle.md` § 2 „Terminwahl: Vorschläge“ (ISO-Zeitpunkte).

## 5. Schritt 4 · Privates Einzelgespräch

| Aufruf | Status | Wirkung |
|---|---|---|
| `POST /api/mys/v1/beitraege` (B, Art `nachbarschaftshilfe`) | 201 | `beitrag_id` |
| `POST /api/mys/v1/kontaktanfragen` (A, `bezugBeitragId`) | 201 | `kontaktanfrageId` |
| `POST /api/mys/v1/kontaktanfragen/{id}/ablehnen` (B) | 200 | `zustand = abgelehnt`, kein Gespräch |
| `GET /api/mys/v1/gespraeche` (A) | 200 | nur das Gruppen-Gespräch der Initiative, **kein** Einzelgespräch |
| `POST /api/mys/v1/gespraeche/{kontaktanfrageId}/nachrichten` (A) | 404 | `gespraech_nicht_gefunden`; A kann nicht schreiben |
| `POST /api/mys/v1/kontaktanfragen` (A, zweiter Beitrag) | 403 | `blockiert` (siehe B2) |
| `POST /api/mys/v1/kontaktanfragen` (C, `bezugBeitragId`) | 201 | `kontaktanfrageId` |
| `POST /api/mys/v1/kontaktanfragen/{id}/annehmen` (B) | 200 | `gespraechId` |
| `POST /api/mys/v1/gespraeche/{gid}/nachrichten` (C) | 201 | `sequenz = 1` |
| `POST /api/mys/v1/gespraeche/{gid}/nachrichten` (B) | 201 | `sequenz = 2` |
| `GET /api/mys/v1/beitraege/{beitragB2}` (ohne Sitzung) | 200 | nur öffentlicher Beitrag, **keine** private Freigabe, kein Gesprächsbezug |
| `GET /api/mys/v1/gespraeche` (ohne Sitzung) | 401 | Gespräche nur für angemeldete Konten |

**Befund B2 (Kontaktanfrage nach Ablehnung):** Nach der Ablehnung einer Kontaktanfrage liefert eine zweite Anfrage an dasselbe Konto – auch zu einem **anderen** Beitrag – `403` mit `urn:mys:problem:blockiert` und dem Text „Zwischen den Konten besteht eine aktive Sperre oder eine erneute Anfrage ist gesperrt.“ Das ist durch `datastructure.md` § 715/912 gedeckt („Nach Ablehnung ist keine erneute Anfrage zum selben Kontakt ohne Freigabe möglich“), weicht aber von der Auftragserwartung „Zweite Anfrage zu einem anderen Beitrag → B stimmt zu“ ab. Der Annahme-Weg wurde deshalb mit Konto C belegt; A und B konnten nach der Ablehnung nicht mehr in ein Einzelgespräch kommen.

## 6. Schritt 5 · Melden/Blockieren

| Aufruf | Status | Wirkung |
|---|---|---|
| `POST /api/mys/v1/meldungen` (B, `zielArt=beitrag`, `zielId=A-Beitrag`) | 201 | `meldungId`, vertraulich |
| `POST /api/mys/v1/sperren` (B, `blockiertesKontoId=A`) | 201 | `sperreId`, wirkt sofort |
| `GET /api/mys/v1/beitraege?ort_id=ORT_B` (A) | 200 | B's öffentliche Beiträge bleiben sichtbar (Sperre wirkt laut `docs/01-mys-schnittstelle.md` § 2 „Blockieren“ gegen Anfragen, Einladungen, direkte Nachrichten, nicht gegen öffentliche Beiträge) |
| `POST /api/mys/v1/kontaktanfragen` (A, `anKontoId=B`) | 403 | `blockiert` |
| `GET /api/mys/v1/meldungen` (A) | 403 | `kein_recht`; Meldung und meldende Person nur für Moderation |

## 7. Schritt 6 · RWI-Grenze

`GET http://localhost:5080/api/v1/feed?lat=51.03334&lon=6.28191` → **200**, `anzahl = 5`, `zellen = 25`. Die `items` enthalten die veröffentlichten Aushänge (Hilfe, Gruppe) und einen älteren Aushang, jeweils nur `guid` und `url` auf den Permalink. **Nicht** enthalten: Gruppe/Initiative, Teilnehmer, Abstimmung, Meldung, private Nachricht. Nur gelesen; im RWI wurde nichts geschrieben außer dem, was mys beim Aushang selbst tut.

## 8. Abweichungen/Befunde (Zusammenfassung)

1. **B1** Terminwahl-Vorschläge mit `+01:00`-Offset → `500` (`InvalidCastException`, Npgsql nur UTC). Mit `Z` (Weg der Oberfläche) → `200`. Fundstelle: `docs/01-mys-schnittstelle.md` § 2 „Terminwahl: Vorschläge“; `src/Mys.Data/TerminwahlRepository.cs:81`.
2. **B2** Zweite Kontaktanfrage nach Ablehnung an dasselbe Konto → `403 blockiert`, auch zu einem anderen Beitrag. Durch `datastructure.md` § 715/912 gedeckt, weicht von der Auftragserwartung ab.
3. **B3** Hilfegesuch-Antwort trägt `eroeffnetAm`/`standGeaendertAm` als `0001-01-01T00:00:00+00:00`. Fundstelle: `docs/01-mys-schnittstelle.md` § 2 „Hilfegesuch eröffnen“.

## 9. Was nicht geprüft wurde

- Die Oberfläche selbst (nur HTTP-Schnittstelle; die Nutzlast der Terminwahl wurde aus `terminwahl.js` abgeleitet).
- Moderation (Meldeeingang, Meldung ansehen, Entscheidung) – nicht Teil dieses Auftrags.
- Terminwahl bestätigen/verwerfen/freigeben und öffentlicher Termin – nicht Teil dieses Auftrags.
- RWI-Schreibwege außer dem Aushang; RWI wurde nur gelesen.
- Die öffentliche Vorschau als Gast für den Ursprungsbeitrag wurde ohne Sitzung geprüft; die Initiative ohne Sitzung ebenfalls.
