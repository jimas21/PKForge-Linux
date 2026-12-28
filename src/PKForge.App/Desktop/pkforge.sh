#!/bin/bash
# Starts PKForge from its own folder. Add it to Steam as a non-Steam game to run it in Game Mode.
#   PKFORGE_SCALE=2       scales the whole UI (use it when everything looks tiny on a 1600p screen)
#   PKFORGE_FULLSCREEN=1  starts fullscreen outside Game Mode too
#
# Installed with packaging/linux/install.sh, the folder is <somewhere>/app and a file named
# "self-update" sits beside it. Then every start puts a downloaded update in place first and
# looks for the next one in the background. The version before stays in app.previous and comes
# back if the new one cannot start.
HERE=$(dirname "$(readlink -f "$0")")
TOP=$(dirname "$HERE")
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
