# Protokoll WP-05 Teil 8: Eigenen Beitrag löschen (M09) — Datenhaltung: Löschfolge und Wiederholungsschutz

Kennung: MYS-05-08 · Rolle: Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt ist die Datenhaltungsebene des Vorgangs „Eigenen Beitrag löschen“ (M09, ZM5,
IDEMPOTENZ-01, BEITRAG-01; `docs/01-mys-schnittstelle.md` § 2, Zeile „Löschen/Widerrufen“,
E-MYS-38). Kein HTTP-Endpunkt, keine Route, keine Oberfläche, kein SignalR, keine Änderung am
RWI-Vertrag, keine Migration beim Start, kein Hintergrunddienst. Die vorhandenen Bausteine
`BeitragAblaeufe.WiderrufenAsync` (Teil 4), `BeitragRepository.SichernAsync` und `LesenAsync`
bleiben erhalten.

## Bausteine

- `db/mys-schema.sql` (ergänzt, sonst unverändert): Tabelle `anlege_schutz`
  (`idempotenz_schluessel text PRIMARY KEY`, `gueltig_bis timestamptz NOT NULL`) und Index
  `ix_anlege_schutz_gueltig_bis` auf `gueltig_bis`, genau nach `datastructure.md` § 26.
- `src/Mys.Data/BeitragRepository.cs` (erweitert, sonst unverändert):
  - `SichernAsync`: prüft zusätzlich gegen `anlege_schutz`; steht der Schlüssel dort mit
    `gueltig_bis > jetzt`, ist es ein neutraler Konflikt (`BeitragKonfliktException`), ohne
    Beitragskennung und ohne neuen Beitrag.
  - `LoeschenAsync(beitragId, jetzt)`: Löschfolge in einer Transaktion. Lädt den Beitrag mit
    `FOR UPDATE`; bereits `widerrufen`/`geloescht` bleibt unverändert (idempotent). Sonst wird der
    aktive `idempotenz_schluessel` in `anlege_schutz` gesichert (`gueltig_bis = jetzt + 24 Stunden`,
    `ON CONFLICT` aktualisiert die Frist), `zustand = widerrufen`, `widerrufen_am = jetzt`,
    `text` und `verfasser_konto_id` geleert, `idempotenz_schluessel` geleert,
    `zuletzt_geaendert_am = jetzt`, `widerruf_status = ausstehend` bei vorhandener `rwi_kennung`,
    sonst `nicht_erforderlich`.
  - `AnlegeSchutzBereinigenAsync(jetzt)`: löscht abgelaufene Nachweise (`gueltig_bis <= jetzt`).
- `src/Mys.Data/BeitragAblaeufe.cs` (erweitert, sonst unverändert):
  - `BeitragAnlegenFehler` um `NichtErlaubt` erweitert; neues Ergebnis
    `BeitragLoeschenErgebnis(Geloescht, BereitsGeloescht, Fehler)`.
  - `LoeschenAsync(beitragId, verfasserKontoId, cancellationToken)`: lädt den Beitrag; unbekannt →
    `NichtGefunden`; bereits `widerrufen`/`geloescht` → Erfolg ohne Änderung (`BereitsGeloescht`);
    anderer Verfasser → `NichtErlaubt` ohne Änderung; sonst `BeitragRepository.LoeschenAsync` und
    anschließend `WiderrufenAsync` (RWI-Widerruf unverändert aus Teil 4).
- `tests/Mys.Tests/*.cs` (ausschließlich die DROP-Zeile in `SchemaAnwendenAsync` um
  `anlege_schutz` erweitert, sonst unverändert).
- `tests/Mys.Tests/BeitragLoeschenTests.cs` (neu): echte Prüfdatenbank, RWI-Naht über ein
  Test-Doppel (`IRwiZugriff`).

## Fälle: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Schema | `anlege_schutz` hat genau `idempotenz_schluessel` und `gueltig_bis`. (Test `SchemaEnthaeltAnlegeSchutzMitSpaltenAusDatastructure`) | — |
| Löschen eigener Beitrag | Eigener veröffentlichter Beitrag → `zustand = widerrufen`, `widerrufen_am` gesetzt, `text`/`verfasser_konto_id`/`idempotenz_schluessel` leer, `widerruf_status = bestaetigt`, eine Zeile in `anlege_schutz` mit `gueltig_bis = jetzt + 24 Stunden`, Pinnwand leer. (Test `Loeschen_eigenen_veroeffentlichten_Beitrags_setzt_Widerruf_und_AnlegeSchutz`) | — |
| Wiederholtes Löschen | Zweiter Aufruf → `BereitsGeloescht`, keine Änderung an `widerrufen_am`/`zuletzt_geaendert_am`. (Test `Wiederholtes_Loeschen_ist_idempotent`) | — |
| Anderer Verfasser | Fremdes Konto → `NichtErlaubt`, Beitrag bleibt `veroeffentlicht` mit Text und Verfasser, keine Zeile in `anlege_schutz`. (Test `Anderer_Verfasser_erhaelt_NichtErlaubt_ohne_Aenderung`) | — |
| Unbekannter Beitrag | Zufällige Kennung → `NichtGefunden`, keine Zeile in `anlege_schutz`. (Test `Unbekannter_Beitrag_erhaelt_NichtGefunden_ohne_AnlegeSchutz`) | — |
| Wiederholungsschutz | Neuer `SichernAsync` mit demselben Schlüssel während der Frist → `BeitragKonfliktException`, kein neuer Beitrag. (Test `Neuer_Anlegeversuch_mit_gesperrtem_Schluessel_ist_Konflikt`) | — |
| Ablauf | `AnlegeSchutzBereinigenAsync` nach 25 Stunden entfernt den Nachweis; danach gelingt ein neuer Beitrag mit demselben Schlüssel. (Test `Nach_Ablauf_ist_Schluessel_wieder_frei`) | — |
| Antworten und Platzhalter | Antwort auf gelöschten Elternbeitrag bleibt `veroeffentlicht` mit Text; der gelöschte Beitrag liefert keinen Text und keinen Verfasser. (Test `Antworten_bleiben_erhalten_und_geloeschter_Beitrag_hat_keinen_Text_und_Verfasser`) | — |

## Ausgeführte Prüfläufe

- `dotnet build Mys.slnx`: erfolgreich, 0 Fehler (nach Korrektur eines XML-Kommentars 0 Warnungen).
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf der Prüfdatenbank (Container
  `mys-db`, Port 5435): **214 gesamt, 214 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**
  (1m 36s). Davon 8 neue Tests in `tests/Mys.Tests/BeitragLoeschenTests.cs`; die bisherigen 206
  Tests bleiben grün.

## Fehlende Nachweise

- Der gezielte fehlschlagende Test vor der Umsetzung wurde nicht separat gezeigt; die Umsetzung
  erfolgte direkt, danach lief die volle Suite grün.

## Offene Punkte

- HTTP-Endpunkt für Löschen/Widerruf folgt mit Teil 9.
- Löschfristen für widerrufene Beiträge bleiben offen (BEITRAG-02, `[OFF]`).
