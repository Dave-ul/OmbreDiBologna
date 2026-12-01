#!/bin/bash
# Uso: Strumenti/misura-web.sh <query> <secondi> <file-log> [--finestra]
# Profilo: $PROFILO se impostato (per provare la persistenza), altrimenti uno nuovo e vuoto a ogni prova.
# Apre la build Web servita su localhost:8765 (cd Build/Web && python3 -m http.server 8765 --bind 127.0.0.1) in Brave con un profilo separato e salva la console.
set -u
S="${TMPDIR:-/tmp}"
QUERY="$1"; SECONDI="$2"; LOG="$3"; MODO="${4:-}"
PROF="${PROFILO:-$(mktemp -d "$S/profilo-XXXX")}"
OPZ=(--user-data-dir="$PROF" --disable-session-crashed-bubble --hide-crash-restore-bubble --no-first-run --no-default-browser-check --enable-logging=stderr --v=0
     --ignore-gpu-blocklist --enable-gpu-rasterization --disable-background-timer-throttling
     --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --window-size=1280,720)
if [ "$MODO" != "--finestra" ]; then OPZ+=(--headless=new --use-angle=vulkan --enable-features=Vulkan); fi
brave "${OPZ[@]}" "http://localhost:8765/$QUERY" 2> "$LOG" &
PID=$!
sleep "$SECONDI"
kill "$PID" 2>/dev/null; sleep 2; kill -9 "$PID" 2>/dev/null
grep -oE 'CONSOLE:[0-9]+\] "[^"]*' "$LOG" | sed 's/^CONSOLE:[0-9]*\] "//' > "$LOG.console"
grep -c . "$LOG.console"
[ -z "${PROFILO:-}" ] && rm -rf "$PROF"
