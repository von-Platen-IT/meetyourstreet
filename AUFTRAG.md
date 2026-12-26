# Auftrag an Zoo Code

Kennung: MYS-05A-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05a · Teil 1: Einzelgespräch — Kontaktanfrage und Nachrichten (M23)

Rolle: Kern-Regeln, Datenhaltung/Zugriff. WP-05 Teil 1–5 sind abgenommen. Jetzt M23 „Privater Kontakt“ (README § 7.2). **Noch kein** Endpunkt, **keine** Route, **keine** Oberfläche, **kein** SignalR, **kein** RWI-Aufruf. Löschfristen werden **nicht** erfunden (GESPRAECH-01 bleibt offen). Private Inhalte bleiben ausschließlich in mys (P1, ZM4, E30).

**Vorab — Schritt 0 (sonst scheitern die Tests):** Jede vorhandene Testdatei in `tests/Mys.Tests/` führt eine feste `DROP TABLE`-Liste und ist nicht parallel (`TestParallelitaet.cs`). Sobald `db/mys-schema.sql` neue Tabellen erhält, **muss** jede dieser Listen die vier neuen Tabellen mit `CASCADE` enthalten — sonst scheitert die zweite Testklasse an bereits vorhandenen Tabellen. Prüfen mit `grep -rn "DROP TABLE" tests/` und alle Treffer ergänzen.

**Erlaubte Änderungen (nur diese Dateien):**
- `db/mys-schema.sql` — die vier Tabellen `kontaktanfrage`, `gespraech`, `gespraech_teilnehmer`, `nachricht` nach `datastructure.md` § 37–39 anfügen: Spalten, fachliche Typen (`UUIDv7` → `uuid`, Zeitpunkt → `timestamptz`), Primärschlüssel (`nachricht`/`gespraech_teilnehmer` zusammengesetzt), Eindeutigkeiten (aktive Anfrage je `(von_konto_id, an_konto_id, bezug_beitrag_id)`; `gespraech.kontaktanfrage_id`/`initiative_id`; `(gespraech_id, sequenz)`; `(absender_konto_id, idempotenz_schluessel)`), Fremdverweise und die in § 39 genannten Nachlade-Indizes. Keine anderen Tabellen ändern. Stil der bestehenden Datei übernehmen (Konventionen § 1).
- `src/Mys.Core/PrivatRegeln.cs` — **neu**. Zustandskonstanten und Übergangsprüfungen für `kontaktanfrage` und `nachricht`, im Stil von `BeitragRegeln`/`KontoRegeln`. Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/KontaktanfrageRepository.cs` — **neu**.
- `src/Mys.Data/GespraechRepository.cs` — **neu** (`gespraech` + `gespraech_teilnehmer`).
- `src/Mys.Data/NachrichtRepository.cs` — **neu**.
- `src/Mys.Data/PrivatAblaeufe.cs` — **neu**. `KontaktAblaeufe` (stellen, annehmen, ablehnen, zurückziehen, beenden) und `NachrichtAblaeufe` (senden, bearbeiten, löschen, vorwärts/rückwärts nachladen) mit Ergebnistypen (Form frei, Zählwerte/Werte nicht).
- `tests/Mys.Tests/PrivatTests.cs` — **neu**. Prüfläufe siehe Abnahme.
- `tests/Mys.Tests/*.cs` (vorhandene) — **nur** die `DROP TABLE`-Liste je Datei um die vier neuen Tabellen ergänzen.
- `docs/privat-teil1-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Übergang, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein Endpunkt, keine Route, keine Oberfläche; kein SignalR; keine Änderung an `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt; kein `IRwiZugriff`-Aufruf; keine Löschfrist erfinden.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-19 bis E-MYS-22):**
- **E-MYS-19 — Schema zuerst, alle Testlisten nachziehen.** Die vier Tabellen kommen mit diesem Paket in `db/mys-schema.sql` (Reihenfolge V0: `datastructure.md` → Schema → Code). Die vorhandenen `DROP TABLE`-Listen werden mitgezogen (siehe Schritt 0).
- **E-MYS-20 — Erneute Anfrage nach Ablehnung.** Nach Ablehnung oder Rücknahme ist eine neue Anfrage desselben Absenders an denselben Empfänger nur über einen Richtungswechsel möglich: nur wenn die zuvor ablehnende Person selbst eine Kontaktanfrage an den Absender richtet, entsteht wieder eine offene Anfrage. Eine doppelte Betätigung erzeugt keine zweite offene Anfrage (Eindeutigkeit über `zustand = offen`).
- **E-MYS-21 — Zugriff nur für Teilnehmer.** Annehmen legt genau ein `gespraech (art = einzel, kontaktanfrage_id)` und zwei `gespraech_teilnehmer` (rolle `mitglied`, `gueltig_von = jetzt`) an; Schreiben ist erst nach Annahme möglich (M23). Zugriff auf ein Einzelgespräch hat nur ein Teilnehmer mit leerem `gueltig_bis`; ein Dritter wird auch über eine bekannte Kennung abgewiesen (M27).
- **E-MYS-22 — Sequenz und Idempotenz.** `nachricht.sequenz` wird beim Senden als `max(sequenz)+1` je Gespräch innerhalb derselben Transaktion vergeben; gelöschte Nachrichten behalten ihren Platz (§ 39). `(absender_konto_id, idempotenz_schluessel)` ist eindeutig: derselbe Schlüssel liefert dieselbe Nachricht ohne Duplikat, abweichender Inhalt ist ein Konflikt. Beim Löschen wird `zustand = geloescht`, `text` geleert, `geloescht_am` gesetzt.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 1, § 20, § 30, § 36–39, § 44, § 46–49; README § 7.2 (M23, M27), § 8.1; `docs/beitrag-teil5-protokoll.md` als Stilvorbild.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 117 Tests bleiben grün; neue Tests grün:
- Anfrage stellen: zeigt Absender und Bezug, **kein** freier Nachrichtentext; eine zweite Betätigung erzeugt keine zweite offene Anfrage.
- Annehmen: genau ein Einzelgespräch und zwei Teilnehmer; `zustand = angenommen`, `beantwortet_am` gesetzt.
- Ablehnen: **kein** Gespräch; danach keine erneute Anfrage desselben Absenders ohne Richtungswechsel.
- Zurückziehen und Beenden: `zustand` gesetzt; Zugriff endet.
- Zugriff: nur die zwei Teilnehmer lesen/schreiben; ein Dritter (auch mit bekannter Kennung) wird abgewiesen.
- Nachricht senden: fortlaufende `sequenz`; derselbe Idempotenzschlüssel erzeugt kein Duplikat; gelöschte Nachricht bleibt als Platzhalter in der Sequenz.
- Nachladen: vorwärts über `(gespraech_id, sequenz)` nachholen, rückwärts ältere laden, geänderte/gelöschte werden im Ausschnitt übernommen.
- Kein `IRwiZugriff`-Aufruf in diesem Paket.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
