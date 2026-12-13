#!/bin/bash
# Uso: Strumenti/misura-web.sh <query> <secondi> <file-log> [--finestra]
# Profilo: $PROFILO se impostato (per provare la persistenza), altrimenti uno nuovo e vuoto a ogni prova.
# Apre la build Web servita su localhost:8765 (python3 -I Strumenti/servi-build.py [--mbit 20], o python3 -m http.server 8765 --bind 127.0.0.1 in Build/Web) in Brave con un profilo separato e salva la console.
# Dal dicembre 2026 il browser si chiama brave-origin (il comando brave non c'è più); BRAVE_BIN lo scavalca.
set -u
BIN="${BRAVE_BIN:-$(command -v brave-origin || command -v brave)}"
if [ -z "$BIN" ]; then echo "misura-web.sh: brave-origin non trovato" >&2; exit 1; fi
S="${TMPDIR:-/tmp}"
QUERY="$1"; SECONDI="$2"; LOG="$3"; MODO="${4:-}"
PROF="${PROFILO:-$(mktemp -d "$S/profilo-XXXX")}"
OPZ=(--user-data-dir="$PROF" --disable-session-crashed-bubble --hide-crash-restore-bubble --no-first-run --no-default-browser-check --enable-logging=stderr --v=0
     --ignore-gpu-blocklist --enable-gpu-rasterization --disable-background-timer-throttling
     --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --window-size=1280,720)
if [ "$MODO" != "--finestra" ]; then OPZ+=(--headless=new --use-angle=vulkan --enable-features=Vulkan); fi
"$BIN" "${OPZ[@]}" "http://localhost:8765/$QUERY" 2> "$LOG" &
PID=$!
# Su Hyprland la finestra nuova può restare senza fuoco e il browser la tiene a 1 fps: la si riporta davanti ogni 5 s.
for ((t = 0; t < SECONDI; t += 5)); do
  if [ "$MODO" = "--finestra" ] && command -v hyprctl >/dev/null; then
    hyprctl dispatch focuswindow "title:Ombre di Bologna" >/dev/null 2>&1
  fi
  sleep 5
done
# brave-origin è uno script che lancia il browser vero: chiudere solo $PID lascia la finestra aperta, quindi si chiude per profilo.
kill "$PID" 2>/dev/null; pkill -f -- "--user-data-dir=$PROF" 2>/dev/null; sleep 2
kill -9 "$PID" 2>/dev/null; pkill -9 -f -- "--user-data-dir=$PROF" 2>/dev/null
grep -oE 'CONSOLE:[0-9]+\] "[^"]*' "$LOG" | sed 's/^CONSOLE:[0-9]*\] "//' > "$LOG.console"
grep -c . "$LOG.console"
[ -z "${PROFILO:-}" ] && rm -rf "$PROF"
