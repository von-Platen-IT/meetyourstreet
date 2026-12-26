# Auftrag an Zoo Code

Kennung: MYS-05-07
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 7: Beitrag beantworten (M08) — Ablauf und HTTP-Endpunkt

Rolle: Schnittstelle auf Basis von Datenhaltung und Ablauf. WP-05 Teil 1–6 sind abgenommen (sichern,
indexieren, veröffentlichen, widerrufen, Abgleichlauf, Aushang anlegen; `BeitragRepository`,
`BeitragAblaeufe`). Dieses Paket schließt den nächsten Vorgang des öffentlichen Kerns: das **Beantworten**
eines Aushangs. **Keine** Oberfläche (kein HTML, kein JavaScript), **kein** SignalR-Hinweis (folgt mit
WP-06a), **kein** Bearbeiten, **kein** Löschen/Widerruf-Endpunkt, **kein** Thema, **keine** Änderung am
RWI-Vertrag, **keine** Schemaänderung (`beitrag` und die Spalte `beitrag.elternbeitrag_id` bestehen seit
WP-05 Teil 1).

**Vorab — Schritt 0:** `docs/01-mys-schnittstelle.md` § 2, Zeile „Antworten“ (bestätigt, E-MYS-37), ist
maßgeblich (Basis `/api/mys/v1`); `README.md` M08 (Antwort hängt am Beitrag, erscheint in dessen Verlauf,
chronologisch, Antwort auf Antwort möglich); `datastructure.md` § 22 (Spalte `elternbeitrag_id`; Suchweg
„Antworten“ `beitrag(elternbeitrag_id, erstellt_am, beitrag_id)`). Es wird **kein** neuer Endpunkt und
kein neues Feld erfunden. Der Ablauf ruft die vorhandenen Bausteine in der Reihenfolge E29 auf:
`BeitragRepository.SichernAsync` → `BeitragAblaeufe.IndexierenAsync` → `BeitragAblaeufe.VeroeffentlichenAsync`.

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Data/BeitragAblaeufe.cs` — **erweitern** (sonst unverändert): eine Methode `AntwortenAsync(...)`
  (Name frei), die
  1. den Elternteil lädt (`BeitragRepository.LesenAsync`); unbekannt **oder** nicht
     `zustand = veroeffentlicht` → eigener Fehlerwert „nicht gefunden“,
  2. Text (`BeitragRegeln.IstTextGueltig`, 10–2.000) und `idempotenz_schluessel` (Pflicht) prüft,
  3. einen `BeitragEintrag` baut (`zustand = unveroeffentlicht`,
     `veroeffentlichungs_status = nicht_indexiert`, `verfasser_konto_id` = antwortendes Konto,
     `ort_id` = **Ort des Elternteils**, `art` = **Art des Elternteils**, `text`,
     `elternbeitrag_id` = Kennung des Elternteils, `erstellt_am`, `idempotenz_schluessel`) und
     `SichernAsync` aufruft (Idempotenz/Konflikt liegen dort),
  4. `IndexierenAsync` und bei Erfolg `VeroeffentlichenAsync` aufruft,
  5. ein Ergebnis mit `beitrag_id`, Kennzeichen „neu/wiederholt“, „veroeffentlicht/gesichert“ und
     Fehlerart (Eingabe, Konflikt, Ausfall, NichtGefunden) liefert (dieselbe Ergebnisform wie
     `BeitragAnlegenErgebnis`, um einen Fehlerwert `NichtGefunden` erweitert — oder eine eigene,
     gleichwertige Form mit denselben Angaben).
- `src/Mys.Web/BeitragEndpunkte.cs` — **erweitern** (die vorhandene `POST /beitraege`-Route bleibt
  unverändert): **ein** weiterer Endpunkt
  - `POST /api/mys/v1/beitraege/{beitragId:guid}/antworten` — **Aushang beantworten**. Aufrufer: Nachbar.
    Recht: Konto mit bestätigter Ortszugehörigkeit (`KontoRegeln.DarfSchreiben`, sonst `403`). Eingabe
    (JSON): `text` (Pflicht), `idempotenz_schluessel` (Pflicht) — **kein** Art-Feld, **kein** Ortsfeld.
    Erfolg: `201` neu / `200` schon vorhanden (gleicher Schlüssel + gleicher Inhalt → dieselbe
    `beitrag_id`, keine zweite Zeile); Body `{ beitrag_id, elternbeitrag_id, zustand, veroeffentlicht_am }`.
    Fehler: `400` (Text/Schlüssel fehlt oder ungültig), `401` (keine Sitzung), `403` (nicht bestätigt),
    `404` (Elternteil unbekannt **oder** nicht veröffentlicht), `409` (gleicher Schlüssel, anderer
    Inhalt), `503` (RWI-Ausfall: lokal gesichert, `zustand = unveroeffentlicht`, Body trägt die
    `beitrag_id`). **Kein** SignalR-Aufruf.
- `tests/Mys.Tests/BeitragAntwortTests.cs` — **neu**, echte Prüfdatenbank und
  `WebApplicationFactory<Program>` wie `BeitragEndpunktTests.cs`; die RWI-Naht über das Test-Doppel
  (`IRwiZugriff` im Testwirt, Vorlage `RwiDoppel` aus `BeitragVeroeffentlichungTests.cs`). Beispiel
  und Gegenbeispiel je Fall.
- `docs/beitrag-teil7-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen,
  keine Zugangsdaten.

**Ausgeschlossen:** keine Oberfläche, kein SignalR, kein `IRwiZugriff`-Vertragswechsel, keine Änderung an
`src/Mys.Api/Program.cs` (Registrierung nur über `DependencyInjection`), `src/Mys.Core`,
`db/mys-schema.sql`, `README.md`, `datastructure.md`, `uistructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` und `docs/01-mys-schnittstelle.md` (von Hermes gepflegt); keine Änderung an
`src/Mys.Web/DependencyInjection.cs` (die Route hängt an der bereits gemappten `BeitragEndpunkte`-Gruppe);
kein Bearbeiten-/Löschen-/Widerruf-/Thema-Endpunkt; keine Terminwahl, kein Kalender; kein „Ergebnis
veröffentlichen“ (M37, eigenes Paket); keine Löschfristen erfinden (INITIATIVE-01 bleibt `[OFF]`).
`tests/Mys.Tests/*.cs` bleiben bis auf die neue Datei unverändert.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-37):**
- Eine Antwort ist ein eigener Beitrag mit `elternbeitrag_id`; Eingabe sind nur `text` und
  `idempotenz_schluessel`. Die Antwort **erbt die Art des Elternteils** (die Art-Liste ist offen, E11;
  § 2 nennt kein Art-Feld).
- Der **Ort** der Antwort ist der Ort des Elternteils (kein freies Ortsfeld). Der Elternteil muss
  **veröffentlicht** sein; unbekannt oder nicht veröffentlicht → `404` (kein Vorabhinweis auf
  Unveröffentlichtes).
- Die Idempotenz sitzt in `BeitragRepository.SichernAsync` (gleicher Schlüssel + gleicher Inhalt,
  einschließlich `elternbeitrag_id`, → dieselbe Zeile; abweichender Inhalt → `409`).
- **Kein SignalR-Hinweis**: der Hinweis nach erfolgreicher Veröffentlichung (E29) folgt mit WP-06a.
- Bei RWI-Ausfall `503` **mit** gesicherter `beitrag_id`; der Abgleichlauf (E-MYS-17) holt die
  Veröffentlichung nach. Eine unsichtbare Veröffentlichung gilt nicht als Erfolg.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `docs/01-mys-schnittstelle.md` § 2 (nur die Zeile „Antworten“);
   `README.md` M08; `datastructure.md` § 22 (Spalte `elternbeitrag_id`, Suchweg „Antworten“);
   `src/Mys.Data/BeitragAblaeufe.cs`; `src/Mys.Data/BeitragRepository.cs`; `src/Mys.Data/BeitragEintrag.cs`;
   `src/Mys.Core/BeitragRegeln.cs`; `src/Mys.Web/BeitragEndpunkte.cs`; `src/Mys.Web/Sitzung.cs`;
   `tests/Mys.Tests/BeitragEndpunktTests.cs`; `tests/Mys.Tests/BeitragVeroeffentlichungTests.cs`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
   (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 195 Tests bleiben grün; neue Tests grün:
- Antworten: bestätigtes Konto, Elternteil veröffentlicht, Text ≥ 10, Schlüssel gesetzt → `201` mit
  `beitrag_id`; `elternbeitrag_id` gesetzt; `art` und `ort_id` gleich dem Elternteil; `zustand =
  veroeffentlicht`; genau eine zweite Beitragszeile; über die Naht genau eine Indexkarte.
- Text 9 oder 2.001 Zeichen → `400`; Schlüssel fehlt → `400`.
- Ohne bestätigte Ortszugehörigkeit → `403`; ohne Sitzung → `401`.
- Unbekannter Elternteil → `404`; Elternteil `unveroeffentlicht` → `404` (keine neue Zeile).
- Gleicher Schlüssel + gleicher Inhalt → `200` mit derselben `beitrag_id`, keine zweite Zeile.
- Gleicher Schlüssel + anderer Inhalt → `409`.
- Antwort auf eine Antwort (Elternteil ist selbst eine veröffentlichte Antwort) → `201`.
- RWI-Ausfall (Doppel wirft bzw. antwortet mit Serverfehler) → `503`; der Beitrag bleibt
  `unveroeffentlicht`/`nicht_indexiert` (lokal gesichert).
- Kein SignalR-Aufruf; `src/Mys.Core`, `db/mys-schema.sql`, `README.md`, `datastructure.md`,
  `uistructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` und `docs/01-mys-schnittstelle.md`
  unverändert.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
