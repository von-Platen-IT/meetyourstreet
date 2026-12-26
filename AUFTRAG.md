# Auftrag an Zoo Code

Kennung: MYS-03-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-03 · Konto, Teil 1: Datenhaltung und Regeln (ohne Oberfläche, ohne E-Mail-Versand)

Nur nach Freigabe gemäß AGENTS.md. Rolle: Datenhaltung. Teil 1 umfasst ausschließlich Schema, Kernregeln und Datenzugriff des Kontos. Endpunkte, Oberfläche, echter E-Mail-Versand sowie die Abläufe Sperre, Löschung und Wohnortwechsel folgen in Teil 2.

**Erlaubte Änderungen:** `db/mys-schema.sql` (Tabellen des Kontos nach `datastructure.md` Teil 2 § 14–18), `src/Mys.Core/**` (nur Regeln), `src/Mys.Data/**` (Datenzugriff), `tests/Mys.Tests/**`, `docs/konto-teil1-protokoll.md` (neu), `datastructure.md` (nur belegte Korrekturen). **Nicht:** Endpunkte, Oberfläche, echter E-Mail-Versand, Rollenliste (KONTO-01), Ausgestaltung von `IKontoQuelle` (KONTO-05), RWI-Änderungen, Sperre/Löschung/Wohnortwechsel-Abläufe.

**Zuerst kurz nachstellen (Nebenbeobachtung aus MYS-02-02):** Beim Wiederholungslauf des Ortsimports war der zweite DE-Durchgang nach über 25 Minuten noch nicht beendet; die laufende Abfrage (Anti-Join auf `ort_quelle`) hing CPU-gebunden, während der Bericht für denselben Durchgang 352,5 s nennt. Verdacht: den temporären Tabellen (`tmp_dump` u. a.) fehlen vor den Anti-Join-Abfragen die Statistiken (`ANALYZE`). Kurz nachstellen; entweder die Zahl des Berichts belegen oder die Planwahl absichern (z. B. `ANALYZE` auf die temporären Tabellen). Nur bei belegter Not die Import-Logik ändern, sonst knapp vermerken.

**Schritte:**
1. **Schema:** `db/mys-schema.sql` um `konto`, `konto_bestaetigung`, `sitzung`, `rolle`, `konto_rolle`, `konto_extern` nach `datastructure.md` Teil 2 ergänzen — Spalten, Schlüssel und Eindeutigkeiten (u. a. `email_normalisiert` eindeutig nur für lokale Konten; `schluessel_hash` und `token_hash` eindeutig) sowie die Suchindizes aus § 19. Gegenprobe in beide Richtungen: keine Spalte in § 14–18 ohne Gegenstück, keine Spalte im SQL ohne Definition. Keine Migration beim Dienststart.
2. **Kernregeln (`Mys.Core`, ohne Datenbank):** E-Mail-Normalisierung (`email_normalisiert`), Passwort-Hashing über das etablierte ASP.NET-Core-Verfahren (nur `betriebsart = eigenstaendig`), Hash von Bestätigungs-Token und Sitzungsschlüssel (nie im Klartext), Statusregeln (`zustand`; `ortszugehoerigkeit_status` `unbestaetigt`/`bestaetigt`/`abgelehnt`), „Nachbar“ als Ableitung aus bestätigter Ortszugehörigkeit (keine gespeicherte Rolle).
3. **Datenzugriff (`Mys.Data`):** Konto anlegen (doppelte E-Mail abgewiesen; ohne `ort_id` kein Abschluss), Konto laden nach `email_normalisiert`, Sitzung anlegen / nach `schluessel_hash` laden / gezielt widerrufen / je Konto listen, Bestätigung anlegen und verbrauchen nach `token_hash` (ein neuer Token für denselben Zweck macht den alten ungültig), Rollen sowie `konto_extern` (keine automatische Zusammenführung über gleiche E-Mail). Bei `betriebsart = wirt` bleibt `passwort_hash` leer erlaubt.
4. **Tests und Gegenproben (eigene Prüfdatenbank):** doppelte E-Mail abgewiesen (M02); ohne Ortswahl kein Abschluss (M02); Schreiben erst nach bestätigter Ortszugehörigkeit (M03-Statusregel); Sitzung nach Widerruf ungültig, andere Sitzungen bleiben gültig (M04); alter Bestätigungs-Token nach Neuanlage ungültig; `wirt`-Konto ohne Passwort; keine Zusammenführung über gleiche E-Mail; E-Mail-Normalisierung (Groß-/Kleinschreibung, Diakritika).
5. **Nachweis:** `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) erfolgreich; Container danach stoppen; `docs/konto-teil1-protokoll.md` mit Datum, Schema-Gegenprobe Spalte für Spalte und Testergebnis, ohne Zugangsdaten.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
