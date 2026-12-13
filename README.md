# PEAK Unlimited

A personal fork of the PEAK Unlimited mod for PEAK. It raises the lobby's player limit above 4 and scales food, backpacks and luggage loot to match. This fork rewrites the settings menu and adds the loot preview, profiles, a player list and the other changes in the [changelog](CHANGELOG.md).

Only the host needs the mod. Guests who also install it get the fixed end screen and can read the host's settings.

## Features
- Raises the max player count (default 20, up to 30)
- Extra campfire food, so every player gets a marshmallow or hot dog
- More backpacks at each campfire for players above 4
- More items in luggage for players above 4 (Luggage Loot Scaling), or a fixed number more at any lobby size (Cheat Luggage Items)
- Campfire food for players who join mid-run
- Fixes the end screen, and lets the host press "Next" for the whole lobby
- Optionally locks the starting kiosk so only the host can start the run
- Fixes voice in lobbies of 6 or more: the game has only 4 voice groups, so players past the 4th other player lost their volume slider
- Settings menu in game (F2), plus a config file

## Settings menu

![The Lobby page of the settings menu: Max Players, Host Only Kiosk and Lobby Details](docs/images/menu-lobby.png)

![The Campfires page: extra campfire food, hot dog chance, late join food and the cheat food count](docs/images/menu-campfires.png)

![The Loot page: backpack and luggage settings, with a preview of what each campfire and piece of luggage gets](docs/images/menu-loot.png)

## Manual installation

You need PEAK on Steam, on Windows. Close the game before you start.

1. **Find the game folder.** In Steam, right-click PEAK > Manage > Browse local files. The folder that opens holds `PEAK.exe`; this guide calls it the PEAK folder.
2. **Install BepInEx 5.** Download [BepInEx_win_x64_5.4.23.3.zip](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.3/BepInEx_win_x64_5.4.23.3.zip) and extract it into the PEAK folder, so `winhttp.dll`, `doorstop_config.ini` and a `BepInEx` folder sit next to `PEAK.exe`.
3. **Run PEAK once and close it.** BepInEx creates its `plugins` and `config` folders on that first launch. On Linux (Proton), set the launch option `WINEDLLOVERRIDES="winhttp=n,b" %command%` first.
4. **Install DearImGuiInjection.** The settings menu needs it. Download it with "Manual Download" on its [Thunderstore page](https://thunderstore.io/c/peak/p/penswer/DearImGuiInjection/) and put its files in `BepInEx\plugins\DearImGuiInjection\`. If the zip holds a `plugins` folder, copy what is inside that folder. When you are done, `BepInEx\plugins\DearImGuiInjection\DearImGuiInjection.dll` exists.
5. **Install PEAK Unlimited.** Download `PEAK_Unlimited-<version>.zip` from the [latest release](https://github.com/oesiledivad/PEAK-Unlimited/releases/latest) and copy `PEAKUnlimited.dll` from it into `BepInEx\plugins\`. The other files in the zip aren't needed.
6. **Start PEAK.** On the main menu, press F2: the settings window opens.

The folder ends up like this:

```
PEAK\
  PEAK.exe
  winhttp.dll
  doorstop_config.ini
  BepInEx\
    config\PEAKUnlimited.cfg        (created on the first launch with the mod)
    plugins\
      PEAKUnlimited.dll
      DearImGuiInjection\
        DearImGuiInjection.dll
        ImGui.NET.dll
        cimgui.dll
        ...
```

**Checking it loaded.** If F2 does nothing, open `BepInEx\LogOutput.log` and search for `PEAKUnlimited`. `Loading [PEAKUnlimited` followed by the version means it loaded. `missing dependencies` next to it means DearImGuiInjection isn't in place (step 4). No mention at all means the DLL is in the wrong folder, or BepInEx isn't running (steps 2 and 3).

**Updating.** Close the game and replace `PEAKUnlimited.dll` with the new one. Your settings in `BepInEx\config\PEAKUnlimited.cfg` are kept.

**Uninstalling.** Delete `BepInEx\plugins\PEAKUnlimited.dll`, and `BepInEx\config\PEAKUnlimited*.cfg` if you don't want to keep the settings. To remove every mod, delete `winhttp.dll` and the `BepInEx` folder.

## Configuration
- Open the menu with F2 on the main menu or in a lobby you host. Every option can be changed there.
- The window moves and resizes, with a page list on the left: Lobby, Campfires, Loot, Voice, Experimental, Profiles, Players and Menu. While it is open, the game's menus behind it don't react to clicks.
- Click, or use Tab and the arrow keys with Space, to change settings. Sliders move with Left/Right when focused. Escape, the menu key or the Close button closes the window. It opens on its own, without the DearImGuiInjection cursor key, so it never shows other mods' ImGui windows.
- A Reset button appears next to every setting that differs from its default. The line at the bottom of the window shows a setting's default, when a change takes effect, and why a setting is locked (food and backpack options can't change mid-run).
- "Restore defaults" resets everything that isn't locked (press it again within 3 seconds to confirm).
- The menu key can be rebound from the Menu page or the config file.
- The Loot page shows what each campfire and piece of luggage gets at the current lobby size (or a full lobby, outside one) and, for the host, what was spawned this run.
- The Players page lists the players in the lobby: who is host, who runs PEAK Unlimited and which version. Players without the mod don't get the fixed end screen.
- As a guest, the menu key shows the host's settings read-only, if both of you run this fork at 4.1 or newer.
- Max Players can be changed inside a lobby you host and applies right away, never below the players already in it.
- Backpacks per Extra Player sets how fast backpacks scale with players above 4 (0.25 = one more per campfire for every 4 extra players).
- The Cheat settings fix the number of campfire food, backpacks or extra luggage items, whatever the lobby size.
- Profiles: on the Profiles page, pick a slot (1-3), then save to it or load from it. Profiles keep every setting except the menu key and live in `BepInEx\config` as `PEAKUnlimited.profile1.cfg` to `profile3.cfg`.
- Config file: `BepInEx\config\PEAKUnlimited.cfg` in the PEAK folder.

## Building
Requires the .NET SDK and an installed copy of PEAK with BepInEx and DearImGuiInjection. The project finds the game in the usual Steam library folders; if yours is somewhere else, pass it in:

```
dotnet build src/PEAKUnlimited/PEAKUnlimited.csproj -c Release -p:PeakDir="D:\Games\PEAK"
```

Add `-p:Deploy=true` to copy the built DLL into `BepInEx\plugins`. You can also set the `PEAK_DIR` environment variable instead of `-p:PeakDir`.

## Notes
- Large lobbies need more CPU, memory and bandwidth, so the game can get less stable as the player count grows.
- If something breaks, remove the mods and try again before blaming the game. Bugs in this fork go to its [GitHub issues](https://github.com/oesiledivad/PEAK-Unlimited/issues).

## License
GPL-3.0, like the mod it forks. See [LICENSE](LICENSE).
