#!/usr/bin/env python3
"""Lasttest NFA-02 (MYS-08-09): 200 gleichzeitige Leser und 20 Beitragseingaenge je Sekunde.

Misst den mys-Anteil gegen eine eigene Instanz (Kopie, eigene Datenbank, ohne RWI).
Aufruf ueber die bash-Wrapper messungen/lasttest-leser.sh und messungen/lasttest-schreiber.sh.
Keine Zugangsdaten, keine fremden Server.
"""
import argparse
import http.client
import json
import subprocess
import threading
import time
from concurrent.futures import ThreadPoolExecutor
from urllib.parse import urlparse


def percentile(werte, p):
    if not werte:
        return 0.0
    s = sorted(werte)
    k = max(0, min(len(s) - 1, int(round((p / 100.0) * (len(s) - 1)))))
    return s[k]


def leser_lauf(host, port, pfad, parallel, dauer):
    ende = time.perf_counter() + dauer
    latenzen = []
    status = {}
    arten = {}
    fehler = 0
    lock = threading.Lock()

    def worker():
        nonlocal fehler
        conn = None
        lokal_lat = []
        lokal_status = {}
        lokal_fehler = 0
        lokal_arten = {}
        while time.perf_counter() < ende:
            t0 = time.perf_counter()
            try:
                if conn is None:
                    conn = http.client.HTTPConnection(host, port, timeout=45)
                conn.request("GET", pfad, headers={"Connection": "keep-alive"})
                antwort = conn.getresponse()
                code = antwort.status
                try:
                    antwort.read()
                except Exception:
                    pass
                if antwort.will_close:
                    conn.close()
                    conn = None
            except Exception as ex:
                lokal_fehler += 1
                name = type(ex).__name__
                lokal_arten[name] = lokal_arten.get(name, 0) + 1
                if conn is not None:
                    try:
                        conn.close()
                    except Exception:
                        pass
                    conn = None
                time.sleep(0.1)
                continue
            t1 = time.perf_counter()
            lokal_lat.append((t1 - t0) * 1000.0)
            lokal_status[code] = lokal_status.get(code, 0) + 1
        if conn is not None:
            try:
                conn.close()
            except Exception:
                pass
        with lock:
            latenzen.extend(lokal_lat)
            for k, v in lokal_status.items():
                status[k] = status.get(k, 0) + v
            for k, v in lokal_arten.items():
                arten[k] = arten.get(k, 0) + v
            fehler += lokal_fehler

    start = time.perf_counter()
    with ThreadPoolExecutor(max_workers=parallel) as pool:
        futures = [pool.submit(worker) for _ in range(parallel)]
        for f in futures:
            f.result()
    elapsed = time.perf_counter() - start
    anfragen = len(latenzen)
    rate = anfragen / elapsed if elapsed > 0 else 0.0
    return {
        "elapsed": elapsed,
        "anfragen": anfragen,
        "rate": rate,
        "fehler": fehler,
        "status": status,
        "exceptions": arten,
        "p50": percentile(latenzen, 50),
        "p95": percentile(latenzen, 95),
        "p99": percentile(latenzen, 99),
        "max": max(latenzen) if latenzen else 0.0,
    }


def schreiber_lauf(host, port, pfad, token, rate, dauer, lauf):
    worker_count = max(1, int(rate))
    interval = worker_count / float(rate)
    start = time.perf_counter()
    ende = start + dauer
    latenzen = []
    status = {}
    fehler = 0
    lock = threading.Lock()

    def worker(idx):
        nonlocal fehler
        conn = None
        lokal_lat = []
        lokal_status = {}
        lokal_fehler = 0
        seq = 0
        naechster = start + idx / float(rate)
        while naechster < ende:
            warte = naechster - time.perf_counter()
            if warte > 0:
                time.sleep(warte)
            seq += 1
            rumpf = json.dumps({
                "text": f"Lasttestbeitrag Lauf {lauf} Thread {idx} Nummer {seq} (synthetisch).",
                "art": "aushang",
                "idempotenz_schluessel": f"last-{lauf}-{idx}-{seq}",
            })
            t0 = time.perf_counter()
            try:
                if conn is None:
                    conn = http.client.HTTPConnection(host, port, timeout=45)
                conn.request("POST", pfad, body=rumpf, headers={
                    "Content-Type": "application/json",
                    "Cookie": f"mys_sitzung={token}",
                    "Connection": "keep-alive",
                })
                antwort = conn.getresponse()
                antwort.read()
                code = antwort.status
                if antwort.will_close:
                    conn.close()
                    conn = None
            except Exception:
                lokal_fehler += 1
                if conn is not None:
                    try:
                        conn.close()
                    except Exception:
                        pass
                    conn = None
                naechster += interval
                continue
            t1 = time.perf_counter()
            lokal_lat.append((t1 - t0) * 1000.0)
            lokal_status[code] = lokal_status.get(code, 0) + 1
            naechster += interval
        if conn is not None:
            try:
                conn.close()
            except Exception:
                pass
        with lock:
            latenzen.extend(lokal_lat)
            for k, v in lokal_status.items():
                status[k] = status.get(k, 0) + v
            fehler += lokal_fehler

    with ThreadPoolExecutor(max_workers=worker_count) as pool:
        futures = [pool.submit(worker, i) for i in range(worker_count)]
        for f in futures:
            f.result()
    elapsed = time.perf_counter() - start
    versuche = sum(status.values()) + fehler
    tatsaechliche_rate = versuche / elapsed if elapsed > 0 else 0.0
    return {
        "elapsed": elapsed,
        "versuche": versuche,
        "rate": tatsaechliche_rate,
        "fehler": fehler,
        "status": status,
        "p50": percentile(latenzen, 50),
        "p95": percentile(latenzen, 95),
        "p99": percentile(latenzen, 99),
        "max": max(latenzen) if latenzen else 0.0,
    }


def reset_beitraege(container, db):
    sql = "DELETE FROM beitrag WHERE idempotenz_schluessel LIKE 'last-%';"
    letzter = ""
    for _ in range(1, 6):
        r = subprocess.run(
            ["docker", "exec", container, "psql", "-U", "mys", "-d", db, "-c", sql],
            stdout=subprocess.DEVNULL, stderr=subprocess.PIPE, text=True)
        if r.returncode == 0:
            return
        letzter = r.stderr
        time.sleep(5)
    raise RuntimeError(f"Ruecksetzen fehlgeschlagen: {letzter}")


def main():
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest="befehl", required=True)

    p_leser = sub.add_parser("leser")
    p_leser.add_argument("--basis", required=True)
    p_leser.add_argument("--ort-id", required=True)
    p_leser.add_argument("--parallel", type=int, default=200)
    p_leser.add_argument("--dauer", type=float, default=10.0)
    p_leser.add_argument("--limit", type=int, default=50)
    p_leser.add_argument("--laeufe", type=int, default=5)

    p_schreiber = sub.add_parser("schreiber")
    p_schreiber.add_argument("--basis", required=True)
    p_schreiber.add_argument("--token", required=True)
    p_schreiber.add_argument("--rate", type=float, default=20.0)
    p_schreiber.add_argument("--dauer", type=float, default=10.0)
    p_schreiber.add_argument("--laeufe", type=int, default=5)
    p_schreiber.add_argument("--reset-container", default=None)
    p_schreiber.add_argument("--reset-db", default=None)

    args = parser.parse_args()
    u = urlparse(args.basis)
    host = u.hostname or "127.0.0.1"
    port = u.port or 80

    if args.befehl == "leser":
        pfad = f"/api/mys/v1/beitraege?ort_id={args.ort_id}&limit={args.limit}"
        print(f"Aufruf: GET {args.basis}{pfad} (parallel={args.parallel}, dauer={args.dauer}s, laeufe={args.laeufe})")
        print("Lauf;parallel;dauer_s;anfragen;anfragen_pro_s;fehler;http_200;p50_ms;p95_ms;p99_ms;max_ms;fehlerarten")
        ergebnisse = []
        for lauf in range(1, args.laeufe + 1):
            r = leser_lauf(host, port, pfad, args.parallel, args.dauer)
            ergebnisse.append(r)
            arten_text = ",".join(f"{k}:{v}" for k, v in sorted(r["exceptions"].items())) or "-"
            print(f"{lauf};{args.parallel};{r['elapsed']:.3f};{r['anfragen']};{r['rate']:.1f};"
                  f"{r['fehler']};{r['status'].get(200, 0)};{r['p50']:.1f};{r['p95']:.1f};"
                  f"{r['p99']:.1f};{r['max']:.1f};{arten_text}")
        print(f"Spanne anfragen_pro_s: {min(e['rate'] for e in ergebnisse):.1f}-{max(e['rate'] for e in ergebnisse):.1f}")
        print(f"Spanne p50_ms: {min(e['p50'] for e in ergebnisse):.1f}-{max(e['p50'] for e in ergebnisse):.1f}")
        print(f"Spanne p95_ms: {min(e['p95'] for e in ergebnisse):.1f}-{max(e['p95'] for e in ergebnisse):.1f}")
        print(f"Spanne max_ms: {min(e['max'] for e in ergebnisse):.1f}-{max(e['max'] for e in ergebnisse):.1f}")
    else:
        pfad = "/api/mys/v1/beitraege"
        print(f"Aufruf: POST {args.basis}{pfad} (rate={args.rate}/s, dauer={args.dauer}s, laeufe={args.laeufe})")
        print("Lauf;ziel_rate;dauer_s;versuche;tatsaechliche_rate;http_503;http_201;http_200;http_429;http_500;fehler;p50_ms;p95_ms;p99_ms;max_ms")
        ergebnisse = []
        for lauf in range(1, args.laeufe + 1):
            if args.reset_container and args.reset_db:
                reset_beitraege(args.reset_container, args.reset_db)
            r = schreiber_lauf(host, port, pfad, args.token, args.rate, args.dauer, lauf)
            ergebnisse.append(r)
            st = r["status"]
            print(f"{lauf};{args.rate:.0f};{r['elapsed']:.3f};{r['versuche']};{r['rate']:.1f};"
                  f"{st.get(503, 0)};{st.get(201, 0)};{st.get(200, 0)};{st.get(429, 0)};{st.get(500, 0)};"
                  f"{r['fehler']};{r['p50']:.1f};{r['p95']:.1f};{r['p99']:.1f};{r['max']:.1f}")
        print(f"Spanne tatsaechliche_rate: {min(e['rate'] for e in ergebnisse):.1f}-{max(e['rate'] for e in ergebnisse):.1f}")
        print(f"Spanne p50_ms: {min(e['p50'] for e in ergebnisse):.1f}-{max(e['p50'] for e in ergebnisse):.1f}")
        print(f"Spanne p95_ms: {min(e['p95'] for e in ergebnisse):.1f}-{max(e['p95'] for e in ergebnisse):.1f}")
        print(f"Spanne max_ms: {min(e['max'] for e in ergebnisse):.1f}-{max(e['max'] for e in ergebnisse):.1f}")


if __name__ == "__main__":
    main()
