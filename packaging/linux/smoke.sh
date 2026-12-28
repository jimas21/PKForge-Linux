#!/bin/bash
# Starts a published build on a virtual screen: it must stay up, reach its first screen and draw.
# usage: smoke.sh PUBLISH_FOLDER PICTURE.png
set -euo pipefail
app=$(readlink -f "$1"); picture=$(readlink -m "$2")
export HOME=$(mktemp -d) DISPLAY=:91 PKFORGE_FULLSCREEN=1 LIBGL_ALWAYS_SOFTWARE=1
unset WAYLAND_DISPLAY XDG_DATA_HOME XDG_CONFIG_HOME
mkdir -p "$HOME/.config"
Xvfb :91 -screen 0 1280x800x24 > /dev/null 2>&1 & screen=$!
sleep 2
"$app/PKForge.App" > "$HOME/out.txt" 2>&1 & pid=$!
trap 'kill $pid $screen 2>/dev/null || true' EXIT
sleep 20
log="$HOME/.config/PKForge.App/logs/pkforge.log"
kill -0 $pid || { echo "PKForge ended by itself"; tail -40 "$HOME/out.txt"; exit 1; }
import -window root "$picture"
cat "$log"
grep -q 'Started' "$log" && grep -q 'Listening for game controllers' "$log" || { echo "it never reached its first screen"; exit 1; }
! grep -qE ' (ERROR|FATAL) ' "$log" || { echo "errors at start"; exit 1; }
# The app unpacks its fonts at the first start; without them it draws in a plain system font.
[ -n "$(find "$HOME" -name NDS12.ttf -size +10k -print -quit)" ] || { echo "the pixel font was not unpacked"; exit 1; }
colors=$(identify -format '%k' "$picture")
[ "$colors" -ge 8 ] || { echo "the screen is blank ($colors colors)"; exit 1; }
echo "started, $colors colors on screen"
