# Auftrag an Zoo Code

Kennung: MYS-05B-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05b · Teil 1: Nachbarschaftshilfe und Zusagen — Kernregeln, Tabellen und Abläufe (M32, M34)

Rolle: Kern-Regeln, Datenhaltung/Zugriff. WP-05a (MYS-05A-01 bis -05) ist abgenommen; damit sind gemeinsamer Raum, Meldungen, Sperren, Moderation und der private Kontaktweg fertig. Jetzt beginnt **WP-05b** (Nachbarschaftshilfe und Zusagen, M32, M34) mit den Daten: den zwei Tabellen `hilfegesuch` und `zusage`, den Kernregeln und den Abläufen. **Kein** HTTP-Endpunkt, **keine** Route, **keine** Oberfläche, **kein** SignalR, **kein** RWI-Aufruf, **keine** Initiative und keine Terminwahl (folgen mit WP-05c). Die Tabellen `hilfegesuch` und `zusage` sind in `datastructure.md` § 28 bzw. § 41 bereits vollständig definiert; es entsteht keine weitere Tabelle.

**Vorab — Schritt 0:** Es entstehen genau zwei neue Tabellen. Prüfe mit `grep -rn "DROP TABLE" tests/`, dass die vorhandenen `DROP TABLE`-Listen in allen Testdateien stehen; ergänze sie je Datei um `hilfegesuch` und `zusage` mit `CASCADE` (Reihenfolge vor `beitrag`, `konto`).

**Erlaubte Änderungen (nur diese Dateien):**
- `db/mys-schema.sql` — die zwei Tabellen `hilfegesuch` und `zusage` nach `datastructure.md` § 28 und § 41 ergänzen: Spalten, fachliche Typen (`uuid`, `timestamptz`), Primärschlüssel, Eindeutigkeit (`hilfegesuch.beitrag_id`; aktive Zusage je `(beitrag_id, konto_id)`), Fremdverweise (`beitrag`, `konto`), sinnvolle Indizes für die offene Hilfe-Liste und die Zusageliste. Sonst keine Änderung am Schema.
- `src/Mys.Core/HilfeRegeln.cs` — **neu**, im Stil von `PrivatRegeln.cs`: Standskonstanten (`gesucht`, `hilfe_gefunden`, `erledigt`), Übergangsprüfung und eine reine Sichtbarkeitsregel (nur `gesucht` in der offenen Liste). Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Core/ZusageRegeln.cs` — **neu**, im Stil von `PrivatRegeln.cs`: Zustandskonstanten (`zugesagt`, `zurueckgezogen`) und die reine Regel, dass nur die Organisation (Verfasser des Beitrags) die Zusageliste liest. Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/HilfegesuchRepository.cs` — **neu**: Anlegen (je Beitrag höchstens eines), Lesen, offene Liste (`stand = 'gesucht'`), optimistisches Setzen des Standes (nur bei passendem Ausgangsstand).
- `src/Mys.Data/ZusageRepository.cs` — **neu**: Zusagen/Umschalten je `(beitrag_id, konto_id)` (keine zweite Zeile), Lesen, Liste je Beitrag.
- `src/Mys.Data/HilfeAblaeufe.cs` — **neu**: `HilfeAblaeufe` mit Eröffnen (nur aus einem eigenen, veröffentlichten Beitrag), Stand setzen (hilfe_gefunden), erledigen, wiedereröffnen und Rücknahme; Ergebnistypen frei.
- `src/Mys.Data/ZusageAblaeufe.cs` — **neu**: `ZusageAblaeufe` mit zusagen und zurücknehmen; Ergebnistypen frei.
- `tests/Mys.Tests/HilfeZusageTests.cs` — **neu**: echte Prüfdatenbank wie `PrivatTests.cs`, deckt die Prüfläufe der Abnahme ab.
- `tests/Mys.Tests/*.cs` (vorhanden) — nur die `DROP TABLE`-Listen nach Schritt 0; sonst unverändert.
- `docs/hilfe-teil1-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein HTTP-Endpunkt, keine Route, kein Sitzungsfilter; keine Oberfläche und keine Vorlage; keine Änderung an `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/entscheidungen.md`, `docs/01-mys-schnittstelle.md`; keine Änderung am RWI-Projekt; kein `IRwiZugriff`-Aufruf; keine Tabelle außer `hilfegesuch` und `zusage`; keine Initiative-, Terminwahl- oder Termintabellen; keine neue Löschfrist erfinden.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-29, E-MYS-30):**
- **Nachbarschaftshilfe (M34, § 28, § 30).** Ein Hilfegesuch hängt an genau einem eigenen Beitrag (`beitrag_id` eindeutig; `suchende_konto_id` = Verfasser des Beitrags). Es wird nur aus einem **eigenen**, veröffentlichten Beitrag eröffnet; ein zweiter Eröffnungsversuch zum selben Beitrag ist kein Fehler, sondern liefert dasselbe Hilfegesuch (idempotent über die Eindeutigkeit). Nur die suchende Person stellt den Stand um: `gesucht` → `hilfe_gefunden` → `erledigt`; Rücknahme `hilfe_gefunden` → `gesucht`; Wiederöffnen `erledigt` → `gesucht`. `geschlossen_am` wird bei `erledigt` gesetzt, `wiedereroeffnet_am` bei der Rückkehr von `erledigt` auf `gesucht`; `stand_geaendert_am` wird bei jeder Änderung gesetzt. **Nur `gesucht` erscheint in der offenen Liste.** „Ich helfe“ ist eine Kontaktanfrage nach M23 (bereits gebaut) und wird **nicht** im Hilfegesuch gespeichert; die helfende Person wird nicht öffentlich genannt.
- **Zusagen (M32, § 41).** Eine Zusage hängt an einem Beitrag. Je `(beitrag_id, konto_id)` gibt es **eine** Zeile; doppelte Betätigung erzeugt keine zweite Zusage. Rücknahme setzt `zustand = zurueckgezogen` und `zurueckgezogen_am`; erneutes Zusagen setzt dieselbe Zeile wieder auf `zugesagt` (kein zweites Duplikat). Nur die Organisation liest die Zusageliste; bis zur Initiative (WP-05c) ist das der **Verfasser des Beitrags** (`beitrag.verfasser_konto_id`). Eine Zusage öffnet weder Gruppe noch Privatgespräch und ist kein Gruppenbeitritt.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 28, § 30 (Hilfegesuch), § 41, § 45, § 48; README § 7.2 (M32, M34); `src/Mys.Core/PrivatRegeln.cs`, `src/Mys.Data/PrivatAblaeufe.cs` und `tests/Mys.Tests/PrivatTests.cs` als Stilvorbild; `docs/privat-teil1-protokoll.md` als Vorbild für das Protokoll.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 151 Tests bleiben grün; neue Tests grün:
- Hilfegesuch nur aus einem **eigenen**, veröffentlichten Beitrag; ein fremder Beitrag wird abgewiesen. Ein zweiter Eröffnungsversuch zum selben Beitrag erzeugt kein zweites Hilfegesuch.
- Nur die suchende Person ändert den Stand; ein Dritter wird abgewiesen. Die Übergänge `gesucht` → `hilfe_gefunden` → `erledigt`, die Rücknahme (`hilfe_gefunden` → `gesucht`) und das Wiederöffnen (`erledigt` → `gesucht`) setzen die richtigen Zeitpunkte.
- Offene Liste: nur `stand = 'gesucht'` erscheint; `hilfe_gefunden` und `erledigt` erscheinen nicht (Gegenprobe).
- Zusage: doppelte Betätigung erzeugt keine zweite Zusage; Rücknahme setzt `zustand = zurueckgezogen`; erneutes Zusagen reaktiviert dieselbe Zeile ohne Duplikat.
- Zusageliste: nur der Verfasser des Beitrags (Organisation) sieht sie; ein Dritter sieht sie nicht (Gegenprobe).
- Kein `IRwiZugriff`-Aufruf in diesem Paket; keine Tabelle außer `hilfegesuch` und `zusage`.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
