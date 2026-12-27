#!/usr/bin/env python3
"""Minimaler Client für die Zoo-Code-IPC-Schnittstelle (node-ipc über Unix-Socket).

Aufruf:
    zoo_ipc.py --socket PFAD status
    zoo_ipc.py --socket PFAD start "Weiter"

Die Schnittstelle der Zoo-Code-Erweiterung wird nur benutzt, wenn VS Code mit
ROO_CODE_IPC_SOCKET_PATH gestartet wurde. Es wird nichts geschrieben, außer die
Anfrage an den Socket zu senden.
"""
import argparse
import json
import socket
import sys
import time

DELIM = "\f"


def _recv_frame(sock):
    buf = b""
    while DELIM.encode() not in buf:
        chunk = sock.recv(65536)
        if not chunk:
            return None
        buf += chunk
    raw = buf.split(DELIM.encode(), 1)[0]
    try:
        return json.loads(raw.decode("utf-8"))
    except json.JSONDecodeError:
        return None


def _send_frame(sock, event, payload):
    frame = json.dumps({"type": event, "data": payload}, separators=(",", ":")) + DELIM
    sock.sendall(frame.encode("utf-8"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--socket", required=True)
    ap.add_argument("--timeout", type=float, default=15.0)
    sub = ap.add_subparsers(dest="cmd", required=True)
    sub.add_parser("status")
    sub.add_parser("cancel")
    p_start = sub.add_parser("start")
    p_start.add_argument("text")
    p_start.add_argument("--new-tab", action="store_true")
    p_start.add_argument("--request-id")
    args = ap.parse_args()

    sock = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
    sock.settimeout(args.timeout)
    try:
        sock.connect(args.socket)
    except OSError as e:
        print(f"FEHLER Socket nicht erreichbar: {e}")
        return 2

    deadline = time.time() + args.timeout
    client_id = None
    while time.time() < deadline and client_id is None:
        frame = _recv_frame(sock)
        if frame is None:
            break
        inner = frame.get("data") if isinstance(frame, dict) else None
        if isinstance(inner, dict) and inner.get("type") == "Ack":
            client_id = inner.get("data", {}).get("clientId")
            print(f"verbunden pid={inner.get('data', {}).get('pid')} clientId={client_id}")
    if client_id is None:
        print("FEHLER kein Ack erhalten")
        return 3

    if args.cmd == "status":
        sock.close()
        return 0

    if args.cmd == "cancel":
        _send_frame(sock, "message", {"type": "TaskCommand", "origin": "client", "clientId": client_id, "data": {"commandName": "CancelTask"}})
        time.sleep(0.4)
        sock.close()
        print("CancelTask gesendet")
        return 0

    payload = {
        "type": "TaskCommand",
        "origin": "client",
        "clientId": client_id,
        "data": {
            "commandName": "StartNewTask",
            "data": {
                "text": args.text,
                "configuration": {},
                "newTab": bool(args.new_tab),
            },
        },
    }
    if args.request_id:
        payload["data"]["data"]["requestId"] = args.request_id
    _send_frame(sock, "message", payload)
    print("StartNewTask gesendet")

    if not args.request_id:
        time.sleep(0.5)
        sock.close()
        return 0

    while time.time() < deadline:
        try:
            frame = _recv_frame(sock)
        except socket.timeout:
            break
        if frame is None:
            break
        inner = frame.get("data")
        if isinstance(inner, dict) and inner.get("type") == "TaskEvent":
            ev = inner.get("data", {})
            if ev.get("eventName") == "taskStartResponse":
                for item in ev.get("payload", []):
                    if item.get("requestId") == args.request_id:
                        print("Ergebnis:", json.dumps(item, ensure_ascii=False))
                        sock.close()
                        return 0 if item.get("success") else 4
    sock.close()
    print("FEHLER keine taskStartResponse erhalten")
    return 5


if __name__ == "__main__":
    sys.exit(main())
