# Rückmeldung von Zoo Code

Kennung: MYS-12-05
Status: FERTIG

## Auftrag

WP-12-05: Wortwahl der Oberfläche („Aushang" → „Beitrag", rein textlich) — Doku zuerst
(`uistructure.md` § 1.1, `README.md` § 1.8 Z. 214–217, `docs/01` nur Vorgangsbezeichnung), dann 21
sichtbare Stellen in `schreiben.html`, `beitrag.html`, `termine.html`, `index.html`,
`initiative.html`, `gespraeche.html`, `schreiben.js`, `beitrag.js`, `FASSUNG = 'v9'` in `sw.js`,
neue Prüfdatei `tests/Mys.Tests/WortwahlTests.cs` und die betroffenen Prüfungen in
`OberflaecheTests.cs`. Kein Eingriff in Schema, Datenzugriff oder Endpunkte; Aufräum-Blöcke bleiben
47. Einzelheiten in `AUFTRAG.md` (Kennung MYS-12-05). Nicht in diesem Paket: RWI-Anbindung (12-06),
Verlauf mit inline-Antworten (12-07).

## Umsetzung (16 Dateien: 15 geändert, 1 neu)

**Doku**
- `uistructure.md` Z. 3 (Fassung 0.29), Z. 34 (Satz „Umgesetzt in der Oberfläche mit `MYS-12-05` …").
- `README.md` Z. 3 (Fassung 0.11), Z. 217 (Halbsatz „— umgesetzt mit `MYS-12-05` …").
- `docs/01-mys-schnittstelle.md` Z. 3 (Fassung 0.23), Z. 25, 95, 116 (nur Vorgangsbezeichnung).

**Oberfläche**
- `schreiben.html` Z. 6, 24, 45, 64, 79, 88, 145, 244.
- `beitrag.html` Z. 211; `termine.html` Z. 125; `index.html` Z. 204, 236; `initiative.html` Z. 79, 93;
  `gespraeche.html` Z. 80, 103.
- `schreiben.js` Z. 1, 368, 450; `beitrag.js` Z. 447, 866.
- `sw.js` Z. 9: `FASSUNG = 'v9'`.

**Dienst (sichtbare Sätze, gemäß Auftrag mitgenommen)**
- `src/Mys.Web/KontaktEndpunkte.cs` Z. 142: „Zu einem eigenen Beitrag ist keine Kontaktanfrage noetig."
- `src/Mys.Web/BeitragEndpunkte.cs` Z. 122: „Ein Beitrag erfordert eine bestaetigte Ortszugehoerigkeit."

**Prüfungen**
- `tests/Mys.Tests/WortwahlTests.cs` neu: `KeinStufe1WortInDenSeiten`, `KeinStufe1WortInDenSkripten`,
  `GegenprobeNeuesWortIstDa` (Muster `OberflaecheTests.cs`, gleiche `TestAnwendung`/`MitCookie`-Helfer;
  kein `DROP`-Block, da keine Tabelle angelegt wird).
- `tests/Mys.Tests/OberflaecheTests.cs` Z. 273, 866, 919, 921, 1157, 1192, 1205, 1213/1218
  (`SwFassungIstV9`, `'v9'`), 1321.

## Belege

- `grep -rn "Aushang\|Pinnwand" src/Mys.Web/wwwroot --include=*.html --include=*.js` → **0 Treffer**
  (keine Pinnwand-Reste vorhanden).
- `grep -n "var FASSUNG" src/Mys.Web/wwwroot/sw.js` → `9:var FASSUNG = 'v9';`.
- `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` → **47** (unverändert).
- `dotnet build Mys.slnx` → **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (`mys_test_zoo2`, Port 5435) →
  **427 gesamt, 427 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (6m 57s).

## Eigene Entscheidungen `[ENT]`

- Die zwei sichtbaren Fehlersätze in `KontaktEndpunkte.cs` Z. 142 und `BeitragEndpunkte.cs` Z. 122
  wurden mitgenommen, weil der Auftrag sichtbare Sätze des Dienstes ausdrücklich einschließt;
  Kommentare, XML-Doku und Bezeichner (`PinnwandVor`, `PinnwandAsync` usw.) blieben unverändert.
- `WortwahlTests.cs` enthält bewusst keinen `DROP`-Block, damit die Zählung 47 erhalten bleibt.
- Testdaten und Kommentare in `tests/Mys.Tests/*.cs` (z. B. „Ein Aushang fuer den Ort.") blieben
  unverändert.
