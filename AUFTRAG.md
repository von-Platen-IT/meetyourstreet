# Auftrag an Zoo Code

Kennung: MYS-06-24
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 24: Nachbesserung — die dokumentierte Schreibweise der Anfragefelder gilt

Rolle: Dienst und Prüfungen. Die **Oberfläche bleibt unverändert** (sie sendet bereits die richtigen
Feldnamen; der Dienst nimmt sie nur nicht an).

Teil 23 (MYS-06-23) ist geprüft und **vollständig** übernommen: A10 „Initiative“ liest öffentlich, Beitritt
und Austritt sind bedienbar. **336 Prüffälle grün** (von Hermes selbst reproduziert: `dotnet build Mys.slnx`
0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 336 gesamt, 336 erfolgreich, 0 übersprungen).

**Befund aus der Prüfung — zwei echte Mängel mit derselben Ursache.** Drei Anfrage-Records tragen kein
`[property: JsonPropertyName(…)]`; damit gilt die Standard-Schreibweise des Dienstes (camelCase), die
Oberfläche sendet aber die in `docs/01-mys-schnittstelle.md` und `uistructure.md` genannten Namen:

| Weg | Was die Seite sendet | Was der Dienst verlangt | Wirkung heute |
|---|---|---|---|
| A3 „Initiative gründen“ (`beitrag.js`, Zeile 394) | `ursprung_beitrag_id` | `ursprungBeitragId` | `400` „ursprung_beitrag_id ist Pflicht.“ |
| A8 „Nachricht senden“ (`gespraeche.js`, Zeile 370) | `idempotenz_schluessel` | `idempotenzSchluessel` | `400` „Text und Idempotenzschluessel sind noetig.“ |

**Belegt, nicht vermutet:** der Dienst antwortet camelCase (die Prüfungen lesen `initiativeId` aus
`InitiativeAntwort`); ein Probelauf mit den Web-Standardeinstellungen (`JsonSerializerDefaults.Web`) bindet
`{"ursprung_beitrag_id":…}` zu `NULL` und `{"ursprungBeitragId":…}` richtig; nichts im Projekt überschreibt
die JSON-Einstellungen (`grep` nach `JsonOptions`, `NamingPolicy`, `SerializerOptions` in `src/Mys.Api` und
`src/Mys.Web` findet nur `HttpRwiZugriff.cs`). Die bisherigen Prüfungen konnten das nicht sehen: die
Oberflächen-Prüfungen lesen nur den Quelltext der Seiten, die Endpunkt-Prüfungen senden camelCase.

Die Entscheidungen für dieses Paket stehen in **E-MYS-83** und **E-MYS-84** in `docs/entscheidungen.md` —
dort bereits protokolliert, **nicht** ändern.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/InitiativeEndpunkte.cs` — `InitiativeGruendenAnfrage` und `InitiativeAbschliessenAnfrage`
   bekommen je Feld ein `[property: JsonPropertyName(…)]` in der dokumentierten Schreibweise:
   `ursprung_beitrag_id`, `titel`, `ziel` sowie `ergebnis_beitrag_id` (Muster: `BeitragAnlegenAnfrage` in
   `BeitragEndpunkte.cs`). Wege, Antwortcodes und Antwortfelder bleiben **unverändert**.
2. `src/Mys.Web/KontaktEndpunkte.cs` — `NachrichtSendenAnfrage` bekommt
   `[property: JsonPropertyName("text")]` und `[property: JsonPropertyName("idempotenz_schluessel")]`.
   Sonst nichts an dieser Datei.
3. Prüfungen auf die Nutzlast der Oberfläche umstellen — **nur die Nutzlasten**, keine Umbauten; lokale
   Variablennamen dürfen bleiben, wie sie sind:
   - `tests/Mys.Tests/InitiativeEndpunktTests.cs` — 11 Stellen: `ursprungBeitragId` → `ursprung_beitrag_id`
     (Zeilen 211, 254, 260, 266, 455, 588, 603, 618) und `ergebnisBeitragId` → `ergebnis_beitrag_id`
     (Zeilen 383, 389, 400).
   - `tests/Mys.Tests/InitiativeErgebnisEndpunktTests.cs` — Zeilen 238 (`ursprung_beitrag_id`) und 386
     (`ergebnis_beitrag_id`).
   - `tests/Mys.Tests/TerminwahlEndpunktTests.cs` — Zeile 233 (`ursprung_beitrag_id`).
   - `tests/Mys.Tests/TerminwahlFreigabeEndpunktTests.cs` — Zeile 237 (`ursprung_beitrag_id`).
   - `tests/Mys.Tests/KontaktEndpunktTests.cs` — Zeilen 266 und 399 (`idempotenz_schluessel`).
   - `tests/Mys.Tests/OberflaecheTests.cs` Zeile 882 sendet bereits `ursprung_beitrag_id` und bleibt.
4. Zwei neue Prüffälle mit Beispiel und Gegenbeispiel (echte Sitzung, **genau** die Nutzlast der Seite):
   a. `tests/Mys.Tests/OberflaecheTests.cs` — `InitiativgruendenNimmtDieNutzlastDerOberflaeche`:
      `POST /api/mys/v1/initiativen` mit `{ ursprung_beitrag_id = <eigener veröffentlichter Beitrag>,
      titel, ziel }` → `201` mit `initiativeId`; **Gegenbeispiel:** derselbe Aufruf mit
      `{ ursprungBeitragId = … }` → `400`. Muster: `InitiativeGruendenOberflaeche_A3`,
      `VeroeffentlichtenBeitragAnlegenAsync`, `MitCookie`.
   b. `tests/Mys.Tests/KontaktEndpunktTests.cs` — `NachrichtSendenNimmtDieNutzlastDerOberflaeche`:
      `POST /api/mys/v1/gespraeche/{id}/nachrichten` mit `{ text, idempotenz_schluessel }` → `201` mit
      `nachrichtId` und `sequenz`; **Gegenbeispiel:** `{ text, idempotenzSchluessel }` → `400`.
      Muster: `GespraechStartenAsync`.
5. `docs/01-mys-schnittstelle.md` — Kopf **Fassung 0.11**, **Stand 27.12.2026**:
   - in der Einleitung ein Satz zur Schreibweise: „Anfragefelder tragen die hier genannten Namen in
     Kleinschreibung mit Unterstrich (`ursprung_beitrag_id`, `ergebnis_beitrag_id`, `idempotenz_schluessel`);
     die abweichende Schreibweise ohne Unterstrich wird nicht angenommen (`400`).“
   - in der Zeile **„Konto anlegen“** den Teil `idempotenz_schluessel` **entfernen** und stattdessen
     „kein Idempotenzschlüssel; doppelte E-Mail → `409`“ nennen (der Dienst führt beim Anlegen keine
     Idempotenz — E-MYS-84). Alle übrigen Zeilen bleiben unverändert.
6. `AGENTS.md` — **eine** Zeile unter „Abschluss je Paket“: „Prüffälle, die einen Weg der Oberfläche
   abdecken, senden genau die Nutzlast, die die Seite sendet (Feldnamen aus dem JavaScript), nicht eine
   eigene Schreibweise — sonst prüft der Prüffall einen anderen Weg als den ausgelieferten.“ Sonst nichts
   an `AGENTS.md`.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Gründen | echte Sitzung, eigener veröffentlichter Beitrag, Nutzlast `{ ursprung_beitrag_id, titel, ziel }` → `201` mit `initiativeId` | `{ ursprungBeitragId, … }` → `400`; ohne Sitzung weiterhin `401`; fremder oder unveröffentlichter Beitrag → `403` |
| Nachricht | aktiver Teilnehmer, `{ text, idempotenz_schluessel }` → `201` mit `nachrichtId` und `sequenz` | `{ text, idempotenzSchluessel }` → `400`; kein aktiver Teilnehmer → `403` |
| Abschließen | Leitung, `{ ergebnis_beitrag_id }` mit eigenem veröffentlichten Beitrag → `200`, `zustand = abgeschlossen` | fremder Entwurf als Ergebnisbeitrag → `403`; unbekannte Kennung → `404`; Feld ohne Unterstrich → `400` |
| Unterlagen | `docs/01` Fassung 0.11 mit dem Schreibweise-Satz und der berichtigten Zeile „Konto anlegen“; `AGENTS.md` mit der neuen Zeile | keine Datei außerhalb der Liste angefasst; Wege, Antwortcodes und Antwortfelder unverändert |
| Frühere Pakete bleiben | MYS-06-23 und alle früheren Pakete funktionieren unverändert | `uistructure.md`, `datastructure.md`, `README.md`, `db/mys-schema.sql` und die Oberfläche (`*.html`, `*.js`) bleiben unverändert |

**Ausgeschlossen:** keine Änderung an der Oberfläche (`*.html`, `*.js`), an `uistructure.md`,
`datastructure.md`, `README.md`, `abbildung-rwi.md`, `db/mys-schema.sql`, `docs/entscheidungen.md`,
`docs/wp-06-pruefprotokoll.md`, `KontoEndpunkte.cs` (die Zeile „Konto anlegen“ wird nur in `docs/01`
richtiggestellt, nicht im Code); kein neuer Endpunkt, keine neue Tabelle, keine Schema- oder
Migrationsänderung; keine Umbenennung von Wegen oder Antwortfeldern; kein SignalR, kein RWI-Aufruf;
keine Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf selbst
setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 336 Prüffälle grün; die zwei neuen kommen hinzu
(erwartet **338**). Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-24**,
danach Stopp.
