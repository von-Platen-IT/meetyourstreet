# MeetYourStreet · Prüfprotokoll WP-08e (MYS-08-09)

**Datum:** 27.12.2026 · **Paket:** WP-08e · **Rolle:** Messung + Nachweis + Dokument · **Datenbank:** eigene Lasttest-Datenbank `mys_last` (Container `mys-probe-last-db`, Port 5437), Prüf-DB `mys_last_test`

Keine Zugangsdaten in diesem Protokoll. Kein Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt, keine Git-Befehle.

## 1. Umfang

- Lasttest **NFA-02** (README § 7.1): 200 gleichzeitige Leser und 20 Beitragseingänge je Sekunde, je Größe fünf Durchläufe, Spanne berichtet.
- Werkzeuge unter `messungen/`: `lasttest.py`, `setup-lastdb.sh`, `lasttest-leser.sh`, `lasttest-schreiber.sh`, `messlauf-lasttest.sh`.
- Kein Programmcode in `src/`, `tests/`, `db/`; keine neue Tabelle, keine Migration.

## 2. Aufbau

- Kopie des Quellordners per `rsync -a --delete --exclude bin --exclude obj --exclude .git` nach `~/mys-verbraucherprobe/lasttest/mys`; gebaut mit `dotnet build Mys.slnx -c Release` (0 Warnungen, 0 Fehler).
- Eigener Container `mys-probe-last-db` (Präfix `mys-probe-`, Port 5437; nicht `mys-mys-db-1`, nicht Port 5435/5436), Datenbank `mys_last`, Prüf-DB `mys_last_test`, Schema aus `db/mys-schema.sql`.
- Synthetischer Ort `Lastort` (DE), ein synthetisches Konto, **1.000 veröffentlichte Beiträge** dieses Ortes, eine Sitzung mit bekanntem Schlüssel (nur Testdaten).
- `Mys.Api` (Release) auf `http://127.0.0.1:5098`, `MeetYourStreet__Heimatadresse=http://127.0.0.1:5098`, `ConnectionStrings__Mys` auf `mys_last`, **`MeetYourStreet__RwiAdresse` nicht gesetzt**.
- Gemessen wird der **mys-Anteil** (lokale Ablage). Ohne `RwiAdresse` ist die RWI-Anbindung erwartungsgemäß nicht erreichbar; das ist kein Fehler dieses Pakets.
- Lesen: `GET /api/mys/v1/beitraege?ort_id=<Ort-Guid>&limit=50` (größte zulässige Seite, E-MYS-110). Schreiben: `POST /api/mys/v1/beitraege` mit Sitzungscookie, Text, Art und `idempotenz_schluessel`.
- Nach der Messung API gestoppt und Container `mys-probe-last-db` entfernt.

## 3. Reproduktionsbefehl

```bash
bash messungen/messlauf-lasttest.sh
```

Einzeln (bei laufender API und vorhandenen `messungen/lasttest-ort-id.txt` / `messungen/lasttest-token.txt`):

```bash
bash messungen/lasttest-leser.sh
PARALLEL=50 bash messungen/lasttest-leser.sh
bash messungen/lasttest-schreiber.sh
```

Rohausgabe: `messungen/lasttest-rohausgabe.txt` (Leser 200 und Zusatz 50) und `messungen/lasttest-schreiber-rohausgabe.txt` (Schreiber).

## 4. Messwerte

### 4.1 Leser: 200 gleichzeitige Leser, `limit=50`, 5 Läufe je 10 s

| Lauf | Anfragen | Anfragen/s | Fehler | HTTP 200 | p50 ms | p95 ms | p99 ms | max ms | Fehlerart |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0,0 | 200 | 0 | — | — | — | — | TimeoutError:200 |
| 2 | 0 | 0,0 | 200 | 0 | — | — | — | — | TimeoutError:200 |
| 3 | 0 | 0,0 | 200 | 0 | — | — | — | — | TimeoutError:200 |
| 4 | 0 | 0,0 | 200 | 0 | — | — | — | — | TimeoutError:200 |
| 5 | 200 | 5,9 | 0 | 200 | 33.748,0 | 34.020,8 | 34.047,8 | 34.053,7 | — |

- **Spanne Anfragen/s:** 0,0–5,9
- **Spanne p50:** 0–33.748 ms (0 = keine erfolgreiche Antwort in den Läufen 1–4)
- **Spanne p95:** 0–34.021 ms
- **Spanne max:** 0–34.054 ms
- Serverprotokoll (`messungen/lasttest-api.log`): `Npgsql.NpgsqlException: The connection pool has been exhausted, either raise 'Max Pool Size' (currently 100) or 'Timeout' (currently 15 seconds) in your connection string.` (100 `System.TimeoutException`), dazu HTTP 500 und 499.

### 4.2 Zusatz zur Eingrenzung: 50 gleichzeitige Leser (nicht NFA-02-Soll)

| Lauf | Anfragen | Anfragen/s | Fehler | HTTP 200 | p50 ms | p95 ms | max ms |
|---|---|---|---|---|---|---|---|
| 1 | 742 | 71,3 | 0 | 742 | 670,9 | 939,5 | 1.153,4 |
| 2 | 862 | 84,0 | 0 | 862 | 585,4 | 749,3 | 951,8 |
| 3 | 1.080 | 105,7 | 0 | 1.080 | 467,6 | 600,9 | 777,0 |
| 4 | 1.087 | 106,0 | 0 | 1.087 | 465,0 | 599,1 | 723,3 |
| 5 | 1.052 | 102,9 | 0 | 1.052 | 467,0 | 663,0 | 858,2 |

- **Spanne Anfragen/s:** 71,3–106,0
- **Spanne p50:** 465,0–670,9 ms
- **Spanne p95:** 599,1–939,5 ms
- **Spanne max:** 723,3–1.153,4 ms

### 4.3 Schreiber: 20 Beitragseingänge je Sekunde, 5 Läufe je 10 s

| Lauf | Versuche | POST/s | HTTP 503 | HTTP 201 | Fehler | p50 ms | p95 ms | max ms |
|---|---|---|---|---|---|---|---|---|
| 1 | 200 | 20,1 | 200 | 0 | 0 | 8,4 | 17,1 | 61,9 |
| 2 | 200 | 20,1 | 200 | 0 | 0 | 8,8 | 15,1 | 64,6 |
| 3 | 200 | 20,0 | 200 | 0 | 0 | 8,1 | 16,8 | 59,2 |
| 4 | 200 | 20,1 | 200 | 0 | 0 | 8,5 | 20,6 | 65,6 |
| 5 | 200 | 20,0 | 200 | 0 | 0 | 8,6 | 56,9 | 70,6 |

- **Spanne POST/s:** 20,0–20,1
- **Spanne p50:** 8,1–8,8 ms
- **Spanne p95:** 15,1–56,9 ms
- **Spanne max:** 59,2–70,6 ms
- **Gegenprobe:** Nach dem Lauf standen 200 unveröffentlichte Testbeiträge (`idempotenz_schluessel LIKE 'last-%'`) in `beitrag`; die lokale Sicherung findet also statt. Ohne `RwiAdresse` endet jeder POST erwartungsgemäß mit **HTTP 503** (Zustand `unveroeffentlicht`), weil die Indexierung ohne RWI nicht möglich ist. Der vollständige Schreibweg (Indexieren und Veröffentlichen mit RWI) ist **nicht** gemessen.

## 5. Ist-Soll-Vergleich

| Größe | Soll | Ist (Spanne) | Bewertung |
|---|---|---|---|
| 200 gleichzeitige Leser | bedient, ohne Ausfall | 0,0–5,9 Anfragen/s; in 4 von 5 Läufen 0 erfolgreiche Anfragen (Timeout), im 5. Lauf p50 33.748 ms | **verfehlt** |
| 20 Beitragseingänge je Sekunde | angenommen und verarbeitet | 20,0–20,1 POST/s, 0 Fehler, p50 8,1–8,8 ms; ohne RWI alle 503, lokale Sicherung belegt | **teilweise belegt** (mys-Anteil; vollständiger Schreibweg mit RWI nicht gemessen) |

**NFA-02 ist mit diesem Lauf nicht belegt.** Die Zeile bleibt in `docs/08-abnahmeprotokoll.md` § 1 auf `offen` mit gemessenem Wert und benannter Engstelle.

## 6. Engstelle und kleinste Abhilfe (Vorschlag, kein Umbau)

- **Engstelle:** Der Npgsql-Verbindungspool ist auf **Max Pool Size 100** begrenzt (Vorgabe), und `MysDb.Oeffne()` öffnet je Anfrage eine neue Verbindung. Bei 200 gleichzeitigen Lesern ist der Pool erschöpft; die Anfragen laufen in den **Pool-Timeout von 15 s** und enden mit HTTP 500 bzw. beim Client im Timeout. Schon 50 gleichzeitige Leser zeigen mit 0,5–1 s Latenz die Lastabhängigkeit.
- **Kleinste Abhilfe (Vorschlag):** `Max Pool Size` in der Verbindungszeichenfolge erhöhen (z. B. auf 250) und die Postgres-Grenze `max_connections` passend setzen; zusätzlich prüfen, ob Verbindungen wiederverwendet werden können statt je Anfrage neu geöffnet. Kein Umbau in diesem Paket; erst messen, dann entscheiden.

## 7. Grenzen

- Synthetische Daten, ein Dienstprozess, Loopback; Lastgenerator und Dienst auf derselben Maschine.
- Kein RWI-Aufruf (NFA-04 gilt auch für den Lasttest); der RWI-Anteil des Schreibens ist nicht gemessen.
- Kein echter Browser, kein verteilter Lastgenerator, keine Dauerlast über Minuten.
- Die Zusatzmessung mit 50 gleichzeitigen Lesern dient nur der Eingrenzung und ist kein NFA-02-Soll.

## 8. Erneute Messung nach Bemessung (WP-08f, MYS-08-10)

### 8.1 Aufbau

- Gleicher Aufbau wie in § 2 (Kopie `~/mys-verbraucherprobe/lasttest/mys`, Container `mys-probe-last-db`, Port 5437, DB `mys_last`, 1.000 veröffentlichte Beiträge, `Mys.Api` auf `http://127.0.0.1:5098`, `MeetYourStreet__RwiAdresse` **nicht** gesetzt).
- **Bemessung des Probeaufbaus** (nur Probecontainer und Verbindungszeichenfolge, kein Eingriff in `src/`, `tests/`, `db/`):
  - Postgres im Probecontainer mit `-c max_connections=300` gestartet (Vorgabe 100).
  - `ConnectionStrings__Mys` mit `Maximum Pool Size=250` (Vorgabe 100).
- Werkzeuge unverändert: `messungen/messlauf-lasttest.sh`, `setup-lastdb.sh`, `lasttest-leser.sh`, `lasttest-schreiber.sh`, `lasttest.py`.
- Nach der Messung API gestoppt und Container `mys-probe-last-db` entfernt.

### 8.2 Befehl

```bash
bash messungen/messlauf-lasttest.sh
```

Rohausgabe: `messungen/lasttest-rohausgabe.txt` (Leser 200 und Zusatz 50) und `messungen/lasttest-schreiber-rohausgabe.txt` (Schreiber).

### 8.3 Leser: 200 gleichzeitige Leser, `limit=50`, 5 Läufe je 10 s

| Lauf | Anfragen | Anfragen/s | Fehler | HTTP 200 | p50 ms | p95 ms | p99 ms | max ms |
|---|---|---|---|---|---|---|---|---|
| 1 | 793 | 68,4 | 0 | 793 | 2.576,2 | 4.213,3 | 4.467,7 | 4.679,4 |
| 2 | 951 | 84,1 | 0 | 951 | 2.305,9 | 2.786,8 | 3.044,2 | 3.459,2 |
| 3 | 1.158 | 105,2 | 0 | 1.158 | 1.817,0 | 2.341,7 | 2.527,4 | 2.660,3 |
| 4 | 1.168 | 105,0 | 0 | 1.168 | 1.822,2 | 2.277,6 | 2.493,1 | 3.225,0 |
| 5 | 1.187 | 107,8 | 0 | 1.187 | 1.785,1 | 2.193,9 | 2.384,8 | 2.843,1 |

- **Spanne Anfragen/s:** 68,4–107,8
- **Spanne p50:** 1.785,1–2.576,2 ms
- **Spanne p95:** 2.193,9–4.213,3 ms
- **Spanne max:** 2.660,3–4.679,4 ms
- **Fehler:** 0 in allen fünf Läufen; alle Antworten HTTP 200. Kein Pool-Timeout mehr.

### 8.4 Zusatz zur Eingrenzung: 50 gleichzeitige Leser (nicht NFA-02-Soll)

| Lauf | Anfragen | Anfragen/s | Fehler | HTTP 200 | p50 ms | p95 ms | max ms |
|---|---|---|---|---|---|---|---|
| 1 | 781 | 75,7 | 0 | 781 | 637,6 | 937,8 | 1.118,8 |
| 2 | 815 | 79,3 | 0 | 815 | 621,8 | 763,9 | 896,0 |
| 3 | 1.043 | 101,5 | 0 | 1.043 | 486,3 | 648,9 | 783,5 |
| 4 | 1.083 | 105,6 | 0 | 1.083 | 465,7 | 603,9 | 766,5 |
| 5 | 1.038 | 101,2 | 0 | 1.038 | 482,9 | 642,4 | 809,9 |

- **Spanne Anfragen/s:** 75,7–105,6
- **Spanne p50:** 465,7–637,6 ms
- **Spanne p95:** 603,9–937,8 ms
- **Spanne max:** 766,5–1.118,8 ms

### 8.5 Schreiber: 20 Beitragseingänge je Sekunde, 5 Läufe je 10 s

| Lauf | Versuche | POST/s | HTTP 503 | HTTP 201 | Fehler | p50 ms | p95 ms | max ms |
|---|---|---|---|---|---|---|---|---|
| 1 | 200 | 20,1 | 200 | 0 | 0 | 10,6 | 51,9 | 258,4 |
| 2 | 200 | 20,1 | 200 | 0 | 0 | 8,5 | 40,2 | 51,1 |
| 3 | 200 | 20,1 | 200 | 0 | 0 | 8,5 | 40,5 | 55,1 |
| 4 | 200 | 20,1 | 200 | 0 | 0 | 8,5 | 41,4 | 55,5 |
| 5 | 200 | 20,1 | 200 | 0 | 0 | 8,5 | 42,1 | 63,0 |

- **Spanne POST/s:** 20,1–20,1
- **Spanne p50:** 8,5–10,6 ms
- **Spanne p95:** 40,2–51,9 ms
- **Spanne max:** 51,1–258,4 ms
- **Gegenprobe:** Nach dem Lauf standen 200 unveröffentlichte Testbeiträge (`idempotenz_schluessel LIKE 'last-%'`) in `beitrag`; die lokale Sicherung findet statt. Ohne `RwiAdresse` endet jeder POST erwartungsgemäß mit **HTTP 503** (Zustand `unveroeffentlicht`). Der vollständige Schreibweg mit RWI ist **nicht** gemessen.

### 8.6 Ergebnis

- **200 gleichzeitige Leser:** bedient, **0 Fehler**, alle Antworten HTTP 200; 68,4–107,8 Anfragen/s, p50 1.785–2.576 ms. Die Pool-Erschöpfung aus § 4.1 ist mit der Bemessung behoben.
- **20 Beitragseingänge je Sekunde:** angenommen und verarbeitet, 20,1 POST/s, 0 Fehler, p50 8,5–10,6 ms; ohne RWI alle 503, lokale Sicherung belegt.
- **Nächste Engstelle (nicht schönrechnen):** Die Latenz bei 200 gleichzeitigen Lesern liegt mit p50 1,8–2,6 s hoch; die Antwortzeit wächst mit der Gleichzeitigkeit (50 Leser: p50 0,47–0,64 s). Ursache ist die je Anfrage neu geöffnete Verbindung (`MysDb.Oeffne`) und die CPU-Last auf einer Maschine mit Lastgenerator. Ein Umbau (Verbindungswiederverwendung) ist **nicht** Teil dieses Pakets.
- **Bewertung NFA-02:** Leser-Soll erreicht (bedient ohne Ausfall); Schreibweg-mys-Anteil belegt; vollständiger Schreibweg mit RWI nicht gemessen.
