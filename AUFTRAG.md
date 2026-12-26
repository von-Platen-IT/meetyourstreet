# Auftrag an Zoo Code

Kennung: MYS-05A-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05a · Teil 3: Moderation (M26; MELDUNG-01 als E-MYS-25)

Rolle: Kern-Regeln, Datenhaltung/Zugriff. WP-05a Teil 2 (MYS-05A-02) ist abgenommen. Jetzt M26 „Moderation" (README § 7.2). **Noch kein** Endpunkt, **keine** Route, **keine** Oberfläche, **kein** SignalR, **kein** RWI-Aufruf. Die Ausblende-Wirkung auf gemeldete Inhalte und alle Endpunkte/Oberflächen folgen mit MYS-05A-04. Die Löschfristen bleiben offen (GESPRAECH-01, GESPRAECH-02).

**Vorab — Schritt 0 (sonst scheitern die Tests):** Jede vorhandene Testdatei in `tests/Mys.Tests/` führt eine feste `DROP TABLE`-Liste und ist nicht parallel (`TestParallelitaet.cs`). Sobald `db/mys-schema.sql` die neue Tabelle erhält, **muss** jede dieser Listen `moderationsentscheidung` mit `CASCADE` enthalten — sonst scheitert die zweite Testklasse an bereits vorhandenen Tabellen. Prüfen mit `grep -rn "DROP TABLE" tests/` und alle Treffer ergänzen.

**Erlaubte Änderungen (nur diese Dateien):**
- `db/mys-schema.sql` — die Tabelle `moderationsentscheidung` nach `datastructure.md` § 43 anfügen: Spalten und fachliche Typen (`UUIDv7` → `uuid`, Zeitpunkt → `timestamptz`), Primärschlüssel `entscheidung_id`, Fremdverweise (`meldung_id` auf `meldung`, `moderator_konto_id` auf `konto`), CHECKs (`entscheidung` in `ausblenden`/`sperren`/`keine_massnahme`; `begruendung` nicht leer) und den Stil der bestehenden Datei (§ 1). Keine anderen Tabellen ändern, außer über die `DROP TABLE`-Listen.
- `datastructure.md` — **nur** § 48: die Zeile MELDUNG-01 von `[OFF]` auf `[ENT]` setzen, die Entscheidungstendenz auf den Beschluss E-MYS-25 (aktive Rolle `moderator`) ändern. Sonst keine Änderung an `datastructure.md`.
- `src/Mys.Core/ModerationsRegeln.cs` — **neu**. Entscheidungskonstanten (`ausblenden`, `sperren`, `keine_massnahme`), Rollenname `moderator`, Prüfung der Entscheidungswerte, im Stil von `MeldeRegeln`. Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/ModerationsRepository.cs` — **neu**. Anlegen, Lesen je Meldung.
- `src/Mys.Data/ModerationsAblaeufe.cs` — **neu**. `ModerationsAblaeufe` (sehen, entscheiden) mit Ergebnistypen (Form frei, Zählwerte/Werte nicht). Rechteprüfung über `RolleRepository.RollenJeKontoAsync`.
- `tests/Mys.Tests/ModerationsTests.cs` — **neu**. Prüfläufe siehe Abnahme.
- `tests/Mys.Tests/*.cs` (vorhandene) — **nur** die `DROP TABLE`-Liste je Datei um `moderationsentscheidung` ergänzen.
- `docs/moderations-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein Endpunkt, keine Route, keine Oberfläche; kein SignalR; keine Ausblende-Wirkung auf `beitrag`/`nachricht` (folgt mit MYS-05A-04); keine Änderung an `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt; kein `IRwiZugriff`-Aufruf; keine Löschfrist erfinden; keine Änderung an den Tabellen aus Teil 1 und 2 außer über die `DROP TABLE`-Listen.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-25):**
- **E-MYS-25 — Moderationsrecht ist die aktive Rolle `moderator` (MELDUNG-01).** Das Recht auf Sehen und Entscheiden ist die aktive Rollenzuordnung `moderator` über `rolle`/`konto_rolle` (`gueltig_bis IS NULL`), geprüft mit `RolleRepository.RollenJeKontoAsync`. `ModerationsAblaeufe.SeenAsync` liefert einem aktiven Moderator die Meldung (Grund, meldende Person, `ziel_art`, `ziel_id`, Zustand, Zeiten) und weist Nicht-Berechtigte ab; den gezielt beigefügten Inhalt löst erst das Endpunkt-Paket auf, weil jede Inhaltsart ihren eigenen Leseweg und ihr eigenes Recht hat. `ModerationsAblaeufe.EntscheidenAsync` prüft das Recht, schreibt eine Zeile `moderationsentscheidung` (`meldung_id`, `moderator_konto_id`, `entscheidung`, `begruendung` Pflicht, `erstellt_am`) und setzt die Meldung über `MeldungAblaeufe.EntscheidenAsync` auf `entschieden` (`entschieden_von_konto_id` = Moderator, `entschieden_am`). Bei `entscheidung = sperren` wird das betroffene Konto über den bestehenden Weg `KontoAblaeufe.SperrenAsync` gesperrt (Sitzungen widerrufen). `MeldungAblaeufe` aus Teil 2 bleibt unverändert der Übergangsbaustein; die Rechteprüfung sitzt in `ModerationsAblaeufe`.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 1, § 17, § 20, § 26, § 43, § 44, § 48; README § 7.2 (M26), § 8.1; `docs/melde-teil2-protokoll.md` als Stilvorbild.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 134 Tests bleiben grün; neue Tests grün:
- Sehen: ein aktiver `moderator` liest Meldung, Grund und meldende Person; ein Konto ohne aktive Rolle `moderator` wird abgewiesen (kein öffentlicher Weg zu Meldung oder meldender Person).
- Entscheiden: nur ein aktiver `moderator` darf entscheiden; `entscheidung` in `ausblenden`/`sperren`/`keine_massnahme`, `begruendung` ist Pflicht; es entsteht genau eine `moderationsentscheidung`-Zeile, die Meldung steht danach auf `entschieden` mit `entschieden_von_konto_id` = Moderator und `entschieden_am`; ein zweiter Entscheid ist abgewiesen.
- Sperren: `entscheidung = sperren` setzt das betroffene Konto auf `zustand = gesperrt` und widerruft dessen Sitzungen.
- Kein `IRwiZugriff`-Aufruf in diesem Paket.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
