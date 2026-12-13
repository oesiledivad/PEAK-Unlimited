# PEAK Unlimited

> This is a fork of [PEAK Unlimited by glarmer](https://github.com/glarmer/PEAK-Unlimited), maintained at [oesiledivad/PEAK-Unlimited](https://github.com/oesiledivad/PEAK-Unlimited). It adds a new settings menu, loot scaling and the other changes in the [changelog](CHANGELOG.md). Where this page says "I" or "my" (Ko-fi, Discord, commissions, other mods), that is glarmer speaking. Please report bugs in this fork to its [GitHub issues](https://github.com/oesiledivad/PEAK-Unlimited/issues), not to glarmer.

Have more than 4 climbing-enthusiast friends? Want to scale the PEAKs with all of them? Well have I got the solution for you... <br>

![peakunlimited2](https://glarmer.xyz/images/head.png)

Introducing, "PEAK Unlimited", a mod for PEAK which raises the lobby max player count so that you may play with all of your friends, only the host needs to have this mod! 

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/Q5Q7IFRUH)

- Did you know? You can get help from myself via my [Discord server](https://discord.gg/cjzWT37abR)!

## Features:
- Raises the Max Player Count
- Adds extra marshmallows for all your friends! 
- Configurable via in game menu (F2 to Open) or via an easy to use config file!
- Fixes the end screen (non-hosts can optionally download to also have a fixed end screen)
- Allows the host to press "Next" for the whole lobby on the end screen
- Optionally lock the starting kiosk so only the host can start the game!
- Increases the backpack spawn rate in line with the original balance
- Puts more items in luggage for lobbies above 4 players (Luggage Loot Scaling), or a fixed number more in every piece at any lobby size (Cheat Luggage Items)
- Spawns marshmallows for late joiners!
- Fixes voice in lobbies of 6 or more: the game only has 4 voice groups, so players past the 4th other player lost their volume slider

## Settings menu

![The Lobby page of the settings menu: Max Players, Host Only Kiosk and Lobby Details](docs/images/menu-lobby.png)

![The Campfires page: extra campfire food, hot dog chance, late join food and the cheat food count](docs/images/menu-campfires.png)

![The Loot page: backpack and luggage settings, with a preview of what each campfire and piece of luggage gets](docs/images/menu-loot.png)

## Configuration
- Open the in-game menu with F2 (main menu, or a lobby you host). Every option can be changed there.
- The menu is drawn with [DearImGuiInjection](https://thunderstore.io/c/peak/p/penswer/DearImGuiInjection/), which is now a required dependency. It is a window you can move and resize, with a page list on the left: Lobby, Campfires, Loot, Voice, Experimental, Profiles, Players and Menu. While it is open, the game's menus behind it don't react to clicks.
- Click, or use Tab and the arrow keys with Space, to change settings. Sliders move with Left/Right when focused. A Reset button appears next to every setting that differs from its default. Hovering or focusing a setting shows its default and when it takes effect. Escape, the menu key or the Close button closes it. It opens on its own, without the DearImGuiInjection cursor key, so it never shows other mods' ImGui windows.
- Settings changed from their default get a Reset button. The line at the bottom of the window shows each setting's default, when a change takes effect, and why a setting is locked (for example, food and backpack options can't change mid-run).
- "Restore defaults" resets everything that isn't locked (press it again within 3 seconds to confirm).
- The menu key can be rebound from the menu or the configuration file.
- The Loot page shows what each campfire and piece of luggage gets at the current lobby size (or a full lobby, outside one) and, for the host, what was spawned this run: campfires, food, extra backpacks and extra luggage items.
- The Players page lists the players in the lobby: who is host, who runs PEAK Unlimited and which version. Players without the mod won't see the fixed end screen.
- As a guest, the menu key shows the host's settings read-only, if both of you run this fork's PEAK Unlimited 4.1 or newer.
- Configuration file: (steam directory)\PEAK\BepInEx\config\PEAKUnlimited.cfg
- Extra campfire food (marshmallows and hot dogs) may be turned off (it is on by default).
- Max Players can be changed inside a lobby you host and applies right away (never below the players already in it; the menu shows the lobby's real limit next to the setting when they differ).
- The default max is 20. Lower it if you know you won't be playing with that many people.
- Backpacks per Extra Player sets how fast backpacks scale with players above 4 (0.25 = one more per campfire for every 4 extra players).
- Can override the number of marshmallows, backpacks and extra luggage items with a fixed value (the Cheat settings).
- Profiles: in the Profiles page, pick a slot (1-3), then use "Save Settings to Profile" or "Load Settings from Profile". Profiles keep every setting except the menu key, and live in BepInEx\config as PEAKUnlimited.profile1.cfg to profile3.cfg. Loading leaves settings that are locked at that moment unchanged.

## Building
Requires the .NET SDK and an installed copy of PEAK. The project finds the game in the usual Steam library folders; if yours is somewhere else, pass it in:

```
dotnet build src/PEAKUnlimited/PEAKUnlimited.csproj -c Release -p:PeakDir="D:\Games\PEAK"
```

Add `-p:Deploy=true` to copy the built DLL into `BepInEx\plugins`. You can also set the `PEAK_DIR` environment variable instead of `-p:PeakDir`.

## My other mods

- [Hide and PEAK](https://thunderstore.io/c/peak/p/glarmer/Hide_and_PEAK_/) - Adds a Hide and Seek gamemode to PEAK!
- [Voice Volume Saver](https://thunderstore.io/c/peak/p/glarmer/PEAK_Voice_Volume_Saver/) - Saves the volume of all your friends, no more adjusting their volume every time you load in!
- [Discplacement](https://thunderstore.io/c/peak/p/glarmer/Discplacement/) - Turns the frisbee into a teleportation device with various balance settings
- [Badges for Boba's Hats](https://thunderstore.io/c/peak/p/glarmer/Badges_For_Bobas_Hats/) - Adds badges so you can earn boba's hats!
- [PEAK Unbound](https://thunderstore.io/c/peak/p/glarmer/PEAK_Unbound/) - Allows you to rebind your keys

## Commissions
Did you know I take commissions? Contact me on discord @glarmer if you'd like to discuss! Alternatively reach out to me via my [Discord server](https://discord.gg/cjzWT37abR). Note: All commissions must go through PayPal for the safety of you as a buyer and me as a seller.

## Manual Installation
Only the host needs to install! Automatic installation via Gale or R2ModMan is recommended!

1.) Download Bepinex from [here](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.3/BepInEx_win_x64_5.4.23.3.zip) <br>
2.) Extract the contents of that zip into your game directory (default: C:\Program Files (x86)\Steam\steamapps\common\PEAK) resulting in a folder that has the following files: <br>
![image](https://github.com/user-attachments/assets/403d9a1d-16a4-409c-a046-bc56141ac0ca) <br>
3.) Start the game and close it again, this does the first time set up for Bepinex. <br>
- Linux users: set the launch option `WINEDLLOVERRIDES="winhttp=n,b" %command%` before running the game.
  
4.) Install [DearImGuiInjection](https://thunderstore.io/c/peak/p/penswer/DearImGuiInjection/) the same way, extracting it into its own folder in ...\PEAK\BepInEx\plugins. The menu needs it. <br>
5.) Download the PEAK_Unlimited zip from this fork's [GitHub releases](https://github.com/oesiledivad/PEAK-Unlimited/releases) and extract PEAKUnlimited.dll into ...\PEAK\BepInEx\plugins. <br>
6.) Run the game <br>

## Important
- DO NOT UNDER ANY CIRCUMSTANCE COMPLAIN ABOUT BUGS TO THE DEVELOPERS WHILE USING MODS. UNINSTALL MODS IF YOU ENCOUNTER BUGS AND THEN REPORT THEM IF THEY ARE STILL PRESENT.
- Please search the PEAK Steam discussions if you face bugs as they are possibly caused by the game and not the mod. If you continue to experience issues then please reach out via the GitHub issues.
- Game may become unstable with high number of players as it requires more system resources.

Official pages for this fork:
- GitHub: https://github.com/oesiledivad/PEAK-Unlimited/

Official pages for the original mod by glarmer:
- Thunderstore: https://thunderstore.io/c/peak/p/glarmer/PEAK_Unlimited/
- GitHub: https://github.com/glarmer/PEAK-Unlimited/
- Nexus: https://www.nexusmods.com/peak/mods/37

Any other site may contain malware. Please make sure to download from one of these.

## Help
- You can find your PEAK folder by **right clicking the game in your Steam library** then > **Manage** > **Browse Local Files**
- You can get help from myself via my [Discord server](https://discord.gg/cjzWT37abR)!
- Please report issues with this fork to [its GitHub issues](https://github.com/oesiledivad/PEAK-Unlimited/issues). Issues with the original mod go to [glarmer's GitHub](https://github.com/glarmer/PEAK-Unlimited/) or the [steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3501916945&tscn=1750268995).

## Images
- Here are some fun pictures using the mod


![peakunlimited1](https://glarmer.xyz/images/1mNyvy8.png)

![peakunlimited1](https://glarmer.xyz/images/9pnQpW8.png)

![peakunlimited1](https://glarmer.xyz/images/W5183qL.png)

#### Yogscast Using PEAK Unlimited (Click for video!)
[![Yogscast Playing PEAK with PEAK Unlimited](https://img.youtube.com/vi/qvD8aKm7lH8/0.jpg)](https://youtu.be/qvD8aKm7lH8)
