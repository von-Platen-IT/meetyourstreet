#!/usr/bin/env python3
"""Messung NFA-01 (MYS-08-11): RWI-Anteil der drei Aufrufe, die mys gegen das RWI nutzt.

Misst je fuenf Laeufe die Dauer von
  PUT    /api/v1/rwi            (Karte anlegen)
  GET    /api/v1/rwi/by-url     (Kennung aufloesen)
  DELETE /api/v1/rwi/{kennung}  (Karte widerrufen)
gegen eine eigene RWI-Kopie (Loopback, keine fremden Server, keine Zugangsdaten).
Aufruf ueber messungen/rwi-messung.sh.
"""
import argparse
import http.client
import json
import time
from urllib.parse import urlparse, quote


def percentile(werte, p):
    if not werte:
        return 0.0
    s = sorted(werte)
    k = max(0, min(len(s) - 1, int(round((p / 100.0) * (len(s) - 1)))))
    return s[k]


def spanne(werte):
    return (min(werte), max(werte)) if werte else (0.0, 0.0)


def aufruf(host, port, methode, pfad, rumpf=None):
    conn = http.client.HTTPConnection(host, port, timeout=30)
    try:
        headers = {"Connection": "close"}
        body = None
        if rumpf is not None:
            body = json.dumps(rumpf)
            headers["Content-Type"] = "application/json"
        t0 = time.perf_counter()
        conn.request(methode, pfad, body=body, headers=headers)
        antwort = conn.getresponse()
        daten = antwort.read()
        t1 = time.perf_counter()
        return antwort.status, daten, (t1 - t0) * 1000.0
    finally:
        conn.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--basis", required=True)
    parser.add_argument("--laeufe", type=int, default=5)
    args = parser.parse_args()

    u = urlparse(args.basis)
    host = u.hostname or "127.0.0.1"
    port = u.port or 80

    put_ms = []
    byurl_ms = []
    delete_ms = []
    fehler = 0

    print(f"Aufruf: RWI {args.basis} (laeufe={args.laeufe})")
    print("Lauf;PUT_status;PUT_ms;by-url_status;by-url_ms;DELETE_status;DELETE_ms")

    for lauf in range(1, args.laeufe + 1):
        url = f"https://example.test/rwi-messung/lauf-{lauf}"
        rumpf = {
            "url": url,
            "time": {"von": 1765000000, "bis": 1765000000},
            "location": {"lat": 50.0, "lon": 8.0},
        }
        s_put, d_put, t_put = aufruf(host, port, "PUT", "/api/v1/rwi", rumpf)
        put_ms.append(t_put)
        if s_put not in (200, 201):
            fehler += 1

        pfad_byurl = "/api/v1/rwi/by-url?url=" + quote(url, safe="")
        s_by, d_by, t_by = aufruf(host, port, "GET", pfad_byurl)
        byurl_ms.append(t_by)
        kennung = None
        if s_by == 200:
            try:
                kennung = json.loads(d_by).get("guid")
            except Exception:
                kennung = None
        else:
            fehler += 1

        if kennung:
            s_del, d_del, t_del = aufruf(host, port, "DELETE", f"/api/v1/rwi/{kennung}")
        else:
            s_del, t_del = 0, 0.0
        delete_ms.append(t_del)
        if s_del not in (204, 404):
            fehler += 1

        print(f"{lauf};{s_put};{t_put:.3f};{s_by};{t_by:.3f};{s_del};{t_del:.3f}")

    print(f"Fehler: {fehler}")
    for name, werte in (("PUT", put_ms), ("by-url", byurl_ms), ("DELETE", delete_ms)):
        lo, hi = spanne(werte)
        print(f"Spanne {name}_ms: {lo:.3f}-{hi:.3f} (p50 {percentile(werte, 50):.3f}, "
              f"p95 {percentile(werte, 95):.3f}, max {max(werte):.3f})")


if __name__ == "__main__":
    main()
