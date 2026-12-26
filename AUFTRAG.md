# Auftrag an Zoo Code

Kennung: MYS-05-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 4: Veröffentlichung widerrufen (RWI-Karte widerrufen)

Rolle: Datenhaltung/Zugriff. WP-05 Teil 1–3 (`MYS-05-01` sichern, `MYS-05-02` indexieren, `MYS-05-03` veröffentlichen) sind abgenommen. Jetzt der **Widerruf**: eine bereits indexierte Karte wieder aus dem RWI nehmen (`DELETE /api/v1/rwi/{guid}`, Vertrag: „Widerrufen, nicht löschen“ — `204`/`404`) und den Widerruf in mys bestätigen. **Noch kein** Abgleichlauf/Wiederanlauf (das ist WP-05 Teil 5), **kein** SignalR-Hinweis, kein Endpunkt, keine Route, keine Oberfläche, keine Tabelle, keine Migration beim Start (V1).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Core/Rwi/IRwiZugriff.cs` — Zugriffsnaht um den Widerruf erweitern: neue Methode `KarteWiderrufenAsync(string kennung, CancellationToken)` und ein Ergebnis-Typ (z. B. `RwiWiderruf` mit `Bestaetigt`, `Unbrauchbar`, `Ausfall`). Die Form ist frei, das Ergebnis nicht: `204` → bestätigt; `404` → bestätigt (keine Karte mehr vorhanden); `400` oder unlesbare Antwort → unbrauchbar; kein Netz/Zeitüberschreitung → Ausfall.
- `src/Mys.Web/Rwi/HttpRwiZugriff.cs` — HTTP-Umsetzung `DELETE /api/v1/rwi/{kennung}` (Kennung als Pfadanteil, URL-kodiert); Statuscodes wie oben auswerten.
- `src/Mys.Data/BeitragRepository.cs` — Methode, die das Widerrufsergebnis festschreibt: bei bestätigtem Widerruf `widerruf_status = bestaetigt` und `rwi_widerrufen_am = @Jetzt`; bei unbrauchbar `widerruf_status = fehlgeschlagen`; bei Ausfall keine Änderung (`ausstehend` bleibt, nachholbar). `zuletzt_geaendert_am` mitschreiben.
- `src/Mys.Data/BeitragAblaeufe.cs` — Ablauf `WiderrufenAsync(beitragId)`: Beitrag lesen; ist `widerruf_status = bestaetigt`, Erfolg ohne Änderung (idempotent, Naht **nicht** erneut aufrufen); hat der Beitrag keine `rwi_kennung` (nie indexiert), `widerruf_status = nicht_erforderlich` setzen (nichts zu widerrufen) und Erfolg melden; sonst `KarteWiderrufenAsync(rwi_kennung)` aufrufen und das Ergebnis fortschreiben. `IndexierenAsync` und `VeroeffentlichenAsync` unverändert lassen.
- `tests/Mys.Tests/BeitragIndexierungTests.cs` — **nur** das vorhandene Test-Doppel `RwiDoppel` um die neue Schnittstellenmethode ergänzen, damit es weiter baut.
- `tests/Mys.Tests/BeitragVeroeffentlichungTests.cs` — **nur** das vorhandene Test-Doppel `RwiDoppel` um die neue Schnittstellenmethode ergänzen.
- `tests/Mys.Tests/BeitragWiderrufTests.cs` — **neu**. Prüfläufe siehe Abnahme.
- `docs/beitrag-teil4-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Übergang, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein Abgleichlauf/Wiederanlauf; kein SignalR-Hinweis; kein `PUT`; kein Endpunkt, keine Route, keine Oberfläche; keine Änderung an `db/mys-schema.sql`; keine Änderung an `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt. Die RWI-Karte wird **widerrufen, nicht gelöscht**.

**Fachliche Vorgabe (entschieden, `[ENT]`):**
- Die lokale Ausblendung und die Entfernung von Text und Verfasserzuordnung erledigt bereits `ZustandSetzenAsync` (§ 30 Schritt 5/6). Dieser Teil holt den RWI-Widerruf nach und bestätigt ihn (`widerruf_status`).
- Ergebnisdeutung (E-MYS-16): `204` (widerrufen) und `404` (keine Karte vorhanden) → `bestaetigt` + `rwi_widerrufen_am`; Ausfall → `ausstehend` bleibt (nachholbar); `400`/unlesbar → `fehlgeschlagen`.
- Ohne `rwi_kennung` gibt es nichts zu widerrufen → `nicht_erforderlich` (kein Netzaufruf).
- Der Ablauf spricht ausschließlich über die Zugriffsnaht (V3/V4); der Browser spricht nie mit dem RWI.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 26, § 30–32; README § 3.5, § 9 (WP-05); `docs/beitrag-teil3-protokoll.md`; RWI-Vertrag `~/webprojects/rwi/docs/02-api-vertrag.md`, Abschnitt `DELETE /api/v1/rwi/{guid}` (`204`/`404`).
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 99 Tests bleiben grün; neue Tests grün: `WiderrufenAsync` ruft bei vorhandener `rwi_kennung` die Zugriffsnaht auf und setzt bei Erfolg (`204`) `widerruf_status = bestaetigt` und `rwi_widerrufen_am`; bei `404` ebenfalls `bestaetigt`; bei Ausfall bleibt `ausstehend` (unverändert); ohne `rwi_kennung` wird `nicht_erforderlich` gesetzt und die Zugriffsnaht **nicht** aufgerufen; ein zweiter Aufruf nach bestätigtem Widerruf ändert nichts und ruft die Zugriffsnaht nicht erneut auf (idempotent). Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
