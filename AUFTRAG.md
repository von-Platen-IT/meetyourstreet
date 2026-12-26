# Auftrag an Zoo Code

Kennung: MYS-05-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 5: Abgleichlauf und Wiederanlauf (offene Veröffentlichungen und Widerrufe nachholen)

Rolle: Datenhaltung/Zugriff. WP-05 Teil 1–4 (`MYS-05-01` sichern, `MYS-05-02` indexieren, `MYS-05-03` veröffentlichen, `MYS-05-04` widerrufen) sind abgenommen. Jetzt der **Abgleichlauf**: offene Veröffentlichungen und ausstehende Widerrufe nachholen (datastructure.md § 32). **Noch kein** SignalR-Hinweis, **kein** Endpunkt, **keine** Route, **keine** Oberfläche, **keine** Tabelle, **keine** Migration beim Start, **kein** Hintergrunddienst/Timer, kein Takt (das folgt in einem späteren Paket).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Data/BeitragRepository.cs` — zwei lesende Abfragen ergänzen und alle vorhandenen Methoden unverändert lassen:
  - (a) offene Veröffentlichungen: `zustand IN ('unveroeffentlicht','veroeffentlicht')` **und** `veroeffentlichungs_status IN ('nicht_indexiert','indexiert','fehlgeschlagen')`, sortiert nach `zuletzt_geaendert_am` aufsteigend; liefert Beitragskennungen.
  - (b) ausstehende Widerrufe: `widerruf_status IN ('ausstehend','fehlgeschlagen')`, sortiert nach `zuletzt_geaendert_am` aufsteigend; liefert Beitragskennungen.
  - Beide mit einer Obergrenze je Lauf (Vorschlag 200, als Konstante).
- `src/Mys.Data/BeitragAbgleich.cs` — **neu**. Baustein `BeitragAbgleich` mit `AbgleichenAsync(CancellationToken)`:
  - Zuerst die Widerrufe nachholen, danach die Veröffentlichungen. Für jeden Widerruf `BeitragAblaeufe.WiderrufenAsync(beitragId)`; für jede offene Veröffentlichung `BeitragAblaeufe.IndexierenAsync(beitragId)` (bei `nicht_indexiert`/`fehlgeschlagen`) und, wenn danach `veroeffentlichungs_status = indexiert` gilt, `BeitragAblaeufe.VeroeffentlichenAsync(beitragId)`.
  - `BeitragAblaeufe` selbst **nicht** ändern; der Abgleich spricht ausschließlich über dessen vorhandene Methoden (V3/V4).
  - Ergebnis-Typ mit Zählwerten (z. B. `AbgleichErgebnis` mit `Widerrufen`, `Indexiert`, `Veroeffentlicht`, `Offen`) — Form frei, Zählwerte nicht.
  - Entwürfe, widerrufene und gelöschte Beiträge werden nie fortgesetzt; das gewährleisten die beiden Abfragen und die vorhandenen fortschreibenden Methoden (`zustand NOT IN ('widerrufen','geloescht')`).
- `tests/Mys.Tests/BeitragAbgleichTests.cs` — **neu**. Prüfläufe siehe Abnahme. Die Schnittstelle ist unverändert; ein Testdoppel (`RwiDoppel`) nur dann in den vorhandenen Testdateien ergänzen, wenn es zum Bauen nötig ist.
- `docs/beitrag-teil5-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Übergang, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein SignalR; kein Endpunkt, keine Route, keine Oberfläche; keine Änderung an `db/mys-schema.sql`; keine Änderung an `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt. Die RWI-Karte wird **widerrufen, nicht gelöscht**.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-17 und E-MYS-18):**
- Sichtbarkeit: mys zeigt nur Beiträge mit `zustand = veroeffentlicht` **und** `veroeffentlichungs_status = veroeffentlicht` (§ 32). Der Abgleich macht einen unveröffentlichten Beitrag nur über die bestehende Kette sichtbar.
- Veröffentlichungsmenge (E-MYS-17): nur `zustand = unveroeffentlicht`/`veroeffentlicht` mit offenem Status; `entwurf`, `widerrufen`, `geloescht` niemals. `veroeffentlichungs_status = fehlgeschlagen` wird erneut indexiert.
- Widerrufsmenge (E-MYS-18): `widerruf_status` in `ausstehend` **und** `fehlgeschlagen`, auch wenn `verfasser_konto_id` leer ist; maßgeblich sind `beitrag_id`, `rwi_kennung`, `widerruf_status`.
- Ein verspäteter Indexerfolg veröffentlicht nicht wieder (§ 32); die vorhandenen fortschreibenden Methoden lehnen `widerrufen`/`geloescht` bereits ab.
- Der Abgleich ist wiederholbar und erzeugt keine Duplikate.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 26, § 30–32; README § 3.5, § 9 (WP-05); `docs/beitrag-teil4-protokoll.md`; RWI-Vertrag `~/webprojects/rwi/docs/02-api-vertrag.md` (`PUT`/`DELETE`).
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene Tests getrennt).

**Abnahme:** Bisherige 109 Tests bleiben grün; neue Tests grün:
- `nicht_indexiert` + `unveroeffentlicht`: ein Lauf legt die Karte an (`PUT`) und veröffentlicht anschließend (Endzustand `zustand = veroeffentlicht`, `veroeffentlichungs_status = veroeffentlicht`, `veroeffentlicht_am` gesetzt).
- `indexiert` + `unveroeffentlicht`: nur veröffentlicht, **kein** `PUT`.
- `entwurf`: wird nicht fortgesetzt (kein Nahtaufruf, kein Zustandswechsel).
- `widerrufen`/`geloescht` mit offenem Veröffentlichungsstatus: nicht indexiert, **kein** `PUT`.
- Ausfall beim Indexieren: der Beitrag bleibt unverändert (`nicht_indexiert`); ein zweiter Lauf holt nach und veröffentlicht.
- Widerruf `ausstehend` (auch mit leerem `verfasser_konto_id`): `DELETE` und `widerruf_status = bestaetigt` + `rwi_widerrufen_am`.
- Wiederholung: ein zweiter Lauf veröffentlicht nicht erneut und widerruft nicht erneut (idempotent).
- Die Zählwerte des Ergebnisses stimmen (je Lauf erledigte und offene Beiträge).
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
