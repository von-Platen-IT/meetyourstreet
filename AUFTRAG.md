# Auftrag an Zoo Code

Kennung: MYS-05-10
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05 · Teil 10: Eigenen Beitrag bearbeiten (Text) — `PATCH /api/mys/v1/beitraege/{beitrag_id}`

Rolle: Datenhaltung/Endpunkt (Web). WP-05 Teil 1–9 sind abgenommen (sichern, indexieren, veröffentlichen,
widerrufen, Abgleichlauf, Aushang anlegen, Antworten, Löschfolge in der Datenhaltung, Lösch-Endpunkt).
Dieses Paket schließt die **Bearbeitung eines eigenen Beitrags** nach außen ab: den HTTP-Endpunkt
`PATCH /api/mys/v1/beitraege/{beitrag_id}` (ändert **nur den Text**, meldet `200`, nur der Verfasser;
gleicher Text ist idempotent; Fehler `400`, `401`, `403`, `404`). **Keine** Schemaänderung (das Feld
`bearbeitet_am` besteht bereits), **keine** Änderung am RWI-Vertrag, **kein** RWI-Aufruf (die Indexkarte
trägt keinen Text), keine Oberfläche, kein SignalR, keine Migration beim Start.

**Vorab — Schritt 0:** `docs/01-mys-schnittstelle.md` § 2, Zeile „Bearbeiten“ (bestätigt, E-MYS-40):
`PATCH /api/mys/v1/beitraege/{beitrag_id}`, Aufrufer **Verfasser**, Recht **nur eigener Beitrag**,
Eingabe **Text**, Erfolg **`200`**, `bearbeitet_am` gesetzt, `beitrag_id` und `rwi_kennung` bleiben,
„gleicher Inhalt → dasselbe Ergebnis“; `datastructure.md` § 26 (`bearbeitet_am`, `zuletzt_geaendert_am`)
und § 30 Nr. 4 (`bearbeitet`: bleibt `veroeffentlicht`); `abbildung-rwi.md` § 2 („Bewusst nicht im RWI:
Text“) und § 3.1; `docs/entscheidungen.md` **E-MYS-40**. Bestehende Bausteine bleiben unverändert:
`BeitragRepository.LesenAsync`, `BeitragRegeln.IstTextGueltig`, `SitzungFilter`, `ProblemHelfer.Fehler`,
`FuehreAus`, `SitzungKontextAus`, `BeitragAblaeufe.LoeschenAsync`. Es wird **kein** zweiter
Bearbeitungsweg, kein neues Feld und kein RWI-Aufruf erfunden.

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Data/BeitragRepository.cs` — **erweitern** (sonst unverändert): neue Methode
  `public async Task<bool> BearbeitenAsync(Guid beitragId, Guid verfasserKontoId, string text, DateTimeOffset jetzt)`
  — ein `UPDATE beitrag SET text = @text, bearbeitet_am = @jetzt, zuletzt_geaendert_am = @jetzt
  WHERE beitrag_id = @id AND verfasser_konto_id = @verfasser AND zustand NOT IN ('widerrufen','geloescht')`;
  Rückgabe `true`, wenn eine Zeile geändert wurde. Bestehende Methoden bleiben unverändert.
- `src/Mys.Data/BeitragAblaeufe.cs` — **erweitern** (sonst unverändert): neuer Ablauf
  `public async Task<BeitragBearbeitenErgebnis> BearbeitenAsync(Guid beitragId, Guid verfasserKontoId, string? text, CancellationToken cancellationToken = default)`
  mit dem Ergebnis `BeitragBearbeitenErgebnis(bool Geaendert, string? Zustand, DateTimeOffset? BearbeitetAm, BeitragAnlegenFehler Fehler)`
  (die vorhandene Fehleraufzählung `BeitragAnlegenFehler` wird wiederverwendet):
  - `beitragId == Guid.Empty || verfasserKontoId == Guid.Empty` → `Eingabe`.
  - `!BeitragRegeln.IstTextGueltig(text)` → `Eingabe`.
  - `LesenAsync(beitragId)` → `null` → `NichtGefunden`.
  - `zustand` ist `widerrufen` oder `geloescht` → `NichtGefunden` (Text und Verfasserzuordnung sind dort
    bereits entfernt, ZM5).
  - `VerfasserKontoId != verfasserKontoId` → `NichtErlaubt`.
  - Text **unverändert** (gleich dem gespeicherten) → `Keiner`, **ohne** Schreiben; `BearbeitetAm` bleibt
    der gespeicherte Wert („gleicher Inhalt → dasselbe Ergebnis“).
  - sonst `BeitragRepository.BearbeitenAsync(...)` mit `jetzt = DateTimeOffset.UtcNow`; `true` → `Keiner`
    (`BearbeitetAm = jetzt`), `false` → `NichtGefunden`.
- `src/Mys.Web/BeitragEndpunkte.cs` — **erweitern** (sonst unverändert): in `Map` zusätzlich
  `gruppe.MapPatch("/beitraege/{beitragId:guid}", BearbeitenAsync).AddEndpointFilter<SitzungFilter>();`,
  die Records `BeitragBearbeitenAnfrage(text)` und `BeitragBearbeitenAntwort(beitrag_id, zustand, bearbeitet_am)`
  und der Handler `BearbeitenAsync(Guid beitragId, BeitragBearbeitenAnfrage? anfrage, HttpContext http,
  BeitragAblaeufe ablaeufe, CancellationToken cancellationToken)` innerhalb `FuehreAus`:
  - Sitzung lesen (`SitzungKontextAus`); **keine** Prüfung von `KontoRegeln.DarfSchreiben`
    (E-MYS-40: der Verfasser darf seinen Text berichtigen, auch wenn die Ortszugehörigkeit entzogen wurde).
  - `BeitragAblaeufe.BearbeitenAsync(beitragId, kontext.Konto.KontoId, anfrage?.Text, cancellationToken)`.
  - `Fehler == BeitragAnlegenFehler.Keiner` → `Results.Ok(new BeitragBearbeitenAntwort(beitragId,
    ergebnis.Zustand, ergebnis.BearbeitetAm))` (`200`).
  - `BeitragAnlegenFehler.NichtErlaubt` → `ProblemHelfer.Fehler(http, 403, "nicht_erlaubt",
    "Nicht erlaubt", "Nur der Verfasser darf seinen Beitrag bearbeiten.")`;
    `BeitragAnlegenFehler.NichtGefunden` → `404` (`"nicht_gefunden"`, `"Nicht gefunden"`);
    `BeitragAnlegenFehler.Eingabe` → `400` (`"eingabe"`, `"Ungueltige Eingabe"`).
  - **Kein RWI-Aufruf** in diesem Handler.
- `tests/Mys.Tests/BeitragBearbeitenEndpunktTests.cs` — **neu**, echter Prüfdatenbank-Lauf mit
  `WebApplicationFactory<Program>` wie `BeitragLoeschenEndpunktTests.cs` (Konto anlegen, Sitzung setzen,
  Ort bestätigen); die RWI-Naht über ein Test-Doppel (`IRwiZugriff`), das **zählt**, dass die Bearbeitung
  **keinen** RWI-Aufruf auslöst. Vorlage `BeitragLoeschenEndpunktTests.cs` nur lesen.
- `docs/beitrag-teil10-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen,
  Fundstellen (Datei, Methode), keine Zugangsdaten.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Erfolg | eigener veröffentlichter Beitrag, PATCH neuer Text → `200`; `text` geändert, `bearbeitet_am` und `zuletzt_geaendert_am` gesetzt, `zustand = veroeffentlicht`, `beitrag_id`/`rwi_kennung`/`rwi_adresse` unverändert | fremder Beitrag → `403`, Text unverändert |
| Wiederholung | zweiter PATCH mit **gleichem** Text → `200`, `bearbeitet_am` **unverändert** | PATCH mit **anderem** Text → `bearbeitet_am` neu |
| Kein RWI-Aufruf | Bearbeitung → `200`, das Test-Doppel zählt **0** Kartenanlagen und **0** Widerrufe | Anlegen des Beitrags → Kartenanlage genau 1 |
| Eingabe | leerer oder zu kurzer Text (9 Zeichen) → `400` | gültiger Text (10–2.000 Zeichen) → `200` |
| Unbekannt/widerrufen | zufällige Kennung → `404`; eigener **widerrufener** Beitrag → `404` | eigener veröffentlichter Beitrag → `200` |
| Ohne Sitzung | kein Sitzungsnachweis → `401` | mit Sitzung → kein `401` |
| Kein Ort nötig | Konto mit entzogener Ortszugehörigkeit (`abgelehnt`) bearbeitet eigenen Beitrag → `200` | Anlegen im selben Zustand → `403` (`DarfSchreiben`) |

**Ausgeschlossen:** keine Änderung an `db/mys-schema.sql` (kein neues Feld), `src/Mys.Core` (nur lesen),
`src/Mys.Api`, `README.md`, `datastructure.md`, `uistructure.md`, `abbildung-rwi.md`,
`docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`, `docs/beitrag-teil1..9-protokoll.md` (die alten);
kein Bearbeiten des Themas (die Tabelle `thema` besteht noch nicht, E-MYS-36), keine Änderung der Art,
kein RWI-Aufruf, kein SignalR, kein Hintergrunddienst/Timer, keine Migration beim Start, keine Änderung am
RWI-Vertrag.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank. Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-05-10**,
danach Stopp.
