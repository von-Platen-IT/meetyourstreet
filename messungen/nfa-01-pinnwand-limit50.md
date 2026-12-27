# NFA-01 · Pinnwand mit größter zulässiger Seite (WP-08b, MYS-08-02)

## Aufbau

- Messdatenbank `mys_mess` im Container `mys-mys-db-1` (Port 5435, Benutzer `mys`), Schema aus `db/mys-schema.sql`.
- Synthetischer Ort `Messort` (DE), ein synthetisches Konto, **1.000 veröffentlichte Beiträge** dieses Ortes.
- `Mys.Api` im Release-Build auf `http://127.0.0.1:5080`, `MeetYourStreet:Heimatadresse=http://127.0.0.1:5080`, **ohne** `RwiAdresse`.
- Gemessen wird `GET /api/mys/v1/beitraege?ort_id=<Ort-Guid>&limit=50` (größte zulässige Seite, E-MYS-110).
- Zusätzlich die Grenze: `limit=51` muss HTTP 400 liefern.
- 5 Läufe, keine Wiederholung des besten Werts.

## Reproduktionsbefehl

```sh
sh messungen/messlauf.sh
```

Einzeln (bei laufender API und vorhandener `messungen/ort-id.txt`): `sh messungen/nfa-01-pinnwand-limit50.sh`.

## Rohausgabe (Auszug aus `messungen/rohausgabe.txt`)

```
=== NFA-01 Pinnwand limit=50 ===
Aufruf: GET http://127.0.0.1:5080/api/mys/v1/beitraege?ort_id=01a2b85b-d492-7346-accc-5df005a5817d&limit=50
Lauf;time_total_s;size_download_bytes;http_code;gelieferte_beitraege
1;0.046578;12472;200;50
2;0.038008;12472;200;50
3;0.040888;12472;200;50
4;0.052735;12472;200;50
5;0.044671;12472;200;50

=== Grenze limit=51 ===
http_code=400
```

## Ist-Soll-Vergleich

| Größe | Soll | Ist (Spanne) | Bewertung |
|---|---|---|---|
| mys-Anteil Pinnwand, `limit=50` | ≤ 300 ms | 38,0–52,7 ms | eingehalten |
| Grenze `limit=51` | HTTP 400 | HTTP 400 | eingehalten |
| RWI-Aufruf | ≤ 150 ms | offen | nicht gemessen |

- Getroffene Zeilenzahl: 1.000 veröffentlichte Beiträge des Ortes; die größte zulässige Seite liefert 50 Beiträge (12.472 Bytes).
- RWI-Anteil **offen mit Grund**: Der RWI-Webdienst läuft nicht (in `docker ps` nur `rwi-postgres`). Das fremde Projekt wurde nicht gestartet und nicht geändert.

## Ehrliche Lesart

- Die größte zulässige Seite (50 von 1.000 Beiträgen) liegt im mys-Anteil mit 38–53 ms deutlich unter 300 ms; die Grenze `limit=51` wird mit HTTP 400 abgewiesen.
- Der Befund stützt **nicht** die Zeit für das Laden aller 1.000 Beiträge (dafür wären 20 Seiten nötig) und **nicht** das Verhalten unter Last oder mit RWI-Aufruf.
- Grenze der Messung: synthetische Daten, lokale Loopback-Verbindung, kein Lasttest der fertigen Anlage.
