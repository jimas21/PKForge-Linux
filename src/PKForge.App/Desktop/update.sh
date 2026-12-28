#!/bin/bash
# Downloads the newest Linux release beside the running app (app.next); pkforge.sh puts it in
# place at the next start. $1 is the folder that holds app/ and self-update (the repository name).
set -euo pipefail
cd "$1"
exec 9> .update-lock
flock -n 9 || exit 0
repo=$(tr -d '[:space:]' < self-update)
[[ $repo =~ ^[A-Za-z0-9._-]+/[A-Za-z0-9._-]+$ ]] || { echo "self-update holds no repository name"; exit 1; }
get() { curl -fsSL --proto =https --retry 3 --connect-timeout 15 -A pkforge-linux "$@"; }
newest=$(get "https://api.github.com/repos/$repo/releases/latest" | python3 -c 'import json,sys; print(json.load(sys.stdin)["tag_name"])')
[[ $newest =~ ^linux-[0-9A-Za-z.-]+$ ]] || { echo "unexpected release name"; exit 1; }
have=$(cat app/VERSION 2>/dev/null || true)
waiting=$(cat app.next/VERSION 2>/dev/null || true)
[ "$newest" != "$have" ] || exit 0
[ "$newest" != "$(cat skip-version 2>/dev/null || true)" ] || { echo "$newest did not start before"; exit 0; }
[ "$newest" != "$waiting" ] || [ ! -f app.next/.ready ] || exit 0
file=pkforge-linux-x64.tar.gz
rm -rf download app.next && mkdir download
get -o "download/$file" "https://github.com/$repo/releases/download/$newest/$file"
get -o "download/$file.sha256" "https://github.com/$repo/releases/download/$newest/$file.sha256"
(cd download && sha256sum --quiet -c "$file.sha256")
mkdir app.next && tar -xzf "download/$file" -C app.next
[ "$(cat app.next/VERSION)" = "$newest" ] && [ -x app.next/PKForge.App ] || { rm -rf app.next download; echo "the package is not $newest"; exit 1; }
touch app.next/.ready
rm -rf download
echo "$newest is ready for the next start"
