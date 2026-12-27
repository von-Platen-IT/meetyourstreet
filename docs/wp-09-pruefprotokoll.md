# MeetYourStreet · Prüfprotokoll WP-09b (MYS-08-06)

**Datum:** 27.12.2026 · **Paket:** WP-09b · **Rolle:** Programm + Nachweis · **Datenbank:** eigene Prüfdatenbank `mys_test` (Container `mys-mys-db-1`, Port 5435)

Keine Zugangsdaten in diesem Protokoll.

## 1. Umfang

- Nachtrag `datastructure.md`: Tabelle `weiterleitung` in der Tabellenübersicht und § 50 (Spalten, Schlüssel, Löschfolge), § 51 Gegenprobe.
- `db/mys-schema.sql`: `CREATE TABLE weiterleitung` mit Primärschlüssel `alte_adresse`, Fremdverweis `beitrag_id` auf `beitrag`, Index `ix_weiterleitung_beitrag`.
- `src/Mys.Data/Umzug/`: `UmzugAblauf` (sechs Schritte aus README § 5.6), `WeiterleitungRepository`, `WeiterleitungEintrag`, `UmzugErgebnis`.
- `tools/Mys.Umzug/`: dünne Hülle mit `--alt`, `--neu`, `--connection-env`, `--rwi-adresse`, `--probelauf`, `--help`; Eintrag in `Mys.slnx`.
- `tests/Mys.Tests/UmzugTests.cs`: Prüffall ZM9 und Gegenproben; `weiterleitung` in allen Aufräum-Blöcken.

## 2. Gegenprobe `datastructure.md` ↔ `db/mys-schema.sql`

Beidseitig verglichen (Spalten aus `CREATE TABLE weiterleitung` gegen die Tabelle in § 50):

| Spalte | SQL | datastructure.md |
|---|---|---|
| `alte_adresse` | ja | ja |
| `neue_adresse` | ja | ja |
| `neue_kennung` | ja | ja |
| `beitrag_id` | ja | ja |
| `angelegt_am` | ja | ja |

Ergebnis: **deckungsgleich** (5 Spalten in beiden Richtungen, keine Abweichung).

## 3. Aufräum-Blöcke der Tests

- Dateien mit `DROP TABLE IF EXISTS`: **44**
- davon mit `weiterleitung` im Aufräum-Block: **44**

## 4. Prüflauf

- `dotnet build Mys.slnx`: **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test`:
  **381 gesamt, 381 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (5m 52s).
- Neue Tests in `tests/Mys.Tests/UmzugTests.cs` (4):
  - `Umzug_ZM9_wechselt_Adresse_und_rechnet_Kennungen_nach`: Adresse getauscht, jede neue Kennung über `Kennungsrechner` nachgerechnet, `weiterleitung` enthält eine Zeile je öffentlichem Objekt, Kartenzahl vorher = nachher (3 = 3), alte Kennungen widerrufen.
  - `Probelauf_schreibt_nichts_und_ruft_RWI_nicht`: sechs geplante Schritte, keine RWI-Aufrufe, keine Änderung an `beitrag` oder `weiterleitung`.
  - `Abbruch_mitten_im_Lauf_laesst_Bestand_unveraendert_und_ist_nachholbar`: Ausfall bei der zweiten neuen Karte lässt `beitrag` und `weiterleitung` unverändert; ein erneuter Lauf holt beide Objekte nach.
  - `Private_Objekte_werden_nicht_angefasst`: Konto und Nachricht bleiben unverändert; `weiterleitung` enthält nur die Beitragszeile.

## 5. Werkzeug

- `dotnet run --project tools/Mys.Umzug -- --help` nennt alle Schalter (`--alt`, `--neu`, `--connection-env`, `--rwi-adresse`, `--probelauf`, `--help`).
- Fehlt `--alt` oder `--neu`, bricht das Werkzeug mit Meldung ab.
- Die RWI-Ansprache läuft ausschließlich über das vorhandene `IRwiZugriff` (`KarteAnlegenAsync`, `KarteWiderrufenAsync`); die Hülle verdrahtet die vorhandene HTTP-Umsetzung über `AddMysWeb`.

## 6. Hinweise und Grenzen

- Schritt 1 (Schreibsperre) ist als Ablaufschritt modelliert (`UmzugAblauf.SchreibsperreAktiv`), ohne neue Tabelle; das Werkzeug ist ein eigener Aufruf und kein Startvorgang. Der Betreiber hält den Dienst während des Laufs an (README § 5.6).
- Schritt 5 (Kennungen umschreiben und Weiterleitung schreiben) läuft in einer Transaktion; ein Abbruch in Schritt 3 oder 4 lässt die eigene Ablage unverändert und ist durch einen erneuten Lauf nachholbar.
- Kein Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt, keine Git-Befehle.

---

# MeetYourStreet · Prüfprotokoll WP-09c (MYS-08-07)

**Datum:** 27.12.2026 · **Paket:** WP-09c · **Rolle:** Programm + Nachweis · **Datenbank:** eigene Prüfdatenbank `mys_test` (Container `mys-mys-db-1`, Port 5435)

Keine Zugangsdaten in diesem Protokoll.

## 1. Umfang

- `src/Mys.Data/Umzug/WeiterleitungRepository.cs`: lesender Zugriff `FindeNachAlterAdresseAsync(string alteAdresse)` über den Primärschlüssel `alte_adresse`; geschrieben wird die Tabelle weiterhin ausschließlich im Umzugslauf (Schritt 5).
- `src/Mys.Web/WeiterleitungAuslieferung.cs` (neu): bildet die vollständige Adresse aus `Request.Scheme`, `Request.Host`, `Request.PathBase`, `Request.Path`; trifft sie eine Zeile in `weiterleitung.alte_adresse`, antwortet mys mit **301 Moved Permanently** und `Location: neue_adresse`. Nur **GET und HEAD**, öffentlich, ohne Sitzungszwang; eine Abfrage (QueryString) wird nicht übernommen. Mit Pfadbasis wirkt die Umleitung nur innerhalb der mys-Pfadbasis. Fehlt die Tabelle oder ist die eigene Ablage nicht erreichbar, bleibt die normale Auslieferung unberührt.
- `src/Mys.Web/Einbau.cs`: `WeiterleitungAuslieferung.Einhaengen(app, pfadbasis)` in `UseMeetYourStreet` **vor** `MysOberflaeche.Verdrahte`.
- `tests/Mys.Tests/WeiterleitungAuslieferungTests.cs` (neu): sechs Prüffälle.
- `README.md` § 5.6: Abhilfe-Zeile von `[VOR]` auf `[ENT]` gesetzt und die Auslieferung durch den Dienst (301, E-MYS-115) benannt; nur diese Zeile geändert.
- `docs/entscheidungen.md`: E-MYS-115 bereits von Hermes eingetragen, nur geprüft, nicht doppelt angelegt.

## 2. Prüffälle

- `AlteAdresse_mit_Host_der_alten_Heimatadresse_wird_301_umgeleitet`: `GET https://alt.test/b/{id}` → **301**, `Location` = `https://neu.test/b/{id}`.
- `Unbekannte_Adresse_wird_nicht_umgeleitet`: unbekannte Adresse → keine 301, kein `Location`.
- `Neue_Adresse_wird_nicht_umgeleitet`: `GET https://neu.test/b/{id}` → keine 301, kein `Location`.
- `Post_auf_alte_Adresse_wird_nicht_umgeleitet`: `POST https://alt.test/b/{id}` → keine 301, kein `Location`.
- `Privates_Objekt_ohne_Weiterleitung_wird_nicht_umgeleitet`: Adresse ohne Zeile (privates Objekt) → keine 301, kein `Location`.
- `Mit_Pfadbasis_wirkt_die_Umleitung_nur_innerhalb_der_mys_Pfadbasis`: innerhalb `/verein/mys` → 301; außerhalb → keine Umleitung.

## 3. Aufräum-Blöcke der Tests

- Dateien mit `DROP TABLE IF EXISTS`: **45** (44 vorhandene + neue Testdatei `WeiterleitungAuslieferungTests.cs`)
- davon mit `weiterleitung` im Aufräum-Block: **45**
- Keine neue Tabelle in diesem Paket; die neue Testdatei braucht den Aufräum-Block, weil sie das Schema anwendet.

## 4. Prüflauf

- `dotnet build Mys.slnx`: **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test`:
  **387 gesamt, 387 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (5m 55s).
- Neue Tests in `tests/Mys.Tests/WeiterleitungAuslieferungTests.cs` (6), alle erfolgreich.

## 5. Hinweise und Grenzen

- Die Weiterleitung ist öffentlich und ohne Personenbezug (E30); private Objekte erhalten keine Zeile und werden nicht umgeleitet.
- Die Umleitung ist kein RWI-Schreibweg (P1, E22); das RWI wird nicht angerührt.
- Kein Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt, keine Git-Befehle.

---

# MeetYourStreet · Prüfprotokoll WP-09d (MYS-08-08)

**Datum:** 27.12.2026 · **Paket:** WP-09d · **Rolle:** Nachweis + Dokument · **Datenbank:** eigene Probe-Datenbank `mys_fremd` (Container `mys-probe-db`, Port 5436)

Keine Zugangsdaten in diesem Protokoll.

## 1. Umfang

- `docs/06-betrieb-fuer-fremde.md` § 8: veralteten Satz „geplant und noch nicht vorhanden" durch den tatsächlichen Stand ersetzt (`tools/Mys.Umzug/` vorhanden, eigener Aufruf, kein Startvorgang; Weiterleitungstabelle wird vom Umzugslauf mitgeschrieben, der Dienst liefert sie mit 301 auf die neue Adresse aus, E-MYS-115); Überschrift ohne „(geplant)".
- `docs/06-betrieb-fuer-fremde.md` § 2: fehlende Angabe zur Prüfdatenbank nachgetragen (`MYS_TEST_CONNECTION`, eigene leere Prüfdatenbank, Meldung `MYS_TEST_CONNECTION fehlt.`).
- `docs/08-abnahmeprotokoll.md` § 1: Zeile NFA-11 von `offen` auf `belegt` gesetzt.
- `docs/entscheidungen.md`: E-MYS-116 vorhanden, nur geprüft, nicht doppelt angelegt.
- Kein Programmcode, keine neue Tabelle, kein Git-Befehl.

## 2. Echte Fremdinstallation (NFA-11)

Kopie des Quellordners per `rsync -a --exclude bin --exclude obj --exclude .git` nach `~/mys-verbraucherprobe/fremdinstallation/mys`. Eigene Datenbank `mys_fremd` und `mys_fremd_test`, eigener Container `mys-probe-db` (Präfix `mys-probe-`, Port 5436; nicht `mys-mys-db-1`, nicht Port 5435). Nach der Prüfung Container gestoppt und entfernt.

| Schritt | Anleitung | Ergebnis |
|---|---|---|
| § 2 bauen | `dotnet build Mys.slnx` | 0 Warnungen, 0 Fehler |
| § 2 prüfen | `dotnet test --solution Mys.slnx` | **387 gesamt, 387 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (7m 52s) mit `MYS_TEST_CONNECTION` auf `mys_fremd_test` |
| § 3 Ortskatalog | `tools/Mys.Ortskatalog --land DE --dump .geodaten/DE-dump.zip --zip .geodaten/DE-zip.zip --schema` | Schema angewendet; 222.364 Orte, 23.295 `ort_plz`, 4.445.336 `ort_nachbar`-Zeilen; Dauer 328,8 s |
| § 4 Heimatadresse | `MeetYourStreet__Heimatadresse=http://127.0.0.1:5099` | gesetzt |
| § 5 Betreiberangaben | `MeetYourStreet__Betreiber__Name/Anschrift/Impressum/Kontakt` | gesetzt (nur Probeangaben) |
| § 7 starten | `dotnet run --project src/Mys.Api` | „Now listening on: http://127.0.0.1:5099", „Application started" |

## 3. Belege

- **Startseite:** `GET http://127.0.0.1:5099/` → **HTTP 200**, 13.442 Bytes, `<title>Meine Nachbarschaft</title>`.
- **Kopfzustand:** `GET /api/mys/v1/meta` → **HTTP 200**, `{"mys":true,"rwi":false}` (mys verfügbar; RWI mangels `MeetYourStreet__RwiAdresse` erwartungsgemäß nicht erreichbar).
- **Ort aus dem Katalog lesbar:** `GET /api/mys/v1/orte?land=DE&name=Berlin` → **HTTP 200**, sechs Treffer mit `ort_id`, `land` `DE`, `name` `Berlin`.
- **Gegenprobe Regel A5:** Start **ohne** `MeetYourStreet__Heimatadresse` → Dienst verweigert den Start mit der Meldung wörtlich: `MeetYourStreet:Heimatadresse fehlt. Der Dienst verweigert den Start (A5).` (Unhandled `System.InvalidOperationException` aus `Heimatadresse.Pruefe`).

## 4. Rückfrage-Prüfung (NFA-11)

Die Anleitung reichte bis auf **eine** Stelle aus: § 2 nannte `dotnet test --solution Mys.slnx` ohne die nötige Umgebungsvariable `MYS_TEST_CONNECTION`; ohne sie bricht der Testlauf mit `MYS_TEST_CONNECTION fehlt.` ab. Diese Stelle wurde in `docs/06-betrieb-fuer-fremde.md` § 2 nachgebessert (eigene leere Prüfdatenbank, Variable, Meldung). Alle übrigen Schritte (§ 1, § 3–§ 7) waren ohne Rückfrage ausführbar.

## 5. Unberührte Projekte

- `git -C ~/webprojects/mys status --short`: leer.
- `git -C ~/webprojects/buergerlobby status --short`: leer.
- `git -C ~/webprojects/rwi status --short`: leer.
- Kein Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt.
