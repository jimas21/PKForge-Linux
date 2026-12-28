#!/bin/bash
# Installs PKForge for Linux in ~/Applications/PKForge, with an application menu entry. It updates
# itself from then on. On a Steam Deck, run steamos-add-to-steam on the menu entry it prints.
set -euo pipefail
repo=${PKFORGE_REPO:-jimas21/PKForge-Linux}
top=${PKFORGE_DIR:-$HOME/Applications/PKForge}
mkdir -p "$top/app" "$HOME/.local/share/applications"
echo "$repo" > "$top/self-update"
if [ ! -x "$top/app/PKForge.App" ]; then
    curl -fL --proto =https "https://github.com/$repo/releases/latest/download/pkforge-linux-x64.tar.gz" | tar -xz -C "$top/app"
fi
entry="$HOME/.local/share/applications/pkforge.desktop"
cat > "$entry" <<END
[Desktop Entry]
Type=Application
Name=PKForge
Comment=Pokémon save editor and Bank
Exec="$top/app/pkforge.sh"
Icon=$top/app/icon.png
Terminal=false
Categories=Game;
END
chmod +x "$entry"
echo "Installed $(cat "$top/app/VERSION"). Menu entry: $entry"
