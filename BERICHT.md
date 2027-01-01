# Rückmeldung von Zoo Code

Kennung: MYS-12-20
Status: FERTIG

## Auftrag

WP-12-20 · A11 zeigt nur Termine, die auch lesbar sind — und ein gelöschter Termin verschwindet ganz

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-164.

## Ausgangslage (vorher geprüft)

- `TerminRepository.ListeOeffentlicherAsync` las `SELECT * FROM termin` mit `ort_id`, `sichtbarkeit` und Zeitfenster, ohne Verbindung zum Beitrag (alte Fassung Z. 172–187).
- `BeitragRepository.LoeschenAsync` (Z. 743 ff.) setzte nur `zustand = 'widerrufen'`, `text = NULL`, `verfasser_konto_id = NULL`; für `termin` gab es keinen Löschweg.
- `BeitragRepository.PinnwandAsync` (Z. 452–500) prüft `b.zustand = 'veroeffentlicht'`, `ausblenden`, `sperre` und Reichweite (`b.kreis = 'nachbarschaft'`).

## Umsetzung

- `src/Mys.Data/TerminRepository.cs` Z. 175–222: vierter Parameter `Guid? leserKontoId = null`; `SELECT t.* FROM termin t JOIN beitrag b ON b.beitrag_id = t.beitrag_id` (Z. 184–185), `b.zustand = 'veroeffentlicht'` (Z. 190), Ausblenden-, Sperr- und Reichweitenbedingungen wörtlich aus `PinnwandAsync`, Parameter `@LeserKontoId` (Z. 218).
- `src/Mys.Web/TerminEndpunkte.cs` Z. 161–163: `SitzungKontextAus(http)` und `kontext.Konto.KontoId` an `ListeOeffentlicherAsync`; Antwortkörper unverändert.
- `src/Mys.Data/BeitragRepository.cs` Z. 783–785: `DELETE FROM termin WHERE beitrag_id = @BeitragId;` in derselben Transaktion vor dem `UPDATE beitrag`.
- `src/Mys.Web/wwwroot/sw.js` Z. 9: weiter `FASSUNG = 'v20'` (keine gelistete Datei geändert).
- `tests/Mys.Tests/TerminSichtbarkeitTests.cs` (neu, 6 Fälle a–f); `tests/Mys.Tests/TerminDatenhaltungTests.cs` Z. 75–90: Hilfsmethode legt Beiträge jetzt `veroeffentlicht` an, damit die bestehenden Listenfälle die neue Sichtbarkeitsbedingung erfüllen (Prüfaussage unverändert).
- Doku: `datastructure.md` 0.20 (§ 29 Löschpfad, § 31 Leseweg), `uistructure.md` 0.41 (§ 14.1), `docs/01-mys-schnittstelle.md` 0.33 (`GET /termine`), `README.md` 0.24 (§ 1.8 Paketliste 12-20, „Löschen nimmt den Termin mit").

## Prüfung

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit frischer Prüfdatenbank `mys_test` (Container `mys-mys-db-1`, Port 5435): **488 gesamt, 488 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (8m 26s).
- Gegenprobe `grep -rn "FROM termin" src/Mys.Data/TerminRepository.cs`: Z. 157, 164 (Einzel-/Beitragslesen) und Z. 184 (`SELECT t.* FROM termin t` mit JOIN).
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.

## Hinweis zur Prüfdatenbank

Der Container `mys-mys-db-1` hat ein leeres `POSTGRES_PASSWORD`; Verbindungen über die Docker-Brücke verlangen `scram-sha-256`. Für den Testlauf wurde in der lokalen Prüfdatenbank die Rolle `mys_test` (LOGIN, Passwort `mys_test_lokal`) angelegt und `mys_test` ihr als Eigentümer zugewiesen; die Rolle `mys` blieb unverändert. Die Verbindung kam über `MYS_TEST_CONNECTION` mit `Username=mys_test`.
