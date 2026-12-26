# Auftrag an Zoo Code

Kennung: MYS-05-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 2: Beitrag indexieren (Indexkarte im RWI)

Rolle: Datenhaltung/Zugriff. WP-05 Teil 1 (`MYS-05-01`, Beitrag dauerhaft sichern) ist abgenommen. Jetzt Schritt 2 der Reihenfolge E29: **den gesicherten Beitrag indexieren** — die Indexkarte über den RWI-Schreibweg `PUT /api/v1/rwi` anlegen und den Zustand fortschreiben. **Noch kein** Veröffentlichen (`zustand = veroeffentlicht`, `veroeffentlicht_am`), **kein** SignalR, **kein** Abgleichlauf, **kein** `DELETE`/Widerruf, kein Endpunkt, keine Oberfläche, keine Tabellen `thema`, `hilfegesuch`, `termin`, `anlege_schutz`. Keine Migration beim Start (V1).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Core/Rwi/IRwiZugriff.cs` — Schreibweg ergänzen: eine Methode zum **Anlegen der Karte** (`KarteAnlegenAsync`) samt Datensatz (Adresse, Veröffentlichungszeitpunkt, Anker `lat`/`lon`) und Ergebnistyp mit den Fällen Erfolg (`201` neu / `200` ergänzt), Kollision (`409`), unbrauchbar (`400`) und Ausfall. `AufloesenAsync` unverändert lassen. Der Kern kennt kein Netz (V2).
- `src/Mys.Core/Permalink.cs` — **neu**. Adresse eines Beitrags aus der Heimatadresse bilden: `<Heimatadresse>/b/<beitrag_id>` (E-MYS-11); die Gültigkeit der Heimatadresse über `Heimatadresse.Pruefe` sicherstellen. Rein, ohne Datenbank und Netz.
- `src/Mys.Web/Rwi/HttpRwiZugriff.cs` — `KarteAnlegenAsync` umsetzen: `PUT api/v1/rwi` mit Rumpf `{ "url": …, "time": { "von": …, "bis": … }, "location": { "lat": …, "lon": … } }` (Unix-Sekunden; `bis = von`); Antwort `201`/`200` = Erfolg, `409` = Kollision, `400` = unbrauchbar, alles andere oder unlesbar = Ausfall. Die Kennung aus der `Location`-Kopfzeile (`/api/v1/rwi/{guid}`) auslesen; keine internen Angaben weiterreichen.
- `src/Mys.Data/BeitragRepository.cs` — Methode zum Fortschreiben der Indexierung (`veroeffentlichungs_status = indexiert`, `rwi_kennung`, `rwi_adresse`, `rwi_veroeffentlicht_am`, `zuletzt_geaendert_am`) und eine für `veroeffentlichungs_status = fehlgeschlagen`. Beide nur aus `nicht_indexiert`/`fehlgeschlagen`; bei `widerrufen`/`geloescht` keine Änderung (verspäteter Erfolg verworfen, § 32).
- `src/Mys.Data/BeitragAblaeufe.cs` — **neu**. Ablauf `IndexierenAsync(beitragId)`: Beitrag und Ort lesen, Permalink bilden, `IRwiZugriff.KarteAnlegenAsync` rufen, Ergebnis nach E-MYS-13 fortschreiben. `zustand` bleibt `unveroeffentlicht`.
- `src/Mys.Data/DependencyInjection.cs` — `BeitragAblaeufe` registrieren (wie die vorhandenen Abläufe).
- `tests/Mys.Tests/BeitragIndexierungTests.cs` — **neu**. Prüfläufe siehe Abnahme. Beim Schemaaufbau `beitrag` in die `DROP`-Liste aufnehmen, falls nötig.
- `docs/beitrag-teil2-protokoll.md` — **neu**. Rolle Datenhaltung/Zugriff: Beispiel und Gegenbeispiel je Antwortcode, Permalink-Gegenprobe, ausgeführte Prüfläufe mit Zahlen. Keine Zugangsdaten.

**Ausgeschlossen:** kein Veröffentlichen/Sichtbarschalten (`zustand = veroeffentlicht`), kein SignalR; kein Abgleichlauf/Wiederanlauf; kein `DELETE`/Widerruf; kein Endpunkt, keine Route, keine Oberfläche; keine Änderung an `db/mys-schema.sql`; keine Änderung an `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt.

**Fachliche Vorgabe (entschieden, `[ENT]`):**
- Permalink nach E-MYS-11: `<Heimatadresse>/b/<beitrag_id>`; in `beitrag.rwi_adresse` ablegen, unveränderlich.
- Karteninhalt nach E-MYS-12: nur `url`, `time` (`von = bis = veroeffentlicht_am` als Unix-Sekunden), `location` (`lat`/`lon` = `anker_lat`/`anker_lon` des Ortes). `typeId`, `relations` und `meta` **nicht** mitsenden.
- Zustandsfortschreibung nach E-MYS-13 (`201`/`200` → `indexiert`; `409`/`400` → `fehlgeschlagen`; Ausfall → unverändert `nicht_indexiert`).
- Der Schreibweg läuft ausschließlich über die Zugriffsnaht (V3/V4); der Browser spricht nie mit dem RWI.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 25, 26, 30–32; README § 3.5, § 5.4, § 9 (WP-05); `docs/01-mys-schnittstelle.md` (Kartenanlage) und `~/webprojects/rwi/docs/02-api-vertrag.md` (`PUT /api/v1/rwi`: `201`/`200`/`409`/`400`, nur `url` ist Pflicht).
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 78 Tests bleiben grün; neue Tests grün: `201`/`200` → `veroeffentlichungs_status = indexiert`, `rwi_kennung`/`rwi_adresse`/`rwi_veroeffentlicht_am` gesetzt, `zustand` weiter `unveroeffentlicht`; `409` und `400` → `fehlgeschlagen`; Ausfall → unverändert `nicht_indexiert`; der Permalink entspricht `<Heimatadresse>/b/<beitrag_id>` und der Rumpf trägt genau `url`/`time`/`location` (`von = bis`, kein `typeId`/`relations`/`meta`); ein verspäteter Erfolg bei `widerrufen`/`geloescht` wird verworfen. Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
