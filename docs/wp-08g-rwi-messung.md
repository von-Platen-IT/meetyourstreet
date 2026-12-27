# WP-08g · RWI-Anteil messen: NFA-01 (RWI-Aufruf) und der vollständige Schreibweg (NFA-02)

**Fassung:** 0.8 · **Stand:** 27.12.2026 · **Rolle:** Messung + Nachweis + Dokument · **Paket:** WP-08g (MYS-08-11)

**Grundlage:** `docs/entscheidungen.md` E-MYS-119; `docs/08-abnahmeprotokoll.md` § 1; `docs/wp-08e-lasttest-protokoll.md`; `docs/wp-08f-*` (Bemessung des Probeaufbaus). Gemessen wurde gegen eine **Kopie** des RWI unter `~/mys-verbraucherprobe/rwi/`; das Original `~/webprojects/rwi` und `~/webprojects/buergerlobby` blieben unberührt.

## 1. Aufbau

- **RWI-Kopie:** `rsync -a --delete --exclude bin --exclude obj --exclude .git --exclude .env ~/webprojects/rwi/ ~/mys-verbraucherprobe/rwi/`. Die fremde `.env` wurde ausgeschlossen; in der Kopie entstand eine **eigene** `.env` mit lokalen Probe-Zugangsdaten (`Password=<lokales Probe-Passwort>`).
- **Eigene Probe-Datenbank für das RWI:** Container `mys-probe-rwi-db` (Port `5438`, nicht 5432/5434/5435/5437), Datenbank `rwi`, Prüf-Datenbank `rwi_test`. Initdb-Parameter aus dem RWI-`compose.yaml` übernommen: `--encoding=UTF8 --locale-provider=icu --icu-locale=de-DE`. Schema aus `db/rwi-schema.sql` der Kopie eingespielt.
- **RWI-Dienst:** aus der Kopie gebaut (`dotnet build Rwi.slnx -c Release`, 0 Warnungen, 0 Fehler) und auf `http://127.0.0.1:5080` gestartet; `Rwi__Verbindung` auf `rwi`, `Rwi__TestVerbindung` auf `rwi_test`. Der RWI wurde **nicht** geändert.
- **mys gegen die RWI-Kopie:** Kopie `~/mys-verbraucherprobe/lasttest/mys`, Container `mys-probe-last-db` (Port `5437`, DB `mys_last`, Prüf-DB `mys_last_test`), 1.000 veröffentlichte Beiträge eines synthetischen Ortes, `Mys.Api` auf `http://127.0.0.1:5098`, `MeetYourStreet__RwiAdresse=http://127.0.0.1:5080/`. Sonst gleicher Aufbau wie `messungen/messlauf-lasttest.sh`.
- **NFA-01 mys-Anteil (Pinnwand):** `Mys.Api` auf `http://127.0.0.1:5080` gegen `mys_mess` (Container `mys-mys-db-1`, Port `5435`, 1.000 veröffentlichte Beiträge), `limit=50`, 5 Läufe.

## 2. Befehle

```sh
# RWI-Kopie und eigene Probe-Datenbank
rsync -a --delete --exclude bin --exclude obj --exclude .git --exclude .env \
  ~/webprojects/rwi/ ~/mys-verbraucherprobe/rwi/
docker run -d --name mys-probe-rwi-db \
  -e POSTGRES_USER=rwi -e POSTGRES_PASSWORD=<lokales Probe-Passwort> -e POSTGRES_DB=rwi \
  -e POSTGRES_INITDB_ARGS="--encoding=UTF8 --locale-provider=icu --icu-locale=de-DE" \
  -p 127.0.0.1:5438:5432 postgres:19
docker exec -i mys-probe-rwi-db psql -U rwi -d rwi -v ON_ERROR_STOP=1 < ~/mys-verbraucherprobe/rwi/db/rwi-schema.sql
docker exec mys-probe-rwi-db psql -U rwi -d postgres -v ON_ERROR_STOP=1 -c "CREATE DATABASE rwi_test;"

# RWI-Dienst (Kopie)
cd ~/mys-verbraucherprobe/rwi
dotnet build Rwi.slnx -c Release
Rwi__Verbindung="Host=127.0.0.1;Port=5438;Database=rwi;Username=rwi;Password=<lokales Probe-Passwort>" \
Rwi__TestVerbindung="Host=127.0.0.1;Port=5438;Database=rwi_test;Username=rwi;Password=<lokales Probe-Passwort>" \
ASPNETCORE_URLS="http://127.0.0.1:5080" \
  dotnet src/Rwi.Api/bin/Release/net10.0/Rwi.Api.dll &

# NFA-01 RWI-Anteil (5 Läufe je by-url, PUT, DELETE)
bash messungen/rwi-messung.sh

# NFA-02 vollständiger Schreibweg mit RWI (Leser + Schreiber)
LASTTEST_RWI_ADRESSE="http://127.0.0.1:5080/" bash messungen/messlauf-lasttest.sh

# NFA-01 mys-Anteil (Pinnwand, limit=50) erneut
sh messungen/nfa-01-pinnwand-limit50.sh
```

## 3. NFA-01 · RWI-Anteil (Rohausgabe: `messungen/rwi-messung-rohausgabe.txt`)

Aufruf: `RWI http://127.0.0.1:5080 (laeufe=5)`. Je Lauf: `PUT /api/v1/rwi` (Karte anlegen), `GET /api/v1/rwi/by-url?url=…` (Kennung auflösen), `DELETE /api/v1/rwi/{kennung}` (widerrufen).

```
Lauf;PUT_status;PUT_ms;by-url_status;by-url_ms;DELETE_status;DELETE_ms
1;201;15.849;200;8.043;204;5.396
2;201;6.556;200;3.422;204;5.031
3;201;7.092;200;6.999;204;7.173
4;201;29.866;200;3.248;204;4.702
5;201;5.386;200;2.778;204;6.498
Fehler: 0
Spanne PUT_ms: 5.386-29.866 (p50 7.092, p95 29.866, max 29.866)
Spanne by-url_ms: 2.778-8.043 (p50 3.422, p95 8.043, max 8.043)
Spanne DELETE_ms: 4.702-7.173 (p50 5.396, p95 7.173, max 7.173)
```

| Aufruf | Soll | Ist (Spanne) | Bewertung |
|---|---|---|---|
| `GET /api/v1/rwi/by-url` | ≤ 150 ms | 2,778–8,043 ms | eingehalten |
| `PUT /api/v1/rwi` | ≤ 150 ms | 5,386–29,866 ms | eingehalten |
| `DELETE /api/v1/rwi/{kennung}` | ≤ 150 ms | 4,702–7,173 ms | eingehalten |

- Alle 5 Läufe je Aufruf mit erwartetem Status (PUT 201, by-url 200, DELETE 204), 0 Fehler.
- Die RWI-Leistungsziele (`docs/05-leistungsziele.md` § 2) nennen für die Kernabfragen Größenordnungen unter 1 ms; der gemessene Wert (2,8–29,9 ms) ist die **HTTP-Aufrufdauer** über Loopback inklusive Kanonisierung, Datenbankzugriff und Antwort, nicht die reine Kernabfrage. Der gemessene Wert zählt und liegt unter dem Soll von 150 ms.

## 4. NFA-01 · mys-Anteil (Pinnwand, erneut; Rohausgabe: `messungen/nfa-01-pinnwand-limit50-rohausgabe.txt`)

Aufruf: `GET http://127.0.0.1:5080/api/mys/v1/beitraege?ort_id=01a2b85b-d492-7346-accc-5df005a5817d&limit=50`, 1.000 veröffentlichte Beiträge des Ortes.

```
Lauf;time_total_s;size_download_bytes;http_code;gelieferte_beitraege
1;0.049271;12472;200;50
2;0.080719;12472;200;50
3;0.061930;12472;200;50
4;0.059283;12472;200;50
5;0.119820;12472;200;50

=== Grenze limit=51 ===
http_code=400
```

| Größe | Soll | Ist (Spanne) | Bewertung |
|---|---|---|---|
| mys-Anteil Pinnwand, `limit=50` | ≤ 300 ms | 49,3–119,8 ms | eingehalten |
| Grenze `limit=51` | HTTP 400 | HTTP 400 | eingehalten |

- Die Pinnwand-Lesung ruft den RWI nicht auf; der RWI-Anteil ist der separate Aufruf aus Abschnitt 3. Beide Teile von NFA-01 sind damit belegt.

## 5. NFA-02 · vollständiger Schreibweg mit RWI (Rohausgabe: `messungen/lasttest-rohausgabe.txt`)

Aufbau: `MeetYourStreet__RwiAdresse=http://127.0.0.1:5080/`, Container `mys-probe-last-db` (Port 5437, DB `mys_last`), 1.000 veröffentlichte Beiträge, `Mys.Api` auf `http://127.0.0.1:5098`.

### 5.1 Leser (200 gleichzeitig, `limit=50`, 5 Läufe)

```
Lauf;parallel;dauer_s;anfragen;anfragen_pro_s;fehler;http_200;p50_ms;p95_ms;p99_ms;max_ms;fehlerarten
1;200;11.494;798;69.4;0;798;2520.7;4125.2;4390.2;4655.0;-
2;200;11.007;857;77.9;0;857;2462.1;3039.8;3307.6;3583.1;-
3;200;10.966;1070;97.6;0;1070;1938.5;2555.2;2813.0;3164.9;-
4;200;11.096;1194;107.6;0;1194;1784.9;2284.4;2451.9;2717.4;-
5;200;11.105;1198;107.9;0;1198;1763.6;2248.8;2507.4;3078.9;-
Spanne anfragen_pro_s: 69.4-107.9
Spanne p50_ms: 1763.6-2520.7
Spanne p95_ms: 2248.8-4125.2
Spanne max_ms: 2717.4-4655.0
```

- 0 Fehler, alle HTTP 200. Die Leser-Latenz (p50 1,8–2,5 s) ist die bereits in WP-08f benannte Engstelle (je Anfrage neu geöffnete Verbindung, `MysDb.Oeffne`); kein Umbau in diesem Paket.

### 5.2 Schreiber (20 Beitragseingänge/s, 5 Läufe, mit RWI)

```
Lauf;ziel_rate;dauer_s;versuche;tatsaechliche_rate;http_503;http_201;http_200;http_429;http_500;fehler;p50_ms;p95_ms;p99_ms;max_ms
1;20;9.971;200;20.1;0;200;0;0;0;0;26.5;64.5;314.0;412.2
2;20;9.969;200;20.1;0;200;0;0;0;0;19.3;230.2;621.2;704.0
3;20;9.974;200;20.1;0;200;0;0;0;0;19.6;30.8;36.4;49.5
4;20;9.975;200;20.0;0;200;0;0;0;0;19.0;29.1;37.9;55.1
5;20;9.970;200;20.1;0;200;0;0;0;0;19.4;32.9;44.2;47.1
Spanne tatsaechliche_rate: 20.0-20.1
Spanne p50_ms: 19.0-26.5
Spanne p95_ms: 29.1-230.2
Spanne max_ms: 47.1-704.0
```

### 5.3 Gegenprobe

```
=== Gegenprobe: unveroeffentlichte Testbeitraege nach dem Lauf ===
0
```

- **Ergebnis:** 20,0–20,1 POST/s, **0 Fehler**, alle 200 Versuche je Lauf **HTTP 201** (Zustand `veroeffentlicht`), 0 HTTP 503, 0 HTTP 200, 0 HTTP 429, 0 HTTP 500. Die Gegenprobe (unveröffentlichte Testbeiträge) ist **0**.
- Die RWI-Probe-Datenbank enthielt nach dem Lauf 1.006 Karten (1.000 aus dem Lasttest, 5 aus der RWI-Messung, 1 aus dem Handtest); die 6 widerrufenen Karten sind die der RWI-Messung und des Handtests. Der vollständige Schreibweg bis HTTP 201 mit RWI ist damit belegt.

## 6. Ergebnis

| Anforderung | Soll | Ist | Stand |
|---|---|---|---|
| NFA-01 mys-Anteil (Pinnwand, `limit=50`) | ≤ 300 ms | 49,3–119,8 ms | belegt |
| NFA-01 RWI-Aufruf (by-url, PUT, DELETE) | ≤ 150 ms | 2,778–29,866 ms | belegt |
| NFA-02 Leser (200 gleichzeitig) | 0 Fehler, alle HTTP 200 | 0 Fehler, alle HTTP 200, 69,4–107,9 Anfragen/s | belegt |
| NFA-02 Schreiber (20/s, vollständiger Schreibweg mit RWI) | HTTP 201, 0 Fehler, Gegenprobe 0 | 20,0–20,1 POST/s, 0 Fehler, alle HTTP 201, Gegenprobe 0 | belegt |

## 7. Grenzen

- **Loopback, synthetische Daten:** Alle Aufrufe liefen lokal gegen Kopien; keine fremden Server, keine echten Betreiberangaben, keine Zugangsdaten in den Dateien.
- **RWI-Kopie, nicht das Original:** Der RWI lief ausschließlich als Kopie unter `~/mys-verbraucherprobe/rwi/`; das Original `~/webprojects/rwi` und `~/webprojects/buergerlobby` blieben unberührt.
- **RWI-Anteil als Einzelaufruf:** Die RWI-Messung (Abschnitt 3) misst einzelne Aufrufe nacheinander, nicht unter paralleler Last. Die mys-Messung (Abschnitt 5) ist der Lasttest mit 200 gleichzeitigen Lesern und 20 Schreibvorgängen/s.
- **Kein Umbau:** Die in WP-08f benannte Engstelle (hohe Leser-Latenz durch je Anfrage neu geöffnete Verbindung) wurde nicht umgebaut; sie ist nicht Teil dieses Pakets.
- **Aufräumen:** Nach der Messung wurden alle Probecontainer (`mys-probe-*`) gestoppt und entfernt und der Probe-RWI-Dienst beendet. Die RWI-Probe-Datenbank und die mys-Probe-Datenbank existieren danach nicht mehr.
