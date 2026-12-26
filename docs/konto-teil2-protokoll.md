# MeetYourStreet · Konto Teil 2 – Protokoll

**Datum:** 26.12.2026 · **Paket:** MYS-03-02 (WP-03, Teil 2) · **Rolle:** Datenhaltung · **Datenbank:** eigene Prüfdatenbank `mys_test` (Container `mys-db`, Port 5435)

Keine Zugangsdaten in diesem Protokoll. Keine Schemaänderung, keine Migration beim Dienststart.

## 1. Umfang und geänderte Pfade

Teil 2 setzt die fachlichen Abläufe aus `datastructure.md` Teil 2 § 20 im Kern und Datenzugriff um, ohne HTTP-Endpunkte, ohne Oberfläche und ohne echten E-Mail-Versand.

- **Kern (`src/Mys.Core`):**
  - `KontoRegeln.cs`: `PasswortMindestlaenge = 12`, `IstPasswortGueltig` (KONTO-03), Widerrufsgründe (`abgemeldet`, `passwort_reset`, `sperre`, `kontoloeschung`).
  - `GeraeteKennung.cs` (neu): gekürzter SHA-256-Wert (16 Hex-Zeichen) der vom Aufrufer gelieferten Kennung, keine IP, keine Rohdaten (KONTO-06).
  - `KontoAblaeufe.cs` (neu): Naht `IKontoAblaeufe`, `IVersandNaht` mit `VersandAuftrag` (KONTO-04) sowie Auftrags- und Ergebnistypen.
- **Datenzugriff (`src/Mys.Data`):**
  - `KontoRepository.cs`: `SetzeZuletztAngemeldetAsync`, `SetzeEmailBestaetigtAsync`, `AktualisierePasswortAsync`, `AktualisiereOrtAsync`, `SperrenAsync`, `LoeschenAsync` (Transaktion).
  - `SitzungRepository.cs`: `AlleWiderrufenAsync`.
  - `BestaetigungRepository.cs`: `VerbrauchenAsync(token, zweck)`, `LadenAsync`, `VerbrauchenFuerOrtAsync`.
  - `KontoAblaeufe.cs` (neu): Implementierung von `IKontoAblaeufe`.
  - `KeinVersandNaht.cs` (neu): Standard-Versandnaht ohne echten Versand.
  - `DependencyInjection.cs`: Registrierung von `IVersandNaht` und `IKontoAblaeufe`.
- **Tests (`tests/Mys.Tests`):** `KontoAblaeufeTests.cs` (neu, 12 Tests).
- **Dokumentation:** `datastructure.md` § 23: KONTO-02, KONTO-03, KONTO-04, KONTO-06 auf `[ENT]` gesetzt (Wortlaut gemäß `docs/entscheidungen.md`); KONTO-01 und KONTO-05 bleiben `[OFF]`.

## 2. Vorgehen je Ablauf

| Ablauf | Vorgehen | Kernregel / Entscheidung |
|---|---|---|
| Registrierung abschließen | Konto mit `zustand = aktiv`, `ortszugehoerigkeit_status = unbestaetigt`, Passwort-Hash und neuem `sicherheits_stempel` anlegen; E-Mail-Bestätigung (Zweck `email_bestaetigung`, Weg `email`) mit Token anlegen; Klartext-Token genau einmal an die Versandnaht. Ohne Ortswahl kein Abschluss (M02); Passwort mindestens 12 Zeichen. | KONTO-03, KONTO-04 |
| Anmeldung | Lokales Konto über normalisierte E-Mail laden; `zustand` prüfen (`gesperrt`/`geloescht` abgewiesen); Passwort über `PasswortHasher` prüfen; bei Erfolg Sitzung mit eigenem Schlüssel (nur Hash gespeichert) und gekürzter Gerätekennung anlegen; `zuletzt_angemeldet_am` setzen. | KONTO-06 |
| E-Mail-Bestätigung | Token mit Zweck `email_bestaetigung` verbrauchen; `email_bestaetigt_am` und `verbraucht_am` setzen; abgelaufene oder verbrauchte Token liefern `false`. | § 15, § 20 |
| Passwort-Reset | Token (Zweck `passwort_reset`) anlegen und an die Naht geben; beim Abschluss Token verbrauchen, neuen `passwort_hash`, neuen `sicherheits_stempel` und `passwort_geaendert_am` setzen, alle Sitzungen mit `widerrufen_grund = passwort_reset` widerrufen. | § 20, § 21 |
| Wohnortwechsel | `ort_id` auf neuen Ort setzen, `ortszugehoerigkeit_status = unbestaetigt`; alte offene Ortsbestätigungen werden durch die Neuanlage ungültig; neue Bestätigung (Zweck `ortszugehoerigkeit`, neue `ort_id`); `konto_id` bleibt. | § 15, § 20 |
| Ortsbestätigung | Bestätigung nur verbrauchen, wenn Zweck `ortszugehoerigkeit` und `ort_id` zur Bestätigung und zum Konto passen; danach Status `bestaetigt`. | Gegenbeispiel 9 |
| Sperre | `zustand = gesperrt`, `gesperrt_am`, `sperrgrund`; alle Sitzungen mit `widerrufen_grund = sperre` widerrufen; Anmeldung abgewiesen; Inhalte bleiben. | § 20, § 21 |
| Löschung | In einer Transaktion: `zustand = geloescht`, `geloescht_am`; alle personenbezogenen Felder leeren; `sitzung`, `konto_bestaetigung`, `konto_rolle`, `konto_extern` löschen; `konto_id`, `zustand`, `geloescht_am`, `erstellt_am` bleiben. Keine Frist im Programm. | KONTO-02 |
| Gezieltes Abmelden | Eine Sitzung über `sitzung_id` widerrufen (`widerrufen_grund = abgemeldet`); andere Sitzungen bleiben gültig. Alle Sitzungen eines Kontos separat widerrufbar. | M04, Gegenbeispiel 3 |
| Versandnaht | `IVersandNaht` erhält den Klartext-Token genau einmal; Standard `KeinVersandNaht` versendet nichts. Kein SMTP-Zugang, kein Versand an Dritte. | KONTO-04 |

## 3. Beispiele und Gegenbeispiele

- **Beispiel Registrierung:** Konto mit E-Mail, Anzeigename, Ort und Passwort; Bestätigung angelegt; Token nur als Hash in `konto_bestaetigung`, Klartext nur im Versandauftrag.
- **Gegenbeispiel 2 (falsches Passwort):** Anmeldung mit falschem Passwort liefert `null`; es entsteht keine Sitzung.
- **Gegenbeispiel 3 (Abmelden):** Nach Widerruf einer Sitzung ist diese ungültig; die zweite Sitzung desselben Kontos bleibt gültig.
- **Gegenbeispiel 4 (Wohnortwechsel):** `konto_id` bleibt gleich, `ort_id` neu, Status `unbestaetigt`; alte Ortsbestätigung wird ungültig, neue an die neue `ort_id` gebunden.
- **Gegenbeispiel 5 (Kontolöschung):** E-Mail, Anzeigename, Passwort-Hash und weitere personenbezogene Felder sind leer; Sitzungen, Bestätigungen, Rollen und `konto_extern` sind gelöscht; `konto_id` bleibt pseudonym; `rolle` bleibt als Stammdaten.
- **Gegenbeispiel 6 (Sperre):** Gesperrtes Konto kann sich nicht anmelden; bestehende Sitzungen sind mit Grund `sperre` widerrufen; nach Löschung ebenfalls abgewiesen.
- **Gegenbeispiel 8 (keine E-Mail-Zusammenführung):** Ein Wirt-Konto und eine lokale Registrierung mit gleicher E-Mail bleiben zwei getrennte `konto_id`.
- **Gegenbeispiel 9 (Ortsbestätigung an `ort_id`):** Bestätigung für Ort A wird für Ort B abgewiesen; nach Wohnortwechsel ist die alte Bestätigung ungültig.

## 4. Tests und Ergebnis

- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test`: **42 gesamt, 42 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (14,9 s).
- Neue Tests in `tests/Mys.Tests/KontoAblaeufeTests.cs` (12):
  - `PasswortMindestlaenge12`
  - `GeraeteKennungIstGekuerzterSha256OhneRohdaten`
  - `RegistrierungSchliesstAbUndSendetTokenGenauEinmal`
  - `RegistrierungOhneOrtOderKurzesPasswortAbgewiesen`
  - `EmailBestaetigungSetztZeitpunktUndTokenEinmalig`
  - `FalschesPasswortKeineSitzung`
  - `GesperrtesUndGeloeschtesKontoAbgewiesen`
  - `PasswortResetWiderruftAlleSitzungenUndErneuertStempel`
  - `WohnortwechselAendertKontoIdNichtUndMachtAlteOrtsbestaetigungUngueltig`
  - `LoeschungLeertPersonenbezogeneFelderUndLoeschtAbhaengigkeiten`
  - `GezieltesAbmeldenLaesstAndereSitzungenGueltig`
  - `KeineZusammenfuehrungUeberGleicheEmail`
- Bestehende 30 Tests (Ortskatalog, Ortsimport, Konto Teil 1) weiterhin erfolgreich.

## 5. Hinweise

- Die Prüfdatenbank `mys_test` wurde für die Tests neu aufgebaut (Tabellen gedroppt, Schema angewendet). `mys_pruef` blieb unverändert.
- Für den Testlauf wurde das Passwort der lokalen Testrolle `mys` im Container temporär gesetzt; kein Wert protokolliert.
- Der Container `mys-db` wurde nach Abschluss gestoppt.
- Nicht in diesem Paket: HTTP-Endpunkte, Oberfläche, echter E-Mail-Versand, netzseitige Drosselung (MYS-03-03), `IKontoQuelle` (KONTO-05), Rollenliste (KONTO-01).
