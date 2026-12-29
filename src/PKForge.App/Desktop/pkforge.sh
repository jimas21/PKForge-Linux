#!/bin/bash
# Starts PKForge from its own folder. Add it to Steam as a non-Steam game to run it in Game Mode.
#   PKFORGE_SCALE=2       scales the whole UI (in Game Mode it follows the screen width by itself)
#   PKFORGE_FULLSCREEN=1  starts fullscreen outside Game Mode too
#
# Installed with packaging/linux/install.sh, the folder is <somewhere>/app and a file named
# "self-update" sits beside it. Then every start puts a downloaded update in place first and
# looks for the next one in the background. The version before stays in app.previous and comes
# back if the new one cannot start.
HERE=$(dirname "$(readlink -f "$0")")
TOP=$(dirname "$HERE")
# Game Mode on a TV: the screens are laid out for a 1280 wide handheld and run off a bigger one
# unscaled, so a 4K TV gets 3, a 1080p one 1.5, the Deck's own screen 1.
if [ -z "$PKFORGE_SCALE" ] && [ -n "$GAMESCOPE_WAYLAND_DISPLAY" ]; then
    width=$( (xdotool getdisplaygeometry || xrandr --current | sed -n 's/.*current \([0-9]*\) x \([0-9]*\).*/\1 \2/p') 2>/dev/null | head -n1 | cut -d' ' -f1)
    case $width in
        ''|*[!0-9]*) ;;
        *) [ "$width" -le 1280 ] || PKFORGE_SCALE=$((width / 1280)).$(printf '%02d' $((width % 1280 * 100 / 1280))) ;;
    esac
fi
if [ -n "$PKFORGE_SCALE" ]; then
    export AVALONIA_GLOBAL_SCALE_FACTOR="$PKFORGE_SCALE"
fi
[ -f "$TOP/self-update" ] && [ "$(basename "$HERE")" = app ] || exec "$HERE/PKForge.App" "$@"

cd "$TOP" || exit 1
fresh=
if [ -f app.next/.ready ] && [ -x app.next/PKForge.App ]; then
    rm -rf app.previous
    if mv app app.previous && mv app.next app; then
        fresh=1
    elif [ ! -d app ]; then
        mv app.previous app
    fi
fi
# Its own unit: Steam counts the game as running until every process it started has ended.
systemd-run --user --collect --quiet --unit=pkforge-update /bin/bash "$TOP/app/update.sh" "$TOP" 2>/dev/null

cd "$TOP/app" || exit 1
[ -n "$fresh" ] || exec "$TOP/app/PKForge.App" "$@"
began=$SECONDS
"$TOP/app/PKForge.App" "$@"
code=$?
case $code in
    0|129|130|137|143) exit $code ;; # closed, by the player or by Steam
esac
if [ $((SECONDS - began)) -lt 20 ]; then
    cd "$TOP" || exit 1
    cat app/VERSION > skip-version 2>/dev/null
    rm -rf app.failed && mv app app.failed && mv app.previous app
    exec "$TOP/app/PKForge.App" "$@"
fi
exit $code
