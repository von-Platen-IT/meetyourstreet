# WP-08i · Abnahme im Zusammenspiel (Fall Orsbeck) und Richtigstellung § 4

Kennung: MYS-08-12 · Stand: 27.12.2026

## 1. Aufbau

- **Prüfdatei:** `tests/Mys.Tests/ZusammenspielTests.cs` (neu).
- **Muster:** `WebApplicationFactory<Program>`, Sitzungs-Cookie (`mys_sitzung`), Endpunkt-Hilfen
  nach `tests/Mys.Tests/KontoEndpunkteTests.cs` (`RegistriereUndMeldeAnAsync`, `MitCookie`),
  RWI-Doppel `RwiDoppel` nach `tests/Mys.Tests/BeitragIndexierungTests.cs` (Felder `LetzteKarte`,
  `Aufrufe`).
- **Testdaten:** ein synthetischer Ort (`Wassenberg`, Geonames `2813786`), künstliche Konten
  (`leitung@example.de`, `mitglied@example.de`, `unbeteiligt@example.de`, `suchende@example.de`,
  `helfer@example.de`, `dritter@example.de`), synthetische Termine am 01./02.07.2026.
- **Rollen in einem Ort:** Leitung, Mitglied, unbeteiligtes Konto (im selben Ort, nicht Mitglied),
  Gast (ohne Cookie). Im Hilfefall zusätzlich suchende Person, Helfer und Dritter.
- **Endpunkte:** `POST /api/mys/v1/beitraege`, `POST /api/mys/v1/initiativen`,
  `POST /api/mys/v1/initiativen/{id}/mitglieder`,
  `POST /api/mys/v1/initiativen/{id}/terminwahl/vorschlaege`,
  `PUT /api/mys/v1/terminwahl/{id}/stimmen/{vorschlagId}`,
  `POST /api/mys/v1/terminwahl/{id}/bestaetigen`,
  `POST /api/mys/v1/terminwahl/{id}/freigeben`,
  `POST /api/mys/v1/initiativen/{id}/ergebnis`,
  `GET /api/mys/v1/beitraege/{id}`, `GET /api/mys/v1/termine`,
  `GET /api/mys/v1/terminwahl/{id}`, `GET /api/mys/v1/gespraeche/{id}/nachrichten`,
  `GET /api/mys/v1/beitraege/{id}/zusagen`, `GET /api/mys/v1/initiativen/{id}`,
  `POST /api/mys/v1/beitraege/{id}/hilfegesuch`, `GET /api/mys/v1/hilfegesuche`,
  `PATCH /api/mys/v1/hilfegesuche/{id}`, `POST /api/mys/v1/kontaktanfragen`,
  `POST /api/mys/v1/beitraege/{id}/antworten`, `POST /api/mys/v1/beitraege/{id}/zusagen`,
  `GET /api/mys/v1/gespraeche`.
- **Keine neue Tabelle, kein RWI-Lauf:** die Prüffälle nutzen nur bestehende Endpunkte und Tabellen;
  das RWI wird ausschließlich über das `IRwiZugriff`-Doppel angesprochen.

## 2. Prüffälle mit Beispiel und Gegenbeispiel

### a) Initiative mit Leitung, Mitglied, Gast (M06, M33, M36, M37)

Test: `Initiative_SichtbarkeitFuerGastUndUnbeteiligten_UndRwiDaten`
(`tests/Mys.Tests/ZusammenspielTests.cs:349`).

Ablauf: Aushang schreiben → Initiative gründen → Mitglied tritt bei → Leitung legt zwei Zeiten
vor → Mitglied stimmt ab → Leitung bestätigt intern → Freigabe mit Vorschau → öffentliches
Ergebnis.

| Prüfung | Beispiel | Gegenbeispiel |
|---|---|---|
| Aushang | Gast `GET /beitraege/{id}` → 200 | — |
| Freigegebener Termin | Gast `GET /beitraege/{terminBeitragId}` → 200; unbeteiligtes Konto `GET /termine?ort_id=…` → 200, enthält `termin_id` | — |
| Ergebnis | Gast `GET /beitraege/{ergebnisBeitragId}` → 200 | — |
| Zusageliste | Leitung (Organisation) → 200 | Gast → 401; unbeteiligtes Konto → 403 |
| Stimmen/Summen | Mitglied `GET /terminwahl/{id}` → 200 mit `summen` | Gast → 401; unbeteiligtes Konto → 403 |
| Gruppenraum/Verlauf | Mitglied `GET /gespraeche/{id}/nachrichten` → 200 | Gast → 401; unbeteiligtes Konto → 403 |
| Initiative lesen | öffentlich → 200 | unbeteiligtes Konto: `mitglied=false`, `leitung=false`, `terminwahl_id=null` |

### b) Nachbarschaftshilfe ohne Gruppe (M34, M23)

Test: `HilfeOhneGruppe_M23AnfrageOhneFreitext_UndZusageBelegtKeineTeilnahme`
(`tests/Mys.Tests/ZusammenspielTests.cs:461`).

| Prüfung | Beispiel | Gegenbeispiel |
|---|---|---|
| Hilfe eröffnen | suchende Person → 201 | — |
| Offene Liste | enthält `hilfegesuchId` und `stand=gesucht` | nach `hilfe_gefunden` nicht mehr enthalten |
| Stand ändern | suchende Person → 200 | Dritter → 403; Helfer → 403 |
| Wiederöffnen | `erledigt` → `gesucht` → 200, wieder in offener Liste | — |
| Kontaktanfrage M23 | Helfer `POST /kontaktanfragen` mit `bezugBeitragId` → 201; Zeile `hinweis=null`; Tabelle `kontaktanfrage` hat keine Spalte `text`/`nachricht` | — |
| Öffentliche Antwort | `POST /beitraege/{id}/antworten` → 201 | `count(gespraech)=0` (keine private Freigabe) |
| Zusage | `POST /beitraege/{id}/zusagen` → 201 | `count(gespraech)=0`; `GET /gespraeche` → `[]` |

### c) Zusage belegt keine Teilnahme (M32)

Im Hilfefall belegt: eine Zusage erzeugt kein Gespräch und keinen Gruppenraum; die eigene
Gesprächsliste bleibt leer (`tests/Mys.Tests/ZusammenspielTests.cs:461`).

### d) RWI-Datenprüfung (E30, E29)

| Prüfung | Ergebnis |
|---|---|
| RWI-Karte trägt keine personenbezogene Kennung | `LetzteKarte.Url` enthält `/b/{beitragId}`, aber keine E-Mail, keinen Anzeigenamen, keine Konto-Kennung |
| RWI-Aufrufe = veröffentlichte öffentliche Beiträge | Initiative-Fall: 3 Beiträge (Aushang, Terminbeitrag, Ergebnisbeitrag) = 3 Aufrufe; Hilfe-Fall: 2 Beiträge (Aushang, Antwort) = 2 Aufrufe |
| Kein RWI-Schreibweg für interne Vorgänge | Zusagen, Stimmen, Gruppenbeiträge, Meldungen, private Nachrichten erhöhen `Aufrufe` nicht |

## 3. Fundstellen

- `tests/Mys.Tests/ZusammenspielTests.cs:349` — `Initiative_SichtbarkeitFuerGastUndUnbeteiligten_UndRwiDaten`
- `tests/Mys.Tests/ZusammenspielTests.cs:461` — `HilfeOhneGruppe_M23AnfrageOhneFreitext_UndZusageBelegtKeineTeilnahme`
- `tests/Mys.Tests/ZusammenspielTests.cs:45` — `RwiDoppel` (`LetzteKarte`, `Aufrufe`)

## 4. Ergebnis und Grenzen

- Beide Prüffälle grün (siehe `BERICHT.md` für die Zahlen des Gesamtlaufs).
- **Gast (ohne Cookie):** sieht Aushang, freigegebenen Terminbeitrag und Ergebnis; Interna
  (Zusageliste, Terminwahl, Gruppenraum) → 401.
- **Unbeteiligtes Konto (im selben Ort, nicht Mitglied):** sieht Aushang, Termin und Ergebnis;
  Interna → 403; Initiative lesbar, aber ohne Mitgliedschaft ohne Interna.
- **Mitglied:** sieht Summen und Gruppenraum (Gegenprobe).
- **Ausgetreten/blockiert:** nicht eigener Prüfgegenstand dieses Pakets; die bestehenden
  Einzelfallprüfungen (`InitiativeEndpunktTests`, `PrivatTests`) decken Austritt und Sperre ab.
- **Äußere Grenze:** echte Browser-, Geräte- und Personenproben (NFA-05-Personenteil, M20,
  M25/M26-Ernstfall, M43/M44/M46/M47/M48) und der Einbau in `buergerlobby.org` (M28) bleiben
  bei Bernd.
