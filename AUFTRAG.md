# Auftrag an Zoo Code

Kennung: MYS-13-08
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-08 · RWI-Nachzug Bestand, Systemeinstellung Radius, Doppelnummern aufräumen

Rolle: **Code (Dienst, Werkzeug, Prüfungen, Doku).** Keine Änderung an `~/webprojects/rwi`
(Vertrag 2.5 steht, Arten 17–19 und 22–23 sind im Katalog). **Keine neue Tabelle, keine neue Spalte**
in mys, kein neues NuGet-Paket, keine Bibliothek, keine KI, keine Karten, kein Push-Versand.
Keine Rückfrage an den Betreiber; wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht
als `[ENT]` mit Begründung nennen. **Letztes Paket dieser Runde** — danach ist der Plan abgearbeitet.

Grundlage: Bernds Papier „Sichtbarkeit der Beiträge“ (Abschnitt „Umgebung“), Arbeitsplan
Treffpunkte (13-08), E-MYS-196/197/198 (stehen bereits in `docs/entscheidungen.md`).

**Ausgangslage (belegt):** `ort_nachbar` wird beim Import mit `entfernung_m` und `rang` gefüllt
(`src/Mys.Data/Ortskatalog/OrtsImport.cs:783`, höchstens 20 Nachbarn je Ort, Suchradius 50 km).
`GET /api/mys/v1/orte/{ortId}/nachbarn` liefert heute die ersten 20 ohne Entfernungsfilter
(`src/Mys.Web/OrteEndpunkte.cs:138/161`). `GET /api/mys/v1/meta` antwortet `{"mys":…,"rwi":…}`
(`src/Mys.Web/MetaEndpunkte.cs`). Einstellungen werden über `configuration["MeetYourStreet:…"]`
gelesen und beim Start geprüft (`src/Mys.Web/Einbau.cs:24`, Muster `Heimatadresse.Pruefe`).
Werkzeuge gibt es als Konsolenanwendungen (`tools/Mys.Umzug`, `tools/Mys.Ortskatalog`), die Abläufe
liegen in `src/Mys.Data` und sind über `tests/Mys.Tests/UmzugTests.cs` prüfbar.
`rwi_nachhol` und `rwi_knoten_nachhol` samt `NachholenAsync` sind vorhanden.

## Teil A · Systemeinstellung Nachbarschaftsradius (E-MYS-196)

1. Neue Klasse in `src/Mys.Core/` (Muster `Heimatadresse`): `Nachbarschaftsradius` mit
   `Pruefe(string? wert)`. Leer/fehlend → **8000**; ganze Zahl erlaubt **1000 bis 50000** (Meter);
   alles andere → Fehler, den der Dienst beim Start wie bei fehlender Heimatadresse verweigert
   (deutsche Meldung, Wert genannt). Der geprüfte Wert wird als Singleton bereitgestellt.
2. `src/Mys.Web/Einbau.cs`: `configuration["MeetYourStreet:Nachbarschaft:RadiusM"]` prüfen und den
   Wert in den Dienst geben. Kein Konto-Radius, keine Nutzereinstellung.
3. `GET /api/mys/v1/meta` **additiv** erweitern: `{"mys":true,"rwi":true,"nachbarschaft":{"radiusM":8000}}`.
   Die Felder `mys` und `rwi` bleiben unverändert (der Wächter vergleicht sie).
4. `GET /api/mys/v1/orte/{ortId}/nachbarn`: zusätzlich `n.entfernung_m <= Radius`; weiterhin
   höchstens 20, Ordnung `rang`. Der Radius ersetzt **nicht** die Anzeigegrenze, er schneidet ab.
5. Startübersicht „Für dich“ und Relevanzliste: **nur dort** anwenden, wo tatsächlich Nachbarorte
   herangezogen werden. Heute ist das nicht der Fall (Relevanz liest genau einen `ort_id`,
   `src/Mys.Data/PinnwandAblaeufe.cs:114`) — dann **nichts umbauen** und im Bericht belegen, welche
   Stelle den Radius liest (`grep -rn "Radius" src/`). Keine neue Ortsliste, keine neue Seite erfinden.

## Teil B · Bestandsnachzug als Werkzeug (E-MYS-197)

1. Logik in `src/Mys.Data/NachzugAblauf.cs` (prüfbar wie `UmzugAblauf`), Auswertung/Nutzung in
   `tools/Mys.Nachzug/` (`Mys.Nachzug.csproj` nach Muster `tools/Mys.Umzug`, `Program.cs` nur
   Argumente, Ausgabe, Rückgabewert). Projekt in `Mys.slnx` aufnehmen.
2. Ermittle den Bestand selbst per SQL und **nenne die Zählungen im Bericht**: veröffentlichte
   Beiträge ohne `rwi_kennung`; angenommene `kontaktanfrage` ohne `kontakt`-Verhältnis; `gruppe_mitglied`
   ohne `mitglied_von`; aktive `sperre` ohne `blockiert`; Antworten ohne `kommentar`-Verhältnis;
   Hashtag-Bezüge ohne `thema`; Verlautbarungen ohne `standort_von`. Fehlt ein Bezug, wird er über die
   vorhandenen Abläufe eingereiht (`NachholenAsync`, `rwi_nachhol`/`rwi_knoten_nachhol`).
3. Aufruf: `dotnet run --project tools/Mys.Nachzug -c Release -- [--probelauf] [--grenze N] [--art <name>]`.
   `--probelauf` zählt nur und schreibt nichts; `--grenze` Vorgabe **200** je Art; `--art` beschränkt
   auf eine Bezugsart. Ausgabe je Art eine Zeile `art;offen;eingereiht;fehler`, am Ende eine Summe.
4. **Idempotent:** ein zweiter Lauf reiht nichts Neues ein. **RWI-Ausfall ist kein Fehler:** die
   Einträge landen in der Nachhol-Liste, Rückgabewert bleibt `0`. Keine Inhalte, keine Löschungen,
   kein Widerruf im Nachzug (Widerruf gehört zum laufenden Betrieb).
5. Kein Einbau in den Dienststart, kein Timer, kein Endpunkt — der Betreiber ruft das Werkzeug auf.

## Teil C · Doppelnummern der Entscheidungen aufräumen (E-MYS-198)

1. Doppelt vergeben sind die Überschriften zu **E-MYS-141, -142, -144, -145** (je zweimal in
   `docs/entscheidungen.md`, Zeilen um 1743/1752, 1764/1771, 1789/1805, 1797/1822).
2. Je Nummer: zähle die Verweise (`grep -rn "E-MYS-1xx" --include='*.md' .`). Die Nummer bleibt bei
   dem Eintrag mit den **mehr** Verweisen; der andere wird auf die nächste freie Nummer (**ab 199**)
   umbenannt. In seiner Kopfzeile steht zusätzlich „umbenannt aus E-MYS-1xx (Doppelvergabe
   31.12.2026)“. Verweise, die inhaltlich auf den umbenannten Eintrag zeigen, werden mitgeschrieben.
3. Keine inhaltliche Änderung an den Entscheidungen, keine Nummer doppelt verwenden. Im Bericht eine
   Zeile je Umbenennung: alte Nummer, neue Nummer, Zahl der umgeschriebenen Verweise.

## Teil D · Prüfungen

1. Neu `tests/Mys.Tests/NachbarschaftsradiusTests.cs`: `Pruefe(null)`/`Pruefe("")` → 8000;
   `"1000"` und `"50000"` gültig; `"999"`, `"50001"`, `"abc"`, `"8000,5"` → Fehler mit deutscher
   Meldung. Über den Endpunkt: `GET /meta` enthält `nachbarschaft.radiusM`; `GET /orte/{id}/nachbarn`
   liefert bei Radius 8000 nur den 5-km-Nachbarn, bei 40000 beide (Testorte aus dem Ortskatalog der
   Prüf-DB oder selbst angelegte `ort`/`ort_nachbar`-Zeilen — beides zulässig, im Bericht nennen).
2. Neu `tests/Mys.Tests/NachzugTests.cs`: leerer Bestand → alle Zählungen 0, Rückgabewert 0;
   Bestand mit einer angenommenen Anfrage, einer Gruppenmitgliedschaft, einer Sperre und einer Antwort
   ohne RWI-Verhältnis → Probelauf zählt, reiht aber nichts ein; echter Lauf reiht ein; zweiter Lauf
   ändert nichts (idempotent); RWI-Ausfall (Naht wie in `TreffpunkteRwiTests.cs`) → Einträge in der
   Nachhol-Liste, Rückgabewert 0.
3. **Keine neue Tabelle** → die Aufräum-Blöcke bleiben gleich; `grep -l "DROP[[:space:]]*TABLE IF EXISTS"
   tests/Mys.Tests/*.cs | wc -l` muss vorher und nachher **63** sein.
4. `dotnet build Mys.slnx -c Release` ohne Warnung und Fehler, dann voller
   `dotnet test --solution Mys.slnx -c Release` gegen eine **frische eigene** Prüfdatenbank
   (Port 5435, Passwort per `ALTER USER` aus `~/.mys-db-pw`, kein `DROP DATABASE`); Zahl im Bericht
   nennen (Ausgangswert **599**).
5. `git -C ~/webprojects/rwi status --short` muss leer bleiben.

## Teil E · Doku

- `datastructure.md`: neuer Abschnitt **§ 61 „Nachbarschaftsradius und Bestandsnachzug“** (Einstellung,
  Grenzen, Wirkung auf `/orte/{id}/nachbarn`, Werkzeug samt Rückgabewerten, Idempotenz, kein
  Dienststart-Einbau); ORT-05 in der Tabelle fortschreiben (Einstellung jetzt vorhanden, `[ENT]`).
- `docs/01-mys-schnittstelle.md`: `meta.nachbarschaft.radiusM` additiv; das Werkzeug ist **kein**
  Endpunkt (ein Satz genügt).
- `README.md`: Einstellung in der Betriebstabelle (Name, Vorgabe 8000, Bereich 1000–50000) und eine
  Neuerungen-Zeile für 13-08.
- `docs/entscheidungen.md`: **E-MYS-196/197/198 stehen schon** (von Hermes geschrieben) — nicht
  doppelt anlegen, nur die Umbenennungen aus Teil C eintragen. Neue Entscheidungen dieses Pakets
  bekommen die nächste freie Nummer (**ab 203**), mit Datum, Frage, Wahl, Begründung, verworfener
  Alternative.
- In `datastructure.md`, `README.md`, `docs/01` das `[ENT]` setzen, wo E-MYS-196/197 gelten.

## Teil F · Bericht

Köpfe (`Kennung`, `Status: FERTIG`), Ergebnis je Teil A–E, **Zählungen des Nachzugs**, Umbenennungen
aus Teil C mit Verweiszahl, geänderte Dateien, Belegzeilen (`src/Mys.Core/Nachbarschaftsradius.cs`,
`src/Mys.Data/NachzugAblauf.cs`, `tools/Mys.Nachzug/Program.cs`, `grep -n "nachbarschaft" src/Mys.Web/MetaEndpunkte.cs`),
`[ENT]`-Liste, fehlende Nachweise.
