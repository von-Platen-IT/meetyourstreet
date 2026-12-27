#!/usr/bin/env python3
"""Hänger-Wache: bricht Zoo-Code-Aufgaben ab, die in der Wiederholungsschleife
„keine Assistentenantwort“ festhängen, setzt den Bericht zurück und lässt neu starten.

Läuft per crontab alle 5 Minuten auf Bernds VM. Greift nur, wenn:
- BERICHT.md Status IN_ARBEIT hat,
- der jüngste Aufgabe-Ordner mindestens 3 Fehlversuche in Folge zeigt („no assistant messages“)
  und der letzte Eintrag jünger als 20 Minuten ist.
Nach 3 Neustarts je Kennung wird gestoppt und BLOCKIERT gemeldet.
"""
import json
import pathlib
import re
import subprocess
import sys
import time

BASIS = pathlib.Path.home() / "webprojects" / "mys"
AUFGABEN = pathlib.Path.home() / ".config/Code/User/globalStorage/zoocodeorganization.zoo-code/tasks"
ZUSTAND = pathlib.Path.home() / "mys-ipc" / "state.json"
PROTOKOLL = pathlib.Path.home() / "mys-ipc" / "auto.log"
SOCKET = pathlib.Path.home() / "mys-ipc" / "zoo.sock"
HELFER = BASIS / "scripts" / "zoo_ipc.py"
MAX_NEUSTARTS = 3
FEHL_MUSTER = ("did not provide any assistant messages", "MODEL_NO_ASSISTANT_MESSAGES")


def protokoll(zeile):
    try:
        with PROTOKOLL.open("a", encoding="utf-8") as f:
            f.write(zeile + "\n")
    except OSError:
        pass


def kopf():
    try:
        text = (BASIS / "BERICHT.md").read_text(encoding="utf-8")[:600]
    except OSError:
        return None, None
    k = re.search(r"^Kennung:\s*(\S+)", text, re.M)
    s = re.search(r"^Status:\s*(\S+)", text, re.M)
    return (k.group(1) if k else None), (s.group(1) if s else None)


def letzte_aufgabe():
    if not AUFGABEN.is_dir():
        return None
    ordner = sorted((p for p in AUFGABEN.iterdir() if p.is_dir()), key=lambda p: p.stat().st_mtime, reverse=True)
    return ordner[0] if ordner else None


def haengt(ordner):
    """True, wenn die letzten Einträge eine Fehlerschleife zeigen."""
    try:
        m = json.loads((ordner / "ui_messages.json").read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return False, 0
    if not m:
        return False, 0
    letzter = m[-1].get("ts", 0) / 1000.0
    if time.time() - letzter > 20 * 60:
        return False, 0
    fehl = 0
    for x in reversed(m[-14:]):
        t = str(x.get("text", ""))
        if any(mark in t for mark in FEHL_MUSTER) or x.get("say") == "api_req_retry_delayed":
            fehl += 1
        elif x.get("say") == "api_req_started":
            if fehl >= 2:
                break
            fehl = 0
    return fehl >= 3, fehl


def setze_bericht(kennung, status, frage=""):
    inhalt = (
        "# Rückmeldung von Zoo Code\n\n"
        f"Kennung: {kennung}\n"
        f"Status: {status}\n\n"
        "Geänderte Dateien: –\n"
        "Prüfung und Ergebnis: –\n"
        "Noch nicht geprüft: –\n"
        f"Blockierende Frage: {frage or '–'}\n"
    )
    (BASIS / "BERICHT.md").write_text(inhalt, encoding="utf-8")


def main():
    kennung, status = kopf()
    if status != "IN_ARBEIT" or not kennung or not SOCKET.exists():
        return 0
    ordner = letzte_aufgabe()
    if ordner is None:
        return 0
    haengt_ja, anzahl = haengt(ordner)
    if not haengt_ja:
        return 0

    r = subprocess.run([sys.executable, str(HELFER), "--socket", str(SOCKET), "cancel"],
                       capture_output=True, text=True, timeout=30)
    if r.returncode != 0:
        protokoll(f"{kennung}: Hänger erkannt, Abbruch fehlgeschlagen ({r.stdout.strip()[:80]})")
        return 0

    try:
        z = json.loads(ZUSTAND.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        z = {"gestartet": [], "heute": {"datum": "", "anzahl": 0}}
    neu = z.setdefault("neustarts", {})
    neu[kennung] = neu.get(kennung, 0) + 1
    if neu[kennung] > MAX_NEUSTARTS:
        setze_bericht(kennung, "BLOCKIERT",
                      f"Automatik nach {MAX_NEUSTARTS} Neustarts angehalten: Modell lieferte wiederholt keine Antwort.")
        protokoll(f"{kennung}: Hänger, {MAX_NEUSTARTS} Neustarts erreicht – angehalten")
    else:
        z["gestartet"] = [k for k in z.get("gestartet", []) if k != kennung]
        setze_bericht(kennung, "AUSSTEHEND")
        protokoll(f"{kennung}: Hänger ({anzahl} Fehlversuche) abgebrochen, Neustart {neu[kennung]}/{MAX_NEUSTARTS}")
    ZUSTAND.write_text(json.dumps(z, ensure_ascii=False), encoding="utf-8")
    return 0


if __name__ == "__main__":
    sys.exit(main())
