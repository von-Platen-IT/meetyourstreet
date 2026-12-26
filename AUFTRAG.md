# Auftrag an Zoo Code

Kennung: MYS-05-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 1: Beitrag dauerhaft sichern (Datenhaltung)

Rolle: Datenhaltung. WP-04 (RWI-Zugriff) ist mit `MYS-04-01` abgeschlossen. Jetzt folgt WP-05 aus `VORAB-PLAN.md` / README § 9 — in Teilen, beginnend mit dem ersten Schritt der Reihenfolge E29: **einen Beitrag zuerst dauerhaft in mys sichern** (Datenmodell, Kern-Regeln, Ablage). Noch **kein** RWI-Schreibweg (`PUT`/`DELETE`), keine Indexierung, kein Abgleichlauf, kein Endpunkt, keine Oberfläche; keine Tabellen `thema`, `hilfegesuch`, `termin`, `anlege_schutz`.

**Erlaubte Änderungen (nur diese Dateien):**
- `db/mys-schema.sql` — neue Tabelle `beitrag` gemäß `datastructure.md` § 26 (jede Spalte, Typ, Null, Schlüssel) samt der dort genannten Suchwege als Indizes bzw. Teilindizes: Pinnwand `(ort_id, zustand, veroeffentlicht_am, beitrag_id)`, Zeitachse `(ort_id, veroeffentlicht_am, beitrag_id)`, Art-Filter `(ort_id, art, veroeffentlicht_am, beitrag_id)`, Antworten `(elternbeitrag_id, erstellt_am, beitrag_id)`, Abgleich `(veroeffentlichungs_status, zuletzt_geaendert_am)`, Idempotenz `idempotenz_schluessel` (eindeutig nur für aktive Beiträge), `rwi_kennung` (eindeutig, soweit nicht leer). Gegenprobe in beide Richtungen gegen `datastructure.md` § 26, eine Zeile je Spalte.
- `src/Mys.Core/BeitragRegeln.cs` — **neu**. Zustandswerte (`entwurf`, `unveroeffentlicht`, `veroeffentlicht`, `widerrufen`, `geloescht`), `veroeffentlichungs_status` (`nicht_indexiert`, `indexiert`, `veroeffentlicht`, `fehlgeschlagen`), `widerruf_status` (`nicht_erforderlich`, `ausstehend`, `bestaetigt`, `fehlgeschlagen`), Textlänge 10–2.000 (M06), Übergangsregeln und Löschfolge aus `datastructure.md` § 30 (unerlaubter Übergang wird abgewiesen; bei `widerrufen`/`geloescht` werden `text` und `verfasser_konto_id` geleert, ZM5). Ohne Datenbank und ohne Oberfläche (V2).
- `src/Mys.Data/BeitragEintrag.cs` — **neu**. Felder wie `datastructure.md` § 26.
- `src/Mys.Data/BeitragRepository.cs` — **neu**. `SichernAsync` (dauerhaft anlegen) mit Idempotenz: derselbe `idempotenz_schluessel` mit demselben Konto und demselben Inhalt liefert denselben Beitrag (kein Duplikat); abweichender Inhalt ist ein Konflikt; derselbe Schlüssel bei einem anderen Konto liefert keinen fremden Beitrag. `LesenAsync` (je `beitrag_id`). `PinnwandAsync` als Keyset-Pagination über `(veroeffentlicht_am, beitrag_id)` absteigend, nur `zustand = veroeffentlicht` (kein Offset, keine Doppeleinträge, M05). `ZustandSetzenAsync` mit Prüfung über `BeitragRegeln` samt Löschfolge.
- `src/Mys.Data/DependencyInjection.cs` — das neue Repository registrieren (wie die vorhandenen Repositories).
- `tests/Mys.Tests/BeitragTests.cs` — **neu**. Prüfläufe siehe Abnahme. Beim Schemaaufbau die neue Tabelle in die `DROP`-Liste aufnehmen.
- `docs/beitrag-teil1-protokoll.md` — **neu**. Rolle Datenhaltung: beidseitige Schema-Gegenprobe, Beispiel und Gegenbeispiel je Schlüssel und Übergang, ausgeführte Prüfläufe mit Zahlen. Keine Zugangsdaten.

**Ausgeschlossen:** keine Indexierung und kein RWI-Aufruf (WP-05 spätere Teile); kein `PUT`/`DELETE`; kein Abgleichlauf; kein Endpunkt, keine Route, keine Oberfläche; keine Tabellen `thema`, `hilfegesuch`, `termin`, `anlege_schutz`; keine Änderung an `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt; keine Migration beim Start (V1).

**Fachliche Vorgabe:** Die Reihenfolge E29 (`[ENT]`, `datastructure.md` § 25) beginnt mit dem dauerhaften Sichern in mys; genau dieser Schritt wird umgesetzt. Indexierung und Veröffentlichung folgen in späteren Teilen, deshalb ist der Ausgangswert von `veroeffentlichungs_status` hier `nicht_indexiert` und `zustand` `unveroeffentlicht`. `art` bleibt Text (die genaue Liste ist E11/BEITRAG-03 `[OFF]`) — keine feste Aufzählung erfinden. Ein Thema je Beitrag (BEITRAG-06 `[VOR]`) gehört nicht in diesen Teil.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 25, 26, 30–32; README § 5.4 und § 9 (WP-05).
2. Zuerst einen gezielten fehlschlagenden Test zeigen (Tabelle/Typ fehlt), dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 68 Tests bleiben grün; neue Tests grün: doppelter `idempotenz_schluessel` mit gleichem Inhalt und Konto → derselbe Beitrag (kein Duplikat); abweichender Inhalt → Konflikt; derselbe Schlüssel bei einem anderen Konto → kein fremder Beitrag; `rwi_kennung` eindeutig, leer mehrfach erlaubt; Keyset-Pagination ohne Doppeleinträge; unerlaubter Zustandsübergang abgewiesen; bei `widerrufen` sind `text` und `verfasser_konto_id` geleert. Jede Spalte von `beitrag` steht in `datastructure.md` § 26 **und** in `db/mys-schema.sql` (Gegenprobe in beide Richtungen). Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
