# MeetYourStreet · Ortsimport-Protokoll

**Datum:** 26.12.2026 · **Werkzeug:** `tools/Mys.Ortskatalog` · **Datenbank:** eigene Prüfdatenbank `mys_test` (Container `mys-db`, Port 5435) · **Rolle:** Datenhaltung

Keine Zugangsdaten in diesem Protokoll. Die Quelldateien liegen außerhalb des Repositorys in `.geodaten/` (nicht eingecheckt).

## 1. Quellen und Prüfsummen

| Land | Quelle | Datei | SHA-256 |
|---|---|---|---|
| DE | `https://download.geonames.org/export/dump/DE.zip` | `.geodaten/DE-dump.zip` | `c3e89e78465e307ab9cbf6c864729b008a464357f385a81f020fc384ccf6e9bf` |
| DE | `https://download.geonames.org/export/zip/DE.zip` | `.geodaten/DE-zip.zip` | `ede639003c559d9b1b9bb94cc9859cc44984968c54d0d8247b4bab57f97c107e` |
| AT | `https://download.geonames.org/export/dump/AT.zip` | `.geodaten/AT-dump.zip` | `b1320015bc11f0b88193be7dc182b9709078a4ce4e180565fcf5bc5c5539f40c` |
| AT | `https://download.geonames.org/export/zip/AT.zip` | `.geodaten/AT-zip.zip` | `2184e7b1187c05210fd23a347b75c1630984f2e7618917599550e48ac6cfd471` |

Die SHA-256-Werte werden als `quell_fassung` gespeichert. Lizenz: geonames.org, CC BY 4.0.

## 2. Aufruf

```
MYS_CONNECTION="<Verbindungszeichenfolge>" \
  dotnet run --project tools/Mys.Ortskatalog -- \
  --land DE --dump .geodaten/DE-dump.zip --zip .geodaten/DE-zip.zip --schema
```

`--schema` wendet `db/mys-schema.sql` ausdrücklich an; der Dienststart wendet kein Schema an. Die Verbindungszeichenfolge kommt aus der Umgebungsvariable `MYS_CONNECTION` (alternativ `--connection-env NAME`).

## 3. Lauf 1: Deutschland (DE)

- Gelesen: 222.364 dump-Zeilen (8 Zeilen ohne Objekttyp übersprungen: 7 `S`, 1 `L`), 23.296 zip-Zeilen.
- Ergebnis: 222.364 neue Orte, 222.364 neue `ort_quelle`-Zeilen, 0 mehrdeutige dump-Zeilen, 0 deaktivierte Orte.
- `ort_plz`: 23.295 Zeilen (12.506 `automatisch`, 10.789 `offen`), 0 deaktiviert. Eine zip-Zeile war ein Duplikat desselben Quellschlüssels.
- `ort_nachbar`: 4.445.336 Zeilen (je Ort höchstens 20, innerhalb `umkreis_m`, Rang stabil nach Entfernung, dann `nachbar_ort_id`).
- Dauer: ca. 5 Minuten (erster Lauf, nicht sekundengenau protokolliert).

## 4. Lauf 2: Deutschland erneut (Wiederholbarkeit)

- Gelesen: dieselben Dateien und Prüfsummen.
- Ergebnis: 0 neue Orte, 0 neue `ort_quelle`-Zeilen, 0 neue `ort_plz`-Zeilen, 0 deaktivierte Orte, 0 deaktivierte `ort_plz`-Zeilen; 222.364 aktualisierte Orte, 23.295 aktualisierte `ort_plz`-Zeilen; 4.445.336 `ort_nachbar`-Zeilen.
- Dauer: 352,5 s.
- `ort_id` blieb stabil; keine Nachbardubletten.

## 5. Lauf 3: Österreich (AT) ohne Codeänderung

- Gelesen: 52.920 dump-Zeilen (1 Zeile ohne Objekttyp übersprungen), 18.890 zip-Zeilen.
- Ergebnis: 52.920 neue Orte, 52.920 neue `ort_quelle`-Zeilen, 0 deaktivierte Orte; 18.706 neue `ort_plz`-Zeilen, alle `offen` (Hinweis `Verwaltungscode unbekannt: 01`), weil für AT noch keine versionierte Verwaltungscode-Datendatei vorliegt (ORT-09). Die PLZ-Quelle legte keinen Ort an.
- `ort_nachbar`: 1.057.953 Zeilen für AT; die DE-Daten blieben unverändert (222.364 aktive DE-Orte, 23.295 DE-`ort_plz`-Zeilen).
- Dauer: 50,6 s.

## 6. Stichproben (DE)

| Prüfung | Ergebnis |
|---|---|
| PLZ `41849` → Ort | `Wassenberg`, `geonames_id 2813786`, `P/PPL`, `zuordnung_status = automatisch` |
| `Orsbeck` (`2857049`, `P/PPL`) | als eigener Ort vorhanden und aktiv; **nicht** der PLZ `41849` zugeordnet |
| `6557548` (`A/ADM4`) | als Ort vorhanden, **nicht** als PLZ-Ort verwendet |
| `13657485` (`S/FRM`) | als Ort vorhanden, **nicht** als PLZ-Ort verwendet |
| PLZ-Zeilen gesamt | 23.295 (≥ 8.000) |

## 7. Hinweise und Grenzen

- 8 dump-Zeilen (7 `S`, 1 `L`) nennen in der Quelle keinen `feature_code`; sie werden nicht als Ort übernommen und im Werkzeug gesondert gezählt. `feature_code` bleibt laut `datastructure.md` § 3 ein Pflichtfeld.
- Für AT fehlt die länderspezifische Verwaltungscode-Datendatei; die Zuordnung bleibt deshalb offen und überprüfbar. Es wurden keine Zuordnungen programmiert oder geraten.
- Die Nachbarberechnung ist der letzte Verarbeitungsschritt; sie ersetzt `ort_nachbar` je Ort vollständig.
- Der Import ist atomar (eine Transaktion); bei einem Fehler bleibt der alte Stand erhalten.
