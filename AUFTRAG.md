# Auftrag an Zoo Code

Kennung: MYS-05-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 3: Beitrag veröffentlichen (in mys sichtbar schalten)

Rolle: Datenhaltung/Zugriff. WP-05 Teil 1 (`MYS-05-01`, sichern) und Teil 2 (`MYS-05-02`, indexieren) sind abgenommen. Jetzt Schritt 3 der Reihenfolge E29: **den indexierten Beitrag in mys veröffentlichen** (sichtbar schalten). **Noch kein** SignalR-Hinweis (das ist WP-06a), **kein** Abgleichlauf, **kein** Widerruf/`DELETE`, kein Endpunkt, keine Route, keine Oberfläche, keine Tabelle. Keine Migration beim Start (V1).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Data/BeitragRepository.cs` — Veröffentlichen mit **vorgegebenem** Zeitpunkt ermöglichen (neue Methode oder Erweiterung von `ZustandSetzenAsync`; die Form ist frei, das Ergebnis nicht): setzt `zustand = veroeffentlicht`, `veroeffentlichungs_status = veroeffentlicht`, `veroeffentlicht_am = @VeroeffentlichtAm` und `zuletzt_geaendert_am`. Nur aus `entwurf`/`unveroeffentlicht` mit `veroeffentlichungs_status = indexiert`; ist der Beitrag bereits `veroeffentlicht`, bleibt er unverändert (idempotent). Bei `widerrufen`/`geloescht` keine Änderung.
- `src/Mys.Data/BeitragAblaeufe.cs` — Ablauf `VeroeffentlichenAsync(beitragId)`: Beitrag lesen; nur veröffentlichen, wenn `veroeffentlichungs_status = indexiert` und `zustand` in `{entwurf, unveroeffentlicht}`; dabei `veroeffentlicht_am = rwi_veroeffentlicht_am`, nur wenn dieser leer ist der aktuelle Zeitpunkt (E-MYS-14). Ist der Beitrag bereits `veroeffentlicht`, meldet der Ablauf Erfolg ohne Änderung. Ohne `indexiert` keine Veröffentlichung (keine Sichtbarkeit ohne Karte). `IndexierenAsync` unverändert lassen.
- `tests/Mys.Tests/BeitragVeroeffentlichungTests.cs` — **neu**. Prüfläufe siehe Abnahme. Beim Schemaaufbau `beitrag` in die `DROP`-Liste aufnehmen, falls nötig.
- `docs/beitrag-teil3-protokoll.md` — **neu**. Rolle Datenhaltung/Zugriff: Beispiel und Gegenbeispiel je Übergang, Nachweis der Sichtbarkeit vor/nach dem Veröffentlichen, ausgeführte Prüfläufe mit Zahlen. Keine Zugangsdaten.

**Ausgeschlossen:** kein SignalR-Hinweis; kein Abgleichlauf/Wiederanlauf; kein `DELETE`/Widerruf; kein Endpunkt, keine Route, keine Oberfläche; keine Änderung an `db/mys-schema.sql`; keine Änderung an `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt.

**Fachliche Vorgabe (entschieden, `[ENT]`):**
- Veröffentlichen setzt **mys** (ZM2): `zustand = veroeffentlicht` **und** `veroeffentlichungs_status = veroeffentlicht` (datastructure § 32). Die Unsichtbarkeit vorher gewährleistet mys, nicht der RWI.
- `veroeffentlicht_am = rwi_veroeffentlicht_am` (E-MYS-14) — derselbe Zeitpunkt wie `time.von`/`time.bis` der Karte, damit Pinnwand (§ 31) und Karte gleich ordnen.
- Nur nach `veroeffentlichungs_status = indexiert` veröffentlichen (§ 30, E29). Ein nicht indexierter oder fehlgeschlagener Beitrag bleibt unsichtbar.
- Der Ablauf läuft ausschließlich über die Zugriffsnaht und die Datenhaltung (V3/V4); der Browser spricht nie mit dem RWI.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 26, § 30–32; README § 3.5, § 9 (WP-05); `docs/beitrag-teil2-protokoll.md`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 92 Tests bleiben grün; neue Tests grün: nach `indexiert` setzt `VeroeffentlichenAsync` `zustand = veroeffentlicht`, `veroeffentlichungs_status = veroeffentlicht` und `veroeffentlicht_am = rwi_veroeffentlicht_am`; ein zweiter Aufruf ändert nichts und meldet Erfolg (idempotent); bei `veroeffentlichungs_status` in `nicht_indexiert`/`fehlgeschlagen` erfolgt keine Veröffentlichung; bei `widerrufen`/`geloescht` keine Änderung; fehlt `rwi_veroeffentlicht_am`, gilt der aktuelle Zeitpunkt; **Gegenprobe der Sichtbarkeit:** die Pinnwandabfrage des Ortes liefert den Beitrag vor dem Veröffentlichen nicht und danach genau einmal, davor und danach nach `veroeffentlicht_am` absteigend geordnet. Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
