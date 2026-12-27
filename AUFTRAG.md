# Auftrag an Zoo Code

Kennung: MYS-08-12
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08i · Abnahme im Zusammenspiel (Fall Orsbeck) und Richtigstellung § 4

Rolle: **Prüfung (Endpunkt-Ebene) + Nachweis + Dokument**. **MYS-08-11 ist geprüft und bestanden** (WP-08g): Der RWI-Anteil ist gemessen (NFA-01 RWI-Aufruf ≤ 150 ms: by-url 2,778–8,043 ms, PUT 5,386–29,866 ms, DELETE 4,702–7,173 ms), der vollständige Schreibweg mit RWI ist belegt (NFA-02: 20,0–20,1 POST/s, 0 Fehler, alle HTTP 201, Gegenprobe 0), die RWI-Kopie lief ausschließlich unter `~/mys-verbraucherprobe/rwi/`, die Originale blieben unberührt.

Es bleibt **eine offene Stufe-1-Abnahme** aus README § 7.2: die Zeile **„Abnahme im Zusammenspiel"** — „Den Fall Orsbeck (§ 1.5) mit Leitung, Mitglied und unbeteiligtem Gast durchspielen. Der Gast sieht Einladung, freigegebenen Termin und Ergebnis, nie Zusagen, Abstimmung oder Gruppenverlauf. Danach die Leiter ausleihen, Hilfe wieder öffnen und abschließen – ohne Gruppe. Bei beiden Fällen die an den RWI übermittelten Daten auf private Angaben prüfen." Diese Zeile ist in keinem Protokoll als solche belegt; die bisherigen Belege belegen die Einzelfunktionen (M06, M23, M32–M37, M43–M48), **nicht** das Zusammenspiel auf Sichtbarkeitsebene.

Zusätzlich ist durch WP-08g ein **Widerspruch** entstanden: `docs/08-abnahmeprotokoll.md` § 1 führt **NFA-02** jetzt auf `belegt`, § 4 nennt ihn aber weiter „vollständiger Schreibweg mit RWI **offen**" (Zeile „**NFA-02** … vollständiger Schreibweg mit RWI offen."). Dieser Einzeiler wird **gebündelt** mit diesem Paket richtiggestellt (Grundsatz aus E-MYS-117/E-MYS-118).

### Ziel

1. **Neuer Prüffall `tests/Mys.Tests/ZusammenspielTests.cs`** (neu) — den Fall aus README § 7.2 „Abnahme im Zusammenspiel" auf **Endpunkt-Ebene** durchspielen. Aufbau wie im vorhandenen Bestand: `WebApplicationFactory<Program>`, Sitzungs-Cookie, zwei Endpunkte-Hilfen nach dem Muster in `tests/Mys.Tests/KontoEndpunkteTests.cs` (`RegistriereUeberEndpunktAsync`, `MeldeAnAsync`, `MitCookie`), das RWI über ein `IRwiZugriff`-Doppel nach dem Muster `RwiDoppel` in `tests/Mys.Tests/BeitragIndexierungTests.cs` (Feld `LetzteKarte`, `Aufrufe`). Drei bzw. vier Rollen in **einem** Ort:
   - **a) Initiative mit Leitung, Mitglied, Gast (M06, M33, M36, M37).** Aushang schreiben → aus dem eigenen veröffentlichten Beitrag eine Initiative gründen → Mitglied tritt bei → Leitung legt mindestens zwei Zeiten vor, Mitglied stimmt ab → Leitung bestätigt intern → **Freigabe** mit Vorschau → öffentliches Ergebnis. **Sichtbarkeits-Gegenproben:** Ein **Gast** (ohne Cookie) und ein **unbeteiligtes Konto** (im selben Ort, nicht Mitglied) sehen den veröffentlichten Aushang, den freigegebenen Termin und das Ergebnis, aber **nicht** die Zusageliste, **nicht** die Stimmen/Summen und **nicht** den Gruppenraum oder dessen Verlauf. Direktverweis auf Gruppe oder Abstimmung ohne Mitgliedschaft muss abgewiesen werden (401 ohne Sitzung; 403/404 mit fremder Sitzung — der tatsächlich vorhandene Zustandscode wird geprüft, nicht erfunden).
   - **b) Nachbarschaftshilfe ohne Gruppe (M34, M23).** Aus einem eigenen veröffentlichten Beitrag eine Hilfe eröffnen; in der offenen Liste erscheint nur „Gesucht"; der Stand wird **nur** von der suchenden Person geändert; die Kontaktaufnahme ist eine **Anfrage nach M23 ohne privaten Freitext** (`AnfrageStellenZeigtAbsenderUndBezugOhneFreienText` sinngemäß) — eine öffentliche Antwort erteilt **keine** private Kontaktfreigabe; Wiederöffnen nach Abbruch ist möglich.
   - **c) Zusage belegt keine Teilnahme.** Eine Zusage (M32) allein öffnet **weder** Gruppenraum **noch** Einzelgespräch.
   - **d) RWI-Datenprüfung (E30, E29).** Bei beiden Abläufen mithilfe von `RwiDoppel.LetzteKarte` prüfen, welche Daten tatsächlich an das RWI gehen: die RWI-Karte trägt **keine personenbezogene Kennung** — kein Anzeigename, keine E-Mail, keine Konto-Kennung; **kein** RWI-Schreibweg für Zusagen, Stimmen, Gruppenbeiträge, Meldungen und private Nachrichten (diese bleiben in mys). Erwartung: `RwiDoppel.Aufrufe` entspricht genau den **veröffentlichten öffentlichen Beiträgen**, nicht den internen Vorgängen.
2. **Protokoll `docs/wp-08i-zusammenspiel.md`** (neu): Aufbau (Testdaten, Rollen, Endpunkte), jeder Prüffall mit **Beispiel und Gegenbeispiel**, Fundstellen (Testname, Datei, Zeile), Zahlen aus dem Testlauf, Ergebnis und Grenzen (Gast/abgemeldet/unbeteiligt/ausgetreten/blockiert getrennt beschreiben).
3. **`docs/08-abnahmeprotokoll.md` § 4 — nur zwei Änderungen:**
   - die **veraltete NFA-02-Zeile** richtigstellen: nicht mehr „vollständiger Schreibweg mit RWI **offen**", sondern der tatsächliche Stand aus § 1 (RWI-Schreibweg belegt, WP-08g);
   - eine **Zeile zum Zusammenspiel** aufnehmen (Beleg des neuen Prüffalls, Fundstelle im Protokoll).
   Keine weitere Änderung in § 4; § 1 bleibt **unverändert**.
4. **`README.md` § 7.1, Zeile NFA-02:** im Feld „Ziel / Beleg" die Angabe **„Belegt später"** auf den erreichten Stand setzen (belegt, WP-08g; Fundstelle im Abnahmeprotokoll). Nur diese eine Zeile.
5. **Aufräumen:** keine neuen Tabellen (die Prüffälle nutzen nur bestehende Endpunkte und Tabellen); **keine** Probecontainer, **kein** RWI-Lauf in diesem Paket. Der RWI wird **nicht** gestartet (die Prüffälle nutzen das `IRwiZugriff`-Doppel).
6. **`docs/entscheidungen.md`:** nichts ändern — Hermes führt die Datei. E-MYS-120 ist von Hermes bereits eingetragen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. **Keine** Änderung in `src/`, `db/` (kein Fachcode; die Prüffälle liegen in `tests/`). **Kein** Eingriff ins RWI-Original `~/webprojects/rwi`, kein fremdes Projekt, kein Git-Befehl.
- **Keine neue Tabelle.** Sollte ein Prüffall doch eine brauchen, gehört sie in **jeden** der Aufräum-Blöcke (`DROP … CASCADE`) in `tests/Mys.Tests/*.cs`; sonst scheitert der nächste Test am doppelten `CREATE TABLE`. Nachzählen mit `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` und gegen die Gesamtzahl der Testdateien halten.
- **Keine Zugangsdaten, keine echten Betreiberangaben** in den Dateien; Testdaten sind künstlich (Ort/Beiträge/Datum synthetisch), keine echten Namen.
- Nur Bezeichner nennen, die es wirklich gibt. Vor dem Schreiben gegen `tests/Mys.Tests/KontoEndpunkteTests.cs`, `tests/Mys.Tests/BeitragIndexierungTests.cs` (Muster `RwiDoppel`), `tests/Mys.Tests/Initiativ*EndpunktTests.cs`, `tests/Mys.Tests/TerminwahlFreigabeEndpunktTests.cs`, `tests/Mys.Tests/HilfeEndpunktTests.cs`, `tests/Mys.Tests/PrivatTests.cs`, `docs/08-abnahmeprotokoll.md` § 1 und § 4, `README.md` § 7.1/§ 7.2 prüfen.
- **Selbstnachweis:** `dotnet build Mys.slnx` **und** `dotnet test --solution Mys.slnx` selbst ausführen (eigene Prüfdatenbank, Container `mys-mys-db-1`, Port 5435; Passwort vorher per `ALTER USER mys PASSWORD …` setzen und denselben Wert in `MYS_TEST_CONNECTION` verwenden). Zahlen nennen; gegenüber dem letzten Stand (387 gesamt/387 erfolgreich) kommen die neuen Fälle hinzu.
- **Grenze dieses Pakets:** die echten Browser-, Geräte- und Personenproben (NFA-05-Personenteil, M20, M25/M26-Ernstfall, M43/M44/M46/M47/M48 im echten Browser/Gerät) und der Einbau in `buergerlobby.org` selbst (M28) bleiben **äußere Grenzen** (Bernd). Stufe 2/3 (M22, M24, M29–M31, M39–M42) ist **nicht** Teil dieses Auftrags. Ein Umbau der Anwendung ist **nicht** Teil dieses Auftrags.

### Erlaubte Änderungen

`tests/Mys.Tests/ZusammenspielTests.cs` (neu), `docs/wp-08i-zusammenspiel.md` (neu), `docs/08-abnahmeprotokoll.md` § 4 (NFA-02-Zeile richtigstellen, Zusammenspiel-Zeile aufnehmen), `README.md` § 7.1 (Zeile NFA-02), `BERICHT.md`.

### Abnahme

- Zusammenspiel-Prüffälle grün, je Fall **Beispiel und Gegenbeispiel**: Freigabe und öffentliches Ergebnis sichtbar für Gast/unbeteiligtes Konto — Zusagen, Stimmen/Summen, Gruppenraum nicht; Hilfe ohne Gruppe mit M23-Anfrage ohne Freitext; Zusage belegt keine Teilnahme; RWI-Karte **ohne** personenbezogene Kennung (E30).
- `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` grün mit eigener Prüfdatenbank (Zahlen nennen; Gesamtzahl steigt gegenüber 387).
- `docs/08-abnahmeprotokoll.md` § 4: **nur** die zwei Zeilen geändert, kein Widerspruch mehr zu § 1; § 1 unverändert. `README.md` § 7.1 nur die NFA-02-Zeile.
- RWI-Original `~/webprojects/rwi` und `~/webprojects/buergerlobby` unberührt (leerer `git status --short`); keine Probecontainer zurückgelassen.
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
