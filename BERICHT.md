# Rueckmeldung von Zoo Code

Kennung: MYS-12-30
Status: FERTIG

## Auftrag

WP-12-30 · Ungelesen am eigenen Ort, Teil 2: Anzeige in „Für dich"

Der vollstaendige Auftrag steht in AUFTRAG.md (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in docs/entscheidungen.md als E-MYS-174.

## Umsetzung

- `src/Mys.Web/wwwroot/index.html` Z. 171–176: Hinweiszeile direkt unter `<h2 class="h5">Regionale Neuigkeiten</h2>` (Z. 170), nur bei `ungelesenAmOrt > 0` (`<template x-if="ungelesenAmOrt > 0">`, `alert alert-info d-flex …`), Text „… neue Beiträge seit deinem letzten Besuch in …", Knopf „Alles als gelesen markieren" (`@click="alsGelesenMarkieren()"`).
- `src/Mys.Web/wwwroot/app.js` Z. 382–383: Zustand `ungelesenAmOrt: 0`, `ungelesenSeit: null`.
- `src/Mys.Web/wwwroot/app.js` Z. 843–866: `ladeUngelesen()` — ohne `ort`/`konto` sofort 0; `GET …/orte/{ort_id}/ungelesen` mit `credentials: 'same-origin'`; bei `200` `anzahl`/`seit` übernehmen; bei `401`/`404`/Netzfehler still 0/null.
- `src/Mys.Web/wwwroot/app.js` Z. 868–884: `alsGelesenMarkieren()` — `POST …/gelesen` mit `credentials: 'same-origin'`; bei `204` `ungelesenAmOrt = 0`, `ungelesenSeit` auf jetzt; sonst nichts.
- Einbindung: `app.js` Z. 432 (in `init()` nach `beitraegeLaden`), Z. 571 (in `abgleichLaden` nach `beitraegeLaden`, also bei `mys:abgleich`), Z. 899 (in `ortWaehlen` nach `beitraegeLaden`). Kein Rendern, kein Intervall.
- `src/Mys.Web/wwwroot/sw.js` Z. 9: `var FASSUNG = 'v24';` (bestätigt per `grep -n "var FASSUNG" src/Mys.Web/wwwroot/sw.js` → `9:var FASSUNG = 'v24';`).
- `uistructure.md` Z. 1021 (A12 „Ungelesen am Ort"): Anzeige gebaut mit `MYS-12-30` fortgeschrieben (Hinweiszeile über der Liste, Knopf setzt `POST …/gelesen`, Zahl nur Anzeige, kein Zähler für andere, kein „zuletzt online").
- `uistructure.md` Z. 478 (UI-02): hinten angefügt `eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-30):` mit selbst berechneten SHA-256: `index.html` `948b8a862d9a3ba429b55a0f226536861ccee5fbd47172b3fa9dec23d4a1cbe9`, `app.js` `58ac449fdb81c49dcd75e1d259c78fba6794fb9f6097ef3ef6036857a9170df2`, `sw.js` Fassung `v24` `a37ffaca449b580f81a90f57c696eb0ec00b101359326e1d5c87d9cbfd795db3`.
- `README.md` Z. 237 (§ 1.8 Paketliste): `12-29` auf „(gebaut)" gekürzt, `**12-30** Ungelesen am eigenen Ort, Teil 2: Anzeige in „Für dich" (gebaut)` angehängt.
- `tests/Mys.Tests/OberflaecheTests.cs` Z. 1225, 1574, 1606, 1626: `v23` → `v24`; Z. 1629–1640: neue Prüfmethode `UngelesenAmOrtZeigtHinweisUndRuftDienst` (`GET /` enthält `ungelesenAmOrt`; `GET /app.js` enthält `/ungelesen` und `/gelesen`).
- Zusätzlich nötig (Fassungserhöhung): `tests/Mys.Tests/VerlaufOberflaecheTests.cs` Z. 154 (`'v23'` → `'v24'`) und `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs` Z. 144 (`var FASSUNG = 'v23';` → `'v24'`), sonst schlugen beide `ServiceWorkerTraegtFassungV18` fehl.
- Redaktion: `docs/entscheidungen.md` nicht geändert; bestätigt, dass der Abschnitt in `datastructure.md` als § 57 steht (Beleg „§ 56" in E-MYS-173 damit erledigt).

## Pruefung

- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in eigener, frischer Prüfdatenbank `mys_test_h1202` (Container `mys-mys-db-1`, Port 5435, Schema aus `db/mys-schema.sql`): **537 gesamt, 537 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (10m 03s). Rechnung: 536 bisher + 1 neue Prüfmethode = 537.
- Zwischenlauf vor der Nachbesserung: 537 gesamt, 2 fehlgeschlagen (die beiden weiteren `v23`-Prüfungen), danach behoben und voller Lauf grün.
- Gegenprobe: Anzeige nur bei `ungelesenAmOrt > 0` (`x-if`); `401`/`404`/Netzfehler setzen still `0`/`null` (kein Fehlerbanner, kein `console.error`); ohne Sitzung (`!this.konto`) bleibt `ungelesenAmOrt` 0; Zahl kommt nur aus der Dienstantwort, nicht aus der Beitragsliste.

## Hinweise

- Abweichung vom Auftrag: zwei weitere `v23`-Prüfungen außerhalb von `OberflaecheTests.cs` mussten auf `v24` gezogen werden (siehe oben), weil die Fassungserhöhung sie sonst rot macht.
- `ladeAlles` existiert in `app.js` nicht; die Einbindung erfolgte an den tatsächlichen Stellen (`init`, `ortWaehlen`, `abgleichLaden`).
- Prüfdatenbanken `mys_test_h1201` (leer, ungenutzt) und `mys_test_h1202` verbleiben im Container; das Passwort des Users `mys` im Prüfcontainer wurde für den Lauf auf einen temporären Wert gesetzt.
