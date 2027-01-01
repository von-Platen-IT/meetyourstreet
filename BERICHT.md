# Rueckmeldung von Zoo Code

Kennung: MYS-12-31
Status: FERTIG

## Auftrag

WP-12-31 · Fähigkeiten und Leihangebote, Teil 1: Datenstruktur und Dienst

Der vollstaendige Auftrag steht in AUFTRAG.md (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in docs/entscheidungen.md als E-MYS-175.

## Umsetzung

- `db/mys-schema.sql` Z. 574–588: Tabelle `leihangebot` (nach `zusage`, vor `termin`) mit Kopfkommentar, allen Spalten/CHECKs und Index `ix_leihangebot_offen` (Z. 588). Keine Spalte in `beitrag`, `konto` oder `ort`.
- `src/Mys.Data/LeihangebotRepository.cs` (neu): `AnlegenAsync` Z. 48 (`ON CONFLICT (beitrag_id) DO NOTHING`, bestehende Zeile zurück), `LesenAsync` Z. 91, `ZurueckziehenAsync` Z. 102 (nur eigenes, `stand='angeboten'`, idempotent), `OffeneListeAsync` Z. 132 (nur `angeboten`, veröffentlichte Beiträge, `art`/`ort`/`suche` als Parameter, Ausblendung + Sperre wie Pinnwand Z. 481/489, Anzeigename mit Rückfall „Unbekannt", keine fremde Konto-Kennung).
- `src/Mys.Data/LeihangebotAblaeufe.cs` (neu): `AnlegenAsync` Z. 51 (NichtGefunden / KeinRecht / Ungueltig / Erfolg mit Neu), `ZurueckziehenAsync` Z. 91 (NichtGefunden / KeinRecht / Erfolg, bereits zurückgezogen = Erfolg).
- `src/Mys.Web/LeihangeboteEndpunkte.cs` (neu): Gruppe mit `no-store`, jede Route `SitzungFilter`; Routen Z. 39 `POST /beitraege/{beitragId:guid}/leihangebot`, Z. 41 `DELETE /leihangebote/{leihangebotId:guid}`, Z. 43 `GET /leihangebote`; `DarfSchreiben` → `403 nicht_bestaetigt`; `400 eingabe` („Die Art ist unbekannt." / „Der Gegenstand muss 3 bis 80 Zeichen haben."), `403 kein_recht`, `404 beitrag_nicht_gefunden` / `leihangebot_nicht_gefunden`; `201`/`200`/`204`.
- `src/Mys.Web/DependencyInjection.cs` Z. 65: `LeihangeboteEndpunkte.Map(endpoints);` neben `HilfeEndpunkte.Map`.
- Aufräum-Listen: `leihangebot` vor `beitrag` in allen 56 Prüfdateien; `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **56**, `grep -l "leihangebot" tests/Mys.Tests/*.cs | wc -l` = **56** (vorher 56/0).
- `tests/Mys.Tests/LeihangebotEndpunktTests.cs` (neu), acht Fälle: Z. 265 (a/b Anlegen, zweiter POST, keine Konto-Kennung), Z. 301 (c Gast 401 auf allen drei Wegen), Z. 324 (d fremder Beitrag 403, unbekannter 404), Z. 347 (e `art=werkzeug` 400, `gegenstand=ab` 400, 81 Zeichen 400, `art=werkzeug` in Liste 400), Z. 376 (f DELETE 204, nicht mehr in Liste, zweites DELETE 204, unbekannt 404), Z. 407 (g fremdes DELETE 403, Angebot bleibt), Z. 431 (h `suche`/`ort`/`art`, ausgeblendeter Beitrag und blockierter Verfasser fehlen, Gegenprobe anderes Konto), Z. 500 (kein RWI-Feld).
- Doku: `datastructure.md` Z. 1103 (§ 58), `docs/01-mys-schnittstelle.md` Z. 94–96 (drei Endpunktzeilen), `uistructure.md` Z. 1022 (eine Zeile an A12), `README.md` Z. 237 (`**12-31** … (gebaut)` angehängt, `12-30` unverändert).

## Pruefung

- `dotnet build Mys.slnx -c Release`: **0 Warnungen, 0 Fehler**.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in frischer Prüfdatenbank `mys_test_1231_voll2` (Container `mys-mys-db-1`, Port 5435): **545 gesamt, 545 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (10m 32s). Rechnung: 537 + 8 neue = 545.
- Gegenproben (in den Prüffällen belegt): ohne Sitzung `401` auf allen drei Wegen; fremder Anbieter `403` und Angebot unverändert in der Liste; zurückgezogenes Angebot nicht in der Liste; ausgeblendeter und blockierter Verfasser nicht in der Liste (Gegenprobe anderes Konto sieht den blockierten Verfasser weiter); `suche` ohne Treffer → leere Liste `200`; keine Antwort enthält eine fremde Konto-Kennung (Test prüft `anbietendeKontoId`, `kontoId` und die Konto-UUID).

## Hinweise

- Für die Prüfdatenbank wurde eine eigene Rolle `mys_pruef` im Container `mys-mys-db-1` angelegt, weil `POSTGRES_PASSWORD` im Container leer ist; die Rolle `mys` und die übrigen Datenbanken blieben unberührt.
- `src/Mys.Web/wwwroot/**` (auch `sw.js` bleibt `v24`), `BeitragRepository`/`TerminRepository`, `src/Mys.Core/Rwi/**`, `scripts/`, `docs/entscheidungen.md` und `AUFTRAG.md` wurden nicht geändert.
