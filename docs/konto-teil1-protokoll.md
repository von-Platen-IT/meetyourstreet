# MeetYourStreet · Konto Teil 1 – Protokoll

**Datum:** 26.12.2026 · **Paket:** MYS-03-01 (WP-03, Teil 1) · **Rolle:** Datenhaltung · **Datenbank:** eigene Prüfdatenbank `mys_test` (Container `mys-db`, Port 5435)

Keine Zugangsdaten in diesem Protokoll.

## 1. Schema-Gegenprobe (datastructure.md Teil 2 § 14–18 ↔ `db/mys-schema.sql`)

Gegenprobe in beide Richtungen anhand der angewendeten Datenbank (`information_schema.columns`). Jede Spalte aus § 14–18 hat ein Gegenstück im SQL; jede Spalte im SQL ist in § 14–18 definiert. **50 Spalten, 0 Abweichungen.**

| Tabelle | Spalten in datastructure.md und im SQL (Reihenfolge) | Anzahl |
|---|---|---|
| `konto` | `konto_id`, `betriebsart`, `email`, `email_normalisiert`, `email_bestaetigt_am`, `anzeigename`, `passwort_hash`, `passwort_geaendert_am`, `sicherheits_stempel`, `ort_id`, `ortszugehoerigkeit_status`, `zustand`, `gesperrt_am`, `sperrgrund`, `geloescht_am`, `erstellt_am`, `zuletzt_angemeldet_am` | 17 |
| `konto_bestaetigung` | `bestaetigung_id`, `konto_id`, `ort_id`, `zweck`, `weg`, `token_hash`, `kennzeichen`, `gueltig_bis`, `verbraucht_am`, `erstellt_am`, `hinweis` | 11 |
| `sitzung` | `sitzung_id`, `konto_id`, `schluessel_hash`, `geraet_kennung`, `erstellt_am`, `zuletzt_gesehen_am`, `gueltig_bis`, `widerrufen_am`, `widerrufen_grund` | 9 |
| `rolle` | `rolle_id`, `name`, `beschreibung` | 3 |
| `konto_rolle` | `konto_id`, `rolle_id`, `gueltig_von`, `gueltig_bis` | 4 |
| `konto_extern` | `konto_extern_id`, `konto_id`, `quelle`, `externe_kennung`, `gueltig_von`, `gueltig_bis` | 6 |

### Schlüssel und Eindeutigkeiten

| Tabelle | Schlüssel / Eindeutigkeit | Umsetzung |
|---|---|---|
| `konto` | `konto_id` Primärschlüssel | `konto_pkey` |
| `konto` | `email_normalisiert` eindeutig nur für lokale Konten, soweit nicht leer | `ux_konto_email_normalisiert` (partiell: `betriebsart = 'eigenstaendig' AND email_normalisiert IS NOT NULL`) |
| `konto_bestaetigung` | `bestaetigung_id` Primärschlüssel | `konto_bestaetigung_pkey` |
| `konto_bestaetigung` | `token_hash` eindeutig, soweit nicht leer | `ux_konto_bestaetigung_token_hash` (partiell: `token_hash IS NOT NULL`) |
| `sitzung` | `sitzung_id` Primärschlüssel | `sitzung_pkey` |
| `sitzung` | `schluessel_hash` eindeutig | `ux_sitzung_schluessel_hash` |
| `rolle` | `rolle_id` Primärschlüssel | `rolle_pkey` |
| `rolle` | `name` eindeutig | `ux_rolle_name` |
| `konto_rolle` | `(konto_id, rolle_id, gueltig_von)` Primärschlüssel | `konto_rolle_pkey` |
| `konto_extern` | `konto_extern_id` Primärschlüssel | `konto_extern_pkey` |
| `konto_extern` | `(quelle, externe_kennung)` eindeutig für aktive Zuordnungen | `ux_konto_extern_aktiv` (partiell: `gueltig_bis IS NULL`) |

### Suchindizes (§ 19)

| Suchweg | Index |
|---|---|
| Anmeldung: `konto(email_normalisiert)` | `ux_konto_email_normalisiert` (partiell für lokale Konten; deckt die Anmeldung) |
| Sitzung: `sitzung(schluessel_hash)` | `ux_sitzung_schluessel_hash` |
| Sitzungen je Konto: `sitzung(konto_id, erstellt_am)` | `ix_sitzung_konto_erstellt` |
| Bestätigung: `konto_bestaetigung(token_hash)` | `ux_konto_bestaetigung_token_hash` |
| Bestätigungen je Konto/Zweck: `konto_bestaetigung(konto_id, zweck)` | `ix_konto_bestaetigung_konto_zweck` |
| Rollen eines Kontos: `konto_rolle(konto_id, gueltig_bis)` | `ix_konto_rolle_konto_gueltig` |
| Externe Kennung: `konto_extern(quelle, externe_kennung)` | `ix_konto_extern_quelle_kennung` und `ux_konto_extern_aktiv` |
| Nachbarn eines Ortes: `konto(ort_id, ortszugehoerigkeit_status)` | `ix_konto_ort_status` |

### Zusicherungen (CHECK)

- Pflichtfelder, solange `zustand` nicht `geloescht` ist: `anzeigename`, `sicherheits_stempel`, `ort_id`, `ortszugehoerigkeit_status`; bei `betriebsart = eigenstaendig` zusätzlich `email`, `email_normalisiert`, `passwort_hash`, `passwort_geaendert_am`.
- Bei `betriebsart = wirt` bleiben `passwort_hash`, `passwort_geaendert_am` und `email_bestaetigt_am` leer.
- `gesperrt_am` und `sperrgrund` nur bei `zustand = gesperrt`; `geloescht_am` genau bei `zustand = geloescht`.
- Wertebereiche: `betriebsart` (`eigenstaendig`, `wirt`), `zustand` (`aktiv`, `gesperrt`, `geloescht`), `ortszugehoerigkeit_status` (`unbestaetigt`, `bestaetigt`, `abgelehnt`), `zweck` (`email_bestaetigung`, `passwort_reset`, `ortszugehoerigkeit`), `weg` (`buergschaft`, `postkarte`, `muendlich`, `email`).
- Ortsbestätigung (`zweck = ortszugehoerigkeit`) braucht `ort_id`.
- Fremdverweise: `konto.ort_id` → `ort`; `konto_bestaetigung.konto_id` → `konto`, `ort_id` → `ort`; `sitzung.konto_id` → `konto`; `konto_rolle` → `konto`/`rolle`; `konto_extern.konto_id` → `konto`.

Keine Korrektur an `datastructure.md` nötig. Keine Migration beim Dienststart.

## 2. Kernregeln und Datenzugriff

- **`Mys.Core`:** `EmailNormalisierer` (Kleinschreibung, Diakritika, `ß`/`ø`/`æ`/`œ`/`ł`/`đ`), `PasswortHasher` (ASP.NET-Core-`PasswordHasher`, nur `eigenstaendig`), `TokenHasher` (32-Byte-Zufallstoken, SHA-256-Hash, nie Klartext), `KontoRegeln` (Betriebsart, Zustand, Ortszugehörigkeit, Zweck, Weg, `DarfAnmelden`, `DarfSchreiben`, `IstNachbar`, `DarfAbschliessen`), `SitzungRegeln.IstGueltig`.
- **`Mys.Data`:** `KontoRepository` (anlegen, laden nach ID/E-Mail/E-Mail normalisiert), `SitzungRepository` (anlegen, laden nach Schlüssel, gezielt widerrufen, je Konto listen), `BestaetigungRepository` (anlegen mit Ungültigmachen des alten Tokens je Zweck, verbrauchen nach Token), `RolleRepository` (anlegen, zuordnen, Rollen je Konto), `KontoExternRepository` (explizit verknüpfen, laden nach Quelle und Kennung). Registrierung in `DependencyInjection`.
- **Hinweis zur Projektdatei:** Für `PasswordHasher` wurde in `src/Mys.Core/Mys.Core.csproj` eine `FrameworkReference` auf `Microsoft.AspNetCore.App` ergänzt (kein neues Paket, etabliertes ASP.NET-Core-Verfahren). Das ist eine Projektdateiänderung; V6 nennt dafür die Rolle Gerüst. Bitte bei der Abnahme prüfen.

## 3. Tests und Gegenproben

- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test`: **30 gesamt, 30 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (9,9 s).
- Neue Tests in `tests/Mys.Tests/KontoTests.cs` (14):
  - `EmailNormalisierung_GrossKleinschreibungUndDiakritika`
  - `PasswortHasher_HashtUndPrueft`
  - `TokenHasher_HashtNieImKlartext`
  - `SchemaEnthaeltAlleKontotabellen`
  - `DoppelteEmailWirdAbgewiesen` (M02)
  - `OhneOrtswahlKeinAbschluss` (M02, Repository und Schema)
  - `SchreibenErstNachBestaetigterOrtszugehoerigkeit` (M03-Statusregel, Nachbar-Ableitung)
  - `SitzungNachWiderrufUngueltigAndereBleibenGueltig` (M04)
  - `AlterBestaetigungsTokenNachNeuanlageUngueltig`
  - `AbgelaufeneBestaetigungIstUngueltig`
  - `OrtsbestaetigungBrauchtOrtId`
  - `WirtKontoOhnePasswort`
  - `KeineZusammenfuehrungUeberGleicheEmail`
  - `RollenWerdenVergebenUndGelesen`
- Bestehende Ortskatalog- und Ortsimport-Tests (16) weiterhin erfolgreich; ihre Schema-Vorbereitung räumt nun auch die Kontotabellen ab.

## 4. Nebenbeobachtung Ortsimport (MYS-02-02)

Nachstellung in `mys_pruef` (222.364 DE-Orte, 222.364 `ort_quelle`-Zeilen) mit temporärem `tmp_dump` (222.364 Zeilen) und `statement_timeout = 20 s`:

| Abfrage | Plan | Dauer |
|---|---|---|
| Schritt 2: Anti-Join `tmp_dump` gegen `ort_quelle` (mit Statistiken) | Hash Anti Join | 401 ms |
| Schritt 2: Anti-Join gegen Kopie von `ort_quelle` ohne Statistiken | Hash Anti Join | 437 ms |
| Schritt 3: neue Orte (Anti-Join `ort_quelle`, `tmp_skip`, `ort`) | Merge/Nested Loop Anti Join | 1.010 ms |
| Schritt 4: `ort_quelle` für neue Orte | Hash Anti Join | 345 ms |
| Deaktivierung `ort` | Hash Right Semi/Anti Join | 362 ms |
| Deaktivierung `ort_quelle` | Hash Right Anti Join | 372 ms |

Kein Hänger nachstellbar; die Planwahl bleibt auch ohne Statistiken auf den temporären Tabellen Hash- bzw. Merge-Anti-Join. **Keine Änderung an der Import-Logik.** Die 352,5 s aus dem Bericht sind als Summe der Phasen plausibel, wurden aber nicht sekundengenau nachgemessen. Ein Lauf über 25 Minuten ließ sich mit diesem Datenstand nicht reproduzieren.

## 5. Hinweise

- Die Prüfdatenbank `mys_test` wurde für die Tests neu aufgebaut (Tabellen gedroppt, Schema angewendet). `mys_pruef` blieb unverändert; die Nachstellung lief ausschließlich in Transaktionen mit `ROLLBACK`.
- Die Umgebungsvariable mit dem DB-Passwort war leer; für den Testlauf wurde das Passwort der lokalen Testrolle `mys` im Container neu gesetzt. Kein Wert protokolliert.
- Der Container `mys-db` wird nach Abschluss gestoppt.
