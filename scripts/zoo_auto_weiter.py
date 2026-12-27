#!/usr/bin/env python3
"""Stufe 3: startet in Zoo Code automatisch „Weiter“, wenn ein Auftrag freigegeben ist.

Bedingungen (alle müssen zutreffen):
- AUFTRAG.md: Freigabe: BEREIT, Auto-Weiter: JA
- BERICHT.md: gleiche Kennung, Status: AUSSTEHEND
- Kennung wurde noch nicht automatisch gestartet
- keine HALT-Datei, Tagesgrenze nicht erreicht, IPC-Socket erreichbar

Der Aufruf ist ein No-Op, wenn nichts zu tun ist (gedacht für crontab, jede Minute).
"""
import json
import pathlib
import re
import subprocess
import sys
from datetime import date

BASIS = pathlib.Path.home() / "webprojects" / "mys"
ZUSTAND = pathlib.Path.home() / "mys-ipc" / "state.json"
PROTOKOLL = pathlib.Path.home() / "mys-ipc" / "auto.log"
HALT = pathlib.Path.home() / "mys-ipc" / "HALT"
SOCKET = pathlib.Path.home() / "mys-ipc" / "zoo.sock"
HELFER = BASIS / "scripts" / "zoo_ipc.py"
TAGESGRENZE = 120


def kopf(name):
    try:
        text = (BASIS / name).read_text(encoding="utf-8")[:800]
    except OSError:
        return {}
    felder = {}
    for schluessel in ("Kennung", "Freigabe", "Auto-Weiter", "Status"):
        m = re.search(r"^%s:\s*(\S+)" % re.escape(schluessel), text, re.M)
        if m:
            felder[schluessel] = m.group(1)
    return felder


def protokoll(zeile):
    try:
        PROTOKOLL.parent.mkdir(parents=True, exist_ok=True)
        with PROTOKOLL.open("a", encoding="utf-8") as f:
            f.write(zeile + "\n")
    except OSError:
        pass


def lade_zustand():
    try:
        return json.loads(ZUSTAND.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return {"gestartet": [], "heute": {"datum": "", "anzahl": 0}}


def speichere(z):
    ZUSTAND.parent.mkdir(parents=True, exist_ok=True)
    ZUSTAND.write_text(json.dumps(z, ensure_ascii=False, indent=1), encoding="utf-8")


def main():
    if HALT.exists():
        return 0
    a, b = kopf("AUFTRAG.md"), kopf("BERICHT.md")
    kennung = a.get("Kennung")
    if not (kennung and a.get("Freigabe") == "BEREIT" and a.get("Auto-Weiter") == "JA"):
        return 0
    if b.get("Kennung") != kennung or b.get("Status") != "AUSSTEHEND":
        return 0

    z = lade_zustand()
    if kennung in z.get("gestartet", []):
        return 0
    heute = z.setdefault("heute", {"datum": "", "anzahl": 0})
    if heute.get("datum") != date.today().isoformat():
        heute.update(datum=date.today().isoformat(), anzahl=0)
    if heute["anzahl"] >= TAGESGRENZE:
        protokoll(f"{kennung}: Tagesgrenze erreicht, nicht gestartet")
        return 0
    if not SOCKET.exists():
        return 0

    # Arbeitsbereich prüfen: der zuletzt benutzte VS-Code-Ordner muss das Projekt sein.
    ws_root = pathlib.Path.home() / ".config/Code/User/workspaceStorage"
    if ws_root.is_dir():
        ordner = sorted((p for p in ws_root.iterdir() if p.is_dir()), key=lambda p: p.stat().st_mtime, reverse=True)
        aktuell = None
        for p in ordner[:6]:
            wj = p / "workspace.json"
            try:
                if wj.exists() and wj.stat().st_size > 0:
                    m = re.search(r'"folder"\s*:\s*"([^"]*)"', wj.read_text(encoding="utf-8"))
                    if m:
                        aktuell = m.group(1).replace("file://", "")
                        break
            except OSError:
                continue
        if aktuell is not None and pathlib.Path(aktuell) != BASIS:
            protokoll(f"{kennung}: nicht gestartet, VS-Code-Arbeitsordner ist {aktuell} statt {BASIS}")
            return 0

    r = subprocess.run(
        [sys.executable, str(HELFER), "--socket", str(SOCKET), "start", "Weiter", "--request-id", kennung],
        capture_output=True, text=True, timeout=40,
    )
    ausgabe = (r.stdout + r.stderr).strip().replace("\n", " | ")[:300]
    if r.returncode == 0:
        z.setdefault("gestartet", []).append(kennung)
        heute["anzahl"] += 1
        speichere(z)
        protokoll(f"{kennung}: automatisch gestartet ({ausgabe})")
    else:
        protokoll(f"{kennung}: Start fehlgeschlagen rc={r.returncode} ({ausgabe})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
