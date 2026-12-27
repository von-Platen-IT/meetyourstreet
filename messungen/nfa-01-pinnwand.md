# NFA-01 · Antwortzeit Pinnwand (WP-08a, MYS-08-01)

## Aufbau

- Messdatenbank `mys_mess` im Container `mys-mys-db-1` (Port 5435, Benutzer `mys`), Schema aus `db/mys-schema.sql`.
- Synthetischer Ort `Messort` (DE), ein synthetisches Konto, **1.000 veröffentlichte Beiträge** dieses Ortes (`zustand = 'veroeffentlicht'`, `veroeffentlicht_am` gesetzt, neueste zuerst). Angelegt per SQL in [`setup-messdb.sh`](setup-messdb.sh).
- `Mys.Api` im Release-Build auf `http://127.0.0.1:5080`, `MeetYourStreet:Heimatadresse=http://127.0.0.1:5080`, **ohne** `RwiAdresse`.
- Gemessen wird der öffentliche Aufruf `GET /api/mys/v1/beitraege?ort_id=<Ort-Guid>` (Standard-`limit=20`, erste Seite). Zeit je Lauf mit `curl -w '%{time_total}'`, zusätzlich Antwortgröße und gelieferte Beitragszahl.
- 5 Läufe, keine Wiederholung des besten Werts.

## Reproduktionsbefehl

```sh
sh messungen/messlauf.sh
```

Einzeln (bei laufender API und vorhandener `messungen/ort-id.txt`): `sh messungen/nfa-01-pinnwand.sh`.

## Rohausgabe (Auszug aus `messungen/rohausgabe.txt`)

```
=== Setup ===
Ort: 01a2b855-2a68-7009-9dfd-310a63f3b922
Veroeffentlichte Beitraege des Ortes: 1000

=== NFA-01 Pinnwand ===
Aufruf: GET http://127.0.0.1:5080/api/mys/v1/beitraege?ort_id=01a2b855-2a68-7009-9dfd-310a63f3b922 (Standard-limit=20)
Datenmenge (veroeffentlichte Beitraege des Ortes): 1000
Lauf;time_total_s;size_download_bytes;http_code;gelieferte_beitraege
1;0.223678;5062;200;20
2;0.020329;5062;200;20
3;0.030900;5062;200;20
4;0.018913;5062;200;20
5;0.019895;5062;200;20
```

## Ist-Soll-Vergleich

| Größe | Soll | Ist (Spanne) | Bewertung |
|---|---|---|---|
| mys-Anteil Pinnwand | ≤ 300 ms | 18,9–223,7 ms (Läufe 2–5: 18,9–30,9 ms; Lauf 1 Kaltstart 223,7 ms) | eingehalten |
| RWI-Aufruf | ≤ 150 ms | offen | nicht gemessen |

- Getroffene Zeilenzahl: 1.000 veröffentlichte Beiträge des Ortes in der Datenbank; der Standardaufruf liefert 20 Beiträge (erste Seite, 5.062 Bytes).
- RWI-Anteil **offen mit Grund**: Der RWI-Webdienst läuft nicht (in `docker ps` nur `rwi-postgres`). Das fremde Projekt wurde nicht gestartet und nicht geändert.

## Ehrliche Lesart

- Der Befund stützt die Aussage, dass die erste Pinnwandseite (20 von 1.000 Beiträgen) im mys-Anteil deutlich unter 300 ms liegt. Er stützt **nicht** die Zeit für das Laden aller 1.000 Beiträge (dafür wären 50 Seiten nötig) und **nicht** das Verhalten unter Last oder mit RWI-Aufruf.
- Grenze der Messung: synthetische Daten, lokale Loopback-Verbindung, kein Lasttest der fertigen Anlage. Die Messung belegt die Richtung, nicht die Endwerte.
