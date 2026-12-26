#!/usr/bin/env bash
# Committet Änderungen im Projektordner automatisch (Sicherheitsnetz für die Dateiübergabe).
# Aufruf: scripts/git-autocommit.sh   (per Zeittakt, z. B. alle 5 Minuten)
set -euo pipefail
cd "$(dirname "$0")/.."

git add -A
if git diff --cached --quiet; then
    exit 0
fi

kennung=$(grep -m1 '^Kennung:' BERICHT.md 2>/dev/null | awk '{print $2}' || true)
status=$(grep -m1 '^Status:' BERICHT.md 2>/dev/null | awk '{print $2}' || true)
[ -n "${kennung:-}" ] || kennung="ohne Kennung"
[ -n "${status:-}" ] || status="unbekannt"

git commit -q -m "Stand ${kennung} ${status} (automatisch, $(date '+%d.%m.%Y %H:%M'))"
printf '%s %s\n' "$(date '+%d.%m.%Y %H:%M')" "$(git rev-parse --short HEAD)" >> .git/autocommit.log
