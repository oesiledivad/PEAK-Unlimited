### Unreleased

* Menu text with a % sign shows correctly ("25% of the time" printed as "2530f the time"), and the host's setting values shown to guests are no longer read as format codes

### 4.1.0

* New setting: Cheat Luggage Items adds a fixed number of items (1-10) to every piece of luggage, even below 5 players
* Loot page shows the food, backpacks and luggage loot each campfire and piece of luggage gets at the lobby's size, and what the host spawned this run
* The settings menu is now drawn with DearImGuiInjection (new dependency): a movable, resizable window with a page list (Lobby, Campfires, Loot, Voice, Experimental, Profiles, Players, Menu) that blocks clicks to the game behind it, checkboxes and sliders, a Reset button per changed setting, and text size in the Menu tab
* Settings menu overhaul: readable colours, value column, • marks settings changed from default
* Status line: shows what each change did, when it takes effect, and why a setting is locked
* Backspace resets the selected setting; "Restore defaults" button (click twice to confirm)
* Escape closes the menu; the menu now goes through the game's window handling again
* Rebinding the menu key: Escape cancels, keys the menu uses are refused, and the new key no longer closes the menu right away
* Menu size is saved between sessions
* Mouse wheel only adjusts values while the pointer is over the menu
* Hot dog chance shown as a percentage and snapped to steps (no more 0.8049996)
* Join log shows the configured menu key instead of always F2
* Log types setting is logged correctly; max players description matches its 1-30 range
* Friend lobby prototype (Z key) only runs in debug builds
* Build finds the game in common Steam library folders, accepts -p:PeakDir or PEAK_DIR, and can deploy with -p:Deploy=true
* The menu scrolls when it doesn't fit the screen; smallest size raised so text stays readable
* Restore defaults and the size buttons work from the keyboard; locked settings can be focused to read why
* Pressing the menu key as a guest says why nothing opens
* Cheat Backpacks is locked until Extra Backpacks is on; hot dog chance and Cheat Marshmallows descriptions corrected
* Rebinding warns before taking a key the game uses
* Restore defaults confirmation expires after 3 seconds
* Same names for campfire food and the kiosk lock in the menu and the join log
* Normal marshmallow respawn messages are logged as info instead of errors
* Late-join campfire food keeps the vanilla cap of 4 when Extra Campfire Food is off
* New setting: Backpacks per Extra Player (default 0.25, the old fixed rate)
* Guests running the mod can press the menu key to see the host's settings (read-only, updates live)
* Profiles: save and load your settings in 3 slots from the menu (files PEAKUnlimited.profile1-3.cfg in BepInEx/config)
* Luggage Loot Scaling: luggage holds more items in lobbies above 4 players (default 50%, 0 = vanilla, 100% = in proportion to the lobby)
* Player list in the menu: everyone in the lobby, who is host, who runs PEAK Unlimited (and its version)
* Max Players can be changed inside a lobby you host (airport or mid-run): the Photon room and Steam lobby limits update right away, never below the players already in it
* Voice fix rewritten and on by default: it only steps in for players past the 4th other player (where the game runs out of voice groups), needs no restart, and no longer makes passed-out or dead players sound at full volume

### 2.7.2 to 4.0.0

* No entries were written for these versions. See the git history from July 2025 to August 2026.

### 2.7.1

* README Edit

### 2.5.0 - 2.7.0

* Fixed the end screen
* Made it so the host can press "Next" on the end screen and skip it for all players (means that other players don't need the mod installed, however, if they do install it they should see a fixed end screen also)

### 2.4.0

* Fixed 2 marshmallows in alpine always spawning underground
* Fixed caldera marshmallows floating just above the ground
* Fixed cheat marshmallows spawning an extra marshmallow if there are less than 4 players

### 2.3.2

* README changes as wording was confusing some people

### 2.3.1

* Add a host check and change get ground method

### 2.3.0

* Change the method of setting max player count so that its more compatible with things like the new lobby privacy settings

### 2.2.3

* Removes a test spawn marshmallow Keybind I mistakenly forgot to remove from the prior release.
* Add link to PeakUnlimitedEndScreen mod by kaosz in readme

### 2.2.2

* Rewrite the marshmallow code to be more reliable.
* Restore config option to set a desired amount of marshmallows.

### 2.2.1

* Revert 2.2.0, back to 2.1.1 (2.2.0 broke extra marshmallows, will fix 2.2.0 in 2.2.2)

### 2.2.0

* Removes some debug stuff
* Adds a configuration setting to cheat in even more marshmallows!

### 2.1.1

* Accidentally left debug +20 marshmallows in 2.1.0, this fixes that. Now the correct amount of marshmallows will spawn. Sorry, I pulled an all nighter testing the marshmallow stuff!

### 2.1.0

* Added rotation to marshmallows for nicer visual effect
* Added a changelog

### 2.0.0 (Marshmallows!)

* Added configurable extra marshmallows for the additional players

### 1.3.0

* Edited the max player cap to lessen strain on servers

### 1.0.0 - 1.2.7

* Various README improvements
* Images
* Icon updates
* BepInEx version change
* A couple minor code changes
