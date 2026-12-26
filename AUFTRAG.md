# Auftrag an Zoo Code

Kennung: MYS-05-06
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 6: Aushang anlegen (M06) — Ablauf und HTTP-Endpunkt

Rolle: Schnittstelle auf Basis von Datenhaltung und Ablauf. WP-05 Teil 1–5 sind abgenommen (Beitrag
dauerhaft sichern, indexieren, veröffentlichen, widerrufen, Abgleichlauf; `BeitragRepository`,
`BeitragAblaeufe`). Dieses Paket schließt die **Lücke im öffentlichen Kern**: den fehlenden Anlegevorgang
für einen Aushang. **Keine** Oberfläche (kein HTML, kein JavaScript), **kein** SignalR-Hinweis (folgt mit
WP-06a), **keine** Bearbeitung, **keine** Löschung/Widerruf, **kein** Antwort-Endpunkt, **kein** Thema,
**keine** Änderung am RWI-Vertrag, **keine** Schemaänderung (`beitrag` besteht aus WP-05 Teil 1).

**Vorab — Schritt 0:** `docs/01-mys-schnittstelle.md` § 2, Zeile „Anlegen (Aushang)“, ist maßgeblich
(Basis `/api/mys/v1`); `README.md` M06 (Text 10–2.000, Art Pflicht, Ort = Anker, Wiederholungen ohne
Duplikate, Reihenfolge E29). Es wird **kein** neuer Endpunkt und kein neues Feld erfunden. Der Ablauf ruft
die vorhandenen Bausteine in der Reihenfolge E29 auf: `BeitragRepository.SichernAsync` →
`BeitragAblaeufe.IndexierenAsync` → `BeitragAblaeufe.VeroeffentlichenAsync`.

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Data/BeitragAblaeufe.cs` — **erweitern** (sonst unverändert): eine Methode `AnlegenAsync(...)`
  (Name frei), die
  1. Text (`BeitragRegeln.IstTextGueltig`, 10–2.000) und Art (nicht leer) prüft,
  2. einen `BeitragEintrag` baut (`zustand = unveroeffentlicht`,
     `veroeffentlichungs_status = nicht_indexiert`, `verfasser_konto_id`, `ort_id`, `art`, `text`,
     `erstellt_am`, `idempotenz_schluessel`) und `SichernAsync` aufruft (Idempotenz/Konflikt liegen dort),
  3. `IndexierenAsync` und bei Erfolg `VeroeffentlichenAsync` aufruft,
  4. ein Ergebnis mit `beitrag_id`, Kennzeichen „neu/wiederholt“, „veroeffentlicht/gesichert“ und
     Fehlerart (Eingabe, Konflikt, Ausfall) liefert.
- `src/Mys.Web/BeitragEndpunkte.cs` — **neu**, im Stil von `HilfeEndpunkte.cs`/`InitiativeEndpunkte.cs`
  (`MapGroup("/api/mys/v1")`, Antwort-Header `Cache-Control: no-store`, `SitzungFilter`,
  `SitzungKontextAus(http)`, `ProblemHelfer.Fehler`). **Ein** Endpunkt:
  - `POST /api/mys/v1/beitraege` — **Aushang anlegen**. Aufrufer: Nachbar. Recht: Konto mit bestätigter
    Ortszugehörigkeit (`KontoRegeln.DarfSchreiben`, sonst `403`). Eingabe (JSON): `text` (Pflicht),
    `art` (Pflicht), `idempotenz_schluessel` (Pflicht). Der **Ort** ist die bestätigte Ortszugehörigkeit
    des Kontos — **kein** Ortsfeld in der Eingabe. Erfolg: `201` neu / `200` schon vorhanden (gleicher
    Schlüssel + gleicher Inhalt → dieselbe `beitrag_id`, keine zweite Zeile); Body
    `{ beitrag_id, zustand, veroeffentlicht_am }`. Fehler: `400` (Text/Art/Schlüssel fehlt oder
    ungültig), `401` (keine Sitzung), `403` (nicht bestätigt), `409` (gleicher Schlüssel, anderer
    Inhalt), `503` (RWI-Ausfall: lokal gesichert, `zustand = unveroeffentlicht`, Body trägt die
    `beitrag_id`). **Kein** SignalR-Aufruf.
- `src/Mys.Web/DependencyInjection.cs` — **eine Zeile**: in `MapMysApi` nach `InitiativeEndpunkte.Map(endpoints);`
  die Zeile `BeitragEndpunkte.Map(endpoints);` ergänzen (sonst unverändert).
- `tests/Mys.Tests/BeitragEndpunktTests.cs` — **neu**, echte Prüfdatenbank und
  `WebApplicationFactory<Program>` wie `HilfeEndpunktTests.cs`/`InitiativeEndpunktTests.cs`; die RWI-Naht
  über ein Test-Doppel bereitstellen (`IRwiZugriff` im Testwirt registrieren, Vorlage `RwiDoppel` aus
  `BeitragVeroeffentlichungTests.cs`). Beispiel und Gegenbeispiel je Fall.
- `docs/beitrag-teil6-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen,
  keine Zugangsdaten.

**Ausgeschlossen:** keine Oberfläche, kein SignalR, kein `IRwiZugriff`-Vertragswechsel, keine Änderung an
`src/Mys.Api/Program.cs` (Registrierung nur über `DependencyInjection`), `src/Mys.Core`,
`db/mys-schema.sql`, `README.md`, `datastructure.md`, `uistructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` und `docs/01-mys-schnittstelle.md` (von Hermes gepflegt); kein
Bearbeiten-/Löschen-/Antwort-/Thema-Endpunkt; keine Terminwahl, kein Kalender; kein „Ergebnis
veröffentlichen“ (M37, eigenes Paket); keine Löschfristen erfinden (INITIATIVE-01 bleibt `[OFF]`).
`tests/Mys.Tests/*.cs` bleiben bis auf die neue Datei unverändert.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-36):**
- Der Ort ist die bestätigte Ortszugehörigkeit des Kontos; ein freies Ortsfeld wäre ein Umweg um die
  Prüfung (V4).
- `idempotenz_schluessel` ist **Pflicht**; die Idempotenz sitzt in `BeitragRepository.SichernAsync`
  (gleicher Schlüssel + gleicher Inhalt → dieselbe Zeile; abweichender Inhalt → `409`).
- **Kein Thema** in diesem Paket: die Tabelle `thema` besteht noch nicht (Beitrag Teil 1 `[OFF]`).
- **Kein SignalR-Hinweis**: der Hinweis nach erfolgreicher Veröffentlichung (E29) folgt mit WP-06a.
- Bei RWI-Ausfall `503` **mit** gesicherter `beitrag_id`; der Abgleichlauf (E-MYS-17) holt die
  Veröffentlichung nach. Eine unsichtbare Veröffentlichung gilt nicht als Erfolg.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `docs/01-mys-schnittstelle.md` § 2 (nur die Zeile „Anlegen
   (Aushang)“); `README.md` M06; `src/Mys.Data/BeitragAblaeufe.cs`; `src/Mys.Data/BeitragRepository.cs`;
   `src/Mys.Data/BeitragEintrag.cs`; `src/Mys.Core/BeitragRegeln.cs`; `src/Mys.Web/HilfeEndpunkte.cs`;
   `src/Mys.Web/InitiativeEndpunkte.cs`; `src/Mys.Web/Sitzung.cs`; `tests/Mys.Tests/BeitragVeroeffentlichungTests.cs`;
   `tests/Mys.Tests/HilfeEndpunktTests.cs`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
   (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 187 Tests bleiben grün; neue Tests grün:
- Anlegen: bestätigtes Konto, Text ≥ 10, Art gesetzt, Schlüssel gesetzt → `201` mit `beitrag_id`;
  genau eine Beitragszeile, `zustand = veroeffentlicht`, und über die Naht genau eine Indexkarte.
- Text 9 oder 2.001 Zeichen → `400`; Art leer → `400`; Schlüssel fehlt → `400`.
- Ohne bestätigte Ortszugehörigkeit → `403`; ohne Sitzung → `401`.
- Gleicher Schlüssel + gleicher Inhalt → `200` mit derselben `beitrag_id`, keine zweite Zeile.
- Gleicher Schlüssel + anderer Inhalt → `409`.
- RWI-Ausfall (Doppel wirft bzw. antwortet mit Serverfehler) → `503`; der Beitrag bleibt
  `unveroeffentlicht`/`nicht_indexiert` (lokal gesichert).
- Kein SignalR-Aufruf; `src/Mys.Core`, `db/mys-schema.sql`, `README.md`, `datastructure.md`,
  `uistructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` und `docs/01-mys-schnittstelle.md`
  unverändert.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
