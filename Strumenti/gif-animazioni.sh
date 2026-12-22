#!/bin/bash
# Fa una GIF per ogni animazione della vetrina 9.5 dai fotogrammi della cartella gif/<Animazione>/.
# Uso: Strumenti/gif-animazioni.sh [cartella-vetrina]   (predefinita /tmp/claude-1000/vetrina-anim)
# Usa ffmpeg se c'è, altrimenti magick. Ogni GIF ha 320x320 (o il lato delle strisce) a 15 fps.
set -euo pipefail
cartella="${1:-/tmp/claude-1000/vetrina-anim}"
gif="$cartella/gif"
[ -d "$gif" ] || { echo "manca $gif"; exit 1; }
if command -v ffmpeg >/dev/null 2>&1; then
    for d in "$gif"/*/; do
        [ -d "$d" ] || continue
        nome=$(basename "$d")
        prime=$(ls "$d"*.png 2>/dev/null | head -1 || true)
        [ -n "$prime" ] || continue
        ffmpeg -y -loglevel error -framerate 15 -i "$d%02d.png" \
            -vf "scale=320:320:flags=lanczos,split[s0][s1];[s0]palettegen[p];[s1][p]paletteuse" \
            "$gif/$nome.gif" >/dev/null
    done
elif command -v magick >/dev/null 2>&1; then
    for d in "$gif"/*/; do
        [ -d "$d" ] || continue
        nome=$(basename "$d")
        magick -delay 6.67 -loop 0 "$d"*.png -resize 320x320 "$gif/$nome.gif"
    done
else
    echo "servono ffmpeg o magick"; exit 1
fi
ls "$gif"/*.gif | wc -l
