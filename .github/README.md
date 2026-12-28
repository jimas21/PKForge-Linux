# PKForge for Linux and SteamOS

An unofficial Linux build of [PKForge](https://github.com/sofianeelhor/PKForge), the Pokémon save
editor and Bank for Android by sofianeelhor. It runs full screen in Game Mode on a Steam Deck, with
the controller, and finds the saves of RetroArch, melonDS, Dolphin, Azahar, Eden, Citron and
others by itself, in the home folder and on SD cards.

It follows the Android app: every three hours a job looks for a new PKForge release, adds the
Linux part, runs all of PKForge's tests, starts the app once and publishes the result.

## Install

```bash
curl -fsSL https://github.com/jimas21/PKForge-Linux/releases/latest/download/install.sh | bash
steamos-add-to-steam ~/.local/share/applications/pkforge.desktop   # Steam Deck
```

It updates itself: a new version is downloaded while you use the app and is there at the next
start. The version before is kept, and comes back if the new one cannot start.

## Good to know

- Close the game before you edit its save. PKForge keeps a restore point of every save it changes.
- **ROM hacks**: a hack PKForge does not know can look like the original game, and an edit would
  ruin that save. Put the save's file name in `~/.config/PKForge.App/skip-saves.txt` (one per line,
  `*` matches anything) and PKForge never opens it.
- No sound yet, and no home-screen widgets.
- Problems with this build belong here, not with PKForge.

## Credits

PKForge is by [sofianeelhor](https://github.com/sofianeelhor/PKForge); the first Linux port is by
[americoperez49](https://github.com/americoperez49/PKForge_SteamOS_Support), on
[Avalonia's .NET MAUI backend](https://github.com/AvaloniaUI/Avalonia.Controls.Maui); the save
engine is [PKHeX](https://github.com/kwsch/PKHeX). GPLv3, like PKForge. Not affiliated with
Nintendo, Creatures, GAME FREAK or The Pokémon Company.
