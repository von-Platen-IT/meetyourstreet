# Auftrag an Zoo Code

Kennung: MYS-05A-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05a · Teil 2: Melden und Blockieren, Zutritt (M25, M27)

Rolle: Kern-Regeln, Datenhaltung/Zugriff. WP-05a Teil 1 (MYS-05A-01) ist abgenommen. Jetzt M25 „Melden und blockieren" und M27 „Zutritt" (README § 7.2). **Noch kein** Endpunkt, **keine** Route, **keine** Oberfläche, **kein** SignalR, **kein** RWI-Aufruf. Die Tabelle `moderationsentscheidung` gehört zu M26 und wird **nicht** angelegt (kommt mit MYS-05A-03). Löschfristen werden **nicht** erfunden (GESPRAECH-01, GESPRAECH-02, GESPRAECH-03 bleiben offen); die Moderationsrechte (MELDUNG-01) bleiben offen und folgen mit M26.

**Vorab — Schritt 0 (sonst scheitern die Tests):** Jede vorhandene Testdatei in `tests/Mys.Tests/` führt eine feste `DROP TABLE`-Liste und ist nicht parallel (`TestParallelitaet.cs`). Sobald `db/mys-schema.sql` die zwei neuen Tabellen erhält, **muss** jede dieser Listen `meldung` und `sperre` mit `CASCADE` enthalten — sonst scheitert die zweite Testklasse an bereits vorhandenen Tabellen. Prüfen mit `grep -rn "DROP TABLE" tests/` und alle Treffer ergänzen.

**Erlaubte Änderungen (nur diese Dateien):**
- `db/mys-schema.sql` — die zwei Tabellen `meldung` und `sperre` nach `datastructure.md` § 43 anfügen: Spalten und fachliche Typen (`UUIDv7` → `uuid`, Zeitpunkt → `timestamptz`), Primärschlüssel, Eindeutigkeit (aktive Sperre je `(sperrer_konto_id, gesperrtes_konto_id)`, also `WHERE gueltig_bis IS NULL`), CHECKs (`meldung.zustand` in `offen`/`geprueft`/`entschieden`; die Entscheidungsfelder gesetzt, sobald `entschieden`; `sperre` mit `aufgehoben_am`, sobald `gueltig_bis` gesetzt) und die in § 45 genannten Nachlade-Indizes. Stil der bestehenden Datei übernehmen (§ 1). Keine anderen Tabellen ändern, **keine** `moderationsentscheidung`.
- `src/Mys.Core/MeldeRegeln.cs` — **neu**. Zustandskonstanten und Übergangsprüfungen für `meldung` und `sperre`, im Stil von `PrivatRegeln`/`BeitragRegeln`. Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/MeldungRepository.cs` — **neu**.
- `src/Mys.Data/SperreRepository.cs` — **neu**.
- `src/Mys.Data/MeldeAblaeufe.cs` — **neu**. `MeldungAblaeufe` (melden, prüfen, entscheiden) und `SperreAblaeufe` (sperren, aufheben, Sperre prüfen) mit Ergebnistypen (Form frei, Zählwerte/Werte nicht).
- `tests/Mys.Tests/MeldeTests.cs` — **neu**. Prüfläufe siehe Abnahme.
- `tests/Mys.Tests/*.cs` (vorhandene) — **nur** die `DROP TABLE`-Liste je Datei um `meldung` und `sperre` ergänzen.
- `docs/melde-teil2-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Übergang, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein Endpunkt, keine Route, keine Oberfläche; kein SignalR; keine Änderung an `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt; kein `IRwiZugriff`-Aufruf; keine Löschfrist erfinden; **keine** Tabelle `moderationsentscheidung`; keine Änderung an den vier Tabellen aus Teil 1 außer über die `DROP TABLE`-Listen.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-23 und E-MYS-24):**
- **E-MYS-23 — Meldung ist vertraulich und polymorph.** `ziel_art` (`beitrag`, `nachricht`, `kontaktanfrage`, `gruppe`) und `ziel_id` bilden den Verweis ohne Datenbank-Fremdschlüssel (datastructure.md § 43: „Fremdverweis je nach `ziel_art`"). Zustandsübergänge: `offen → geprueft → entschieden` und `offen → entschieden`; `geprueft` setzt `bearbeitet_am`, `entschieden` verlangt `entscheidung`, `entschieden_von_konto_id` und `entschieden_am`. Kein öffentlicher Weg zu Meldung oder meldender Person; die Rechtprüfung (nur Berechtigte, MELDUNG-01) folgt mit M26 (MYS-05A-03).
- **E-MYS-24 — Sperre wirkt zweiseitig und sofort.** Je Richtung eine eigene Zeile (`sperrer_konto_id`, `gesperrtes_konto_id`); eindeutig nur solange aktiv (`gueltig_bis IS NULL`), deshalb eine zweite aktive Sperre derselben Richtung nicht möglich. Eine aktive Sperre in **eine** Richtung blockiert neue Kontaktanfragen in **beide** Richtungen (M25: „wirkt sofort gegen neue Anfragen"). Aufhebung setzt `gueltig_bis` und `aufgehoben_am` (GESPRAECH-03: unbefristet bis Aufhebung). `KontaktAblaeufe.StellenAsync` prüft die Sperre vor dem Anlegen und weist mit dem Ergebnis `Blockiert` ab; Einladungen und direkte Nachrichten folgen mit M33/M25-Endpunkten.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 1, § 20, § 30, § 43–45, § 48; README § 7.2 (M25, M27), § 8.1; `docs/privat-teil1-protokoll.md` als Stilvorbild.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 128 Tests bleiben grün; neue Tests grün:
- Melden: `ziel_art`, `ziel_id` und `grund` sind Pflicht; gespeichert wird `zustand = offen`; Melder und Grund werden nicht über einen öffentlichen Weg ausgeliefert.
- Entscheiden: `geprueft` setzt `bearbeitet_am`; `entschieden` setzt `entscheidung`, `entschieden_von_konto_id` und `entschieden_am`; der Übergang von `entschieden` zurück ist abgewiesen.
- Sperren: eine aktive Sperre blockiert eine neue Kontaktanfrage in **beide** Richtungen; eine zweite aktive Sperre derselben Richtung entsteht nicht (Eindeutigkeit); nach Aufhebung ist die Anfrage wieder möglich.
- Zutritt (M27): ein Dritter mit bekannter Gesprächskennung bleibt abgewiesen (Gegenprobe aus Teil 1 erneut grün); Meldungen und Sperren haben keinen öffentlichen Lese- oder Schreibweg.
- Kein `IRwiZugriff`-Aufruf in diesem Paket.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
