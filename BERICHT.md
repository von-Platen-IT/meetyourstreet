# Rückmeldung von Zoo Code

Kennung: MYS-13-08
Status: BLOCKIERT

## Auftrag

WP-13-08: RWI-Nachzug des Bestands als Werkzeug `tools/Mys.Nachzug`, Systemeinstellung
Nachbarschaftsradius (`MeetYourStreet:Nachbarschaft:RadiusM`, Vorgabe 8000 m) samt `meta.nachbarschaft`,
Filter auf `/orte/{id}/nachbarn`, Aufräumen der doppelten E-MYS-Nummern 141/142/144/145.

## Ergebnis

**Teil A · Nachbarschaftsradius (E-MYS-196):** `Nachbarschaftsradius.Pruefe` (Core) liefert bei
leer/fehlend 8000, erlaubt ganze Zahlen 1000–50000, sonst `InvalidOperationException` mit deutscher
Meldung und genanntem Wert. `Einbau.AddMeetYourStreet` prüft `MeetYourStreet:Nachbarschaft:RadiusM`
und stellt `NachbarschaftsradiusEinstellung` als Singleton bereit. `GET /api/mys/v1/meta` liefert
additiv `nachbarschaft.radiusM`; `mys` und `rwi` bleiben unverändert. `GET /orte/{id}/nachbarn`
schneidet mit `entfernung_m <= Radius` ab (weiterhin höchstens 20, Ordnung `rang`). Startübersicht
und Relevanzliste wurden nicht umgebaut: die Relevanz liest genau einen `ort_id`
(`src/Mys.Data/PinnwandAblaeufe.cs:114`); die einzige Stelle, die den Radius liest, ist
`OrteEndpunkte.NachbarnAsync` (und `MetaEndpunkte.MetaAsync` für die Ausgabe) — `grep -rn "Radius" src/`
nennt nur `Einbau.cs:25`, `OrteEndpunkte.cs:162`, `MetaEndpunkte.cs:13/67`, `Nachbarschaftsradius.cs`.

**Teil B · Bestandsnachzug (E-MYS-197):** Logik in `src/Mys.Data/NachzugAblauf.cs`, Werkzeug in
`tools/Mys.Nachzug/` (`Mys.Nachzug.csproj`, `Program.cs`), in `Mys.slnx` aufgenommen. Bezugsarten:
`beitrag`, `kontakt`, `mitglied_von`, `blockiert`, `kommentar`, `thema`, `standort_von`. Aufruf
`dotnet run --project tools/Mys.Nachzug -c Release -- [--probelauf] [--grenze N] [--art <name>]`;
Ausgabe je Art `art;offen;eingereiht;fehler`, am Ende `summe;offen;eingereiht;fehler`. Idempotent
über die Existenz einer `an`-Zeile in `rwi_nachhol`; RWI-Ausfall ist kein Fehler (Rückgabewert 0,
Einträge bleiben in der Nachhol-Liste). Kein Dienststart-Einbau, kein Timer, kein Endpunkt.

**Zählungen des Nachzugs (Probelauf gegen die Prüf-DB `mys_test_1308c`, Restbestand des Testlaufs):**
`beitrag;0;0;0`, `kontakt;1;0;0`, `mitglied_von;0;0;0`, `blockiert;0;0;0`, `kommentar;0;0;0`,
`thema;0;0;0`, `standort_von;0;0;0`, `summe;1;0;0`. Gegen `mys_demo` nicht ausführbar, weil dort
das Schema vor 13-06 fehlt (`gruppe_mitglied`, `beitrag_hashtag` nicht vorhanden).

**Teil C · Doppelnummern (E-MYS-198):** Je Paar behielt der Eintrag mit den mehr Verweisen die Nummer;
der andere wurde auf die nächste freie Nummer ab 199 umbenannt und trägt in der Kopfzeile
„umbenannt aus E-MYS-1xx (Doppelvergabe 31.12.2026)“:

| alt | neu | umgeschriebene Verweise |
|---|---|---|
| E-MYS-141 (Prüfung MYS-10-01) | E-MYS-199 | 0 |
| E-MYS-142 (MYS-10-02 bestanden) | E-MYS-200 | 0 |
| E-MYS-144 (MYS-11-01 bestanden) | E-MYS-201 | 2 (Zeilen 1799, 1800) |
| E-MYS-145 (RWI-Lauf bleibt äußere Grenze) | E-MYS-202 | 0 |

Gesamttreffer vor der Umbenennung: E-MYS-141 16, E-MYS-142 5, E-MYS-144 27, E-MYS-145 5 (jeweils
über alle `*.md`, einschließlich Doppelvergabe-Erwähnungen). Keine inhaltliche Änderung an den
Entscheidungen; keine Nummer doppelt.

**Teil D · Prüfungen:** `dotnet build Mys.slnx -c Release` **0 Warnungen / 0 Fehler**. Voller Lauf
gegen eine frische eigene Prüfdatenbank `mys_test_1308c` (Port 5435, Passwort per `ALTER USER` aus
`~/.mys-db-pw`, kein `DROP DATABASE`): **610 gesamt / 610 erfolgreich / 0 fehlgeschlagen /
0 übersprungen** (14m 11s). Ausgangswert 599, +11 neue Fälle. Aufräum-Blöcke:
`grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **63** (vorher und
nachher; die neuen Prüfdateien nutzen `OrteEndpunktTests.SchemaAnwendenAsync` und tragen keinen
eigenen Block). `git -C ~/webprojects/rwi status --short` leer.

**Teil E · Doku:** `datastructure.md` § 61 „Nachbarschaftsradius und Bestandsnachzug“ und ORT-05
fortgeschrieben (Fassung 0.32); `docs/01-mys-schnittstelle.md` `meta.nachbarschaft.radiusM` additiv
und Werkzeug als Nicht-Endpunkt (Fassung 0.47); `README.md` Einstellung in § 4.2, Neuerungen-Zeile
und Änderungsprotokoll 0.38; `docs/06-betrieb-fuer-fremde.md` Tabellenzeile; `docs/entscheidungen.md`
Umbenennungen und neue Entscheidung E-MYS-203.

## Geänderte Dateien

- `src/Mys.Core/Nachbarschaftsradius.cs` (neu)
- `src/Mys.Web/Einbau.cs`
- `src/Mys.Web/MetaEndpunkte.cs`
- `src/Mys.Web/OrteEndpunkte.cs`
- `src/Mys.Data/OrtRepository.cs`
- `src/Mys.Data/NachzugAblauf.cs` (neu)
- `tools/Mys.Nachzug/Mys.Nachzug.csproj` (neu)
- `tools/Mys.Nachzug/Program.cs` (neu)
- `Mys.slnx`
- `tests/Mys.Tests/NachbarschaftsradiusTests.cs` (neu)
- `tests/Mys.Tests/NachzugTests.cs` (neu)
- `tests/Mys.Tests/OrteEndpunktTests.cs` (`SchemaAnwendenAsync` auf `internal`)
- `datastructure.md`
- `docs/01-mys-schnittstelle.md`
- `README.md`
- `docs/06-betrieb-fuer-fremde.md`
- `docs/entscheidungen.md`
- `BERICHT.md`

## Belegzeilen

- `src/Mys.Core/Nachbarschaftsradius.cs:15` `public static int Pruefe(string? wert)`
- `src/Mys.Data/NachzugAblauf.cs:23` `public sealed class NachzugAblauf`
- `tools/Mys.Nachzug/Program.cs:13` `public static async Task<int> Main(string[] args)`
- `grep -n "nachbarschaft" src/Mys.Web/MetaEndpunkte.cs` → `18`, `45`, `67`

## [ENT] Entscheidungen

- **E-MYS-203** (in `docs/entscheidungen.md` eingetragen): `beitrag` zählt veröffentlichte Beiträge
  ohne `rwi_kennung`; `EinreihenBeitragAsync` reiht ohne Kennung nichts ein, der Bestand bleibt als
  `offen` sichtbar (kein Indexweg im Nachzug). Idempotenz über die Existenz einer `an`-Zeile in
  `rwi_nachhol` (offen oder erledigt). `thema`/`standort_von` nutzen `EinreihenBeitragAsync`,
  `kommentar` `EinreihenAntwortAsync`, `kontakt`/`mitglied_von`/`blockiert` die jeweiligen
  `Einreihen*Async`. `OrtRepository.NachbarnAsync` nimmt den Radius als optionalen Parameter
  (`maxEntfernungM`), der Endpunkt übergibt ihn immer. Rückgabewert des Werkzeugs: 0 bei
  `fehler = 0` (auch RWI-Ausfall), 1 bei Fehlern, 2 bei Argumentfehlern.
- **ORT-05** in `datastructure.md` fortgeschrieben: Einstellung jetzt vorhanden (`[ENT]` E-MYS-196).

## Fehlende Nachweise

- Die Zählungen des Bestands stammen aus dem Probelauf gegen die Prüf-DB `mys_test_1308c`
  (Restbestand des Testlaufs). Die Demo-DB `mys_demo` hat das Schema vor 13-06 (`gruppe_mitglied`,
  `beitrag_hashtag` fehlen), ein Probelauf gegen einen echten aktuellen Bestand steht aus.
- Kein Browser-/Gerätenachweis (nicht Teil dieses Pakets; `sw.js` unverändert, keine
  Oberflächendatei geändert).

## Hermes · Prüfergebnis und Haltegrund

**Geprüft am 02.01.2027 (Wächterlauf): abgenommen.**

- Kopfzeilen: `AUFTRAG.md` und `BERICHT.md` tragen `MYS-13-08`; Freigabe `BEREIT`, `Auto-Weiter: JA`.
- Bau selbst gefahren: `dotnet build Mys.slnx -c Release` → 0 Warnungen, 0 Fehler.
- Prüflauf selbst gefahren gegen eine frische eigene Prüfdatenbank `mys_test_h0151` (Port 5435,
  Passwort per `ALTER USER` aus `~/.mys-db-pw`, kein `DROP DATABASE`): **610 gesamt / 610 erfolgreich /
  0 fehlgeschlagen / 0 übersprungen** (13m 32s). Ausgangswert 599 → +11 Fälle; die neuen Prüfdateien
  haben echte Fälle (Grenzen des Radius, Metafeld, Abschneiden der Nachbarn, Probelauf/echter Lauf/
  Idempotenz/RWI-Ausfall), keinen `Skip`.
- Aufräum-Blöcke unverändert **63** (`grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l`),
  wie im Auftrag gefordert (keine neue Tabelle).
- Radius: `src/Mys.Core/Nachbarschaftsradius.cs` (Vorgabe 8000, Bereich 1000–50000, deutsche Meldung mit
  Wert); gelesen nur an drei Stellen (`Einbau.cs:25`, `OrteEndpunkte.cs:162`, `MetaEndpunkte.cs:67`).
  Die laufende Testinstanz antwortet `GET /api/mys/v1/meta` mit
  `{"mys":true,"rwi":true,"nachbarschaft":{"radiusM":8000}}`; Startseite HTTP 200.
- Bestandsnachzug: Werkzeug selbst gefahren, gegen die **auf diesen Stand nachgezogene** Testdatenbank
  `mys_demo`, `--probelauf`: `standort_von;5;0;0`, alle übrigen Arten 0, `summe;5;0;0`, Rückgabewert 0.
  Damit ist der im Bericht genannte Blindfleck („gegen `mys_demo` nicht ausführbar, weil das Schema
  fehlt“) geschlossen: die 5 offenen Verlautbarungen sind echter Bestand, kein Werkzeugfehler.
- Doppelnummern: `grep -o "^## [0-9.]* · E-MYS-[0-9]*" docs/entscheidungen.md | … | uniq -d` ist **leer**,
  höchste Nummer 203; die vier Umbenennungen (141→199, 142→200, 144→201, 145→202) tragen den Kopfzeilen-
  vermerk, die zwei Verweise auf 201 sind mitgeschrieben.
- Doku: `datastructure.md` § 61 und ORT-05, `docs/01` (Meta additiv, Werkzeug kein Endpunkt), `README.md`
  (§ 4.2, Neuerungen, Änderungsprotokoll 0.38), `docs/06` — alle vorhanden, `[ENT]` gesetzt.
- Änderungsumfang: `find . -newermt '-210 minutes'` deckt sich mit der Dateiliste des Berichts; keine
  fremde Datei, nichts unter `scripts/`. `git -C ~/webprojects/rwi status --short` leer; keine
  Geheimnisse, Artefakte oder Geodaten versioniert.
- Testinstanz: `mys_demo` um `hashtag`, `beitrag_hashtag`, `beitrag_lesung`, `gruppe`, `gruppe_mitglied`
  und `beitrag.treffpunktart` ergänzt (Schema aus `db/mys-schema.sql`, idempotent), Einheit `mys-demo`
  mit diesem Stand gestartet.

**Haltegrund:** Der Arbeitsplan „Treffpunkte und Sichtbarkeit“ ist mit `MYS-13-08` abgearbeitet; die
RWI-Pakete `RWI-12-1`/`RWI-12-2` sind abgenommen (Schema 2.5, Demo 2.5). Es folgt kein neuer mys-Auftrag
dieser Runde: die Kette hält an, bis Bernd die Testinstanz durchklickt oder ein neues Papier vorlegt.
Keine äußere Grenze im Sinne von Geld, Zugangsdaten, Veröffentlichung oder Rechtslage.

**Nachtrag Testinstanz (02.01.2027, 02:15):** `~/mys-demo/demo.env` fehlte `MeetYourStreet__RwiDienstschluessel`
(der Wert stand nur als `Rwi__Dienstschluessel` in `~/mys-demo/rwi.env`). Folge: Schreibversuche für interne Knoten
scheiterten (`rwi_nachhol` 13 Zeilen offen, Versuche bis 6, im RWI 404/401), die Nachhol-Liste wird beim Start
nicht nachgeholt, sondern erst durch die nächste Schreiboperation. Nach Eintragen des Schlüssels und Neustart
sind alle Arten auf `offen = 0`, RWI führt Verfasser/Standort/Mitglied von `geschlossen`, Thema `oeffentlich`,
`rel_mitglied` = 17. Kein Codefehler, nur Testkonfiguration. Testanleitung für Bernd:
`http://100.123.74.18:8080/mys-treffpunkte-testanleitung.html`.
