using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using PEAKUnlimited.Configuration;
using PEAKUnlimited.Util.Debugging;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PEAKUnlimited;

public class ConfigurationHandler
{
    private ConfigFile _config;
    public InputAction MenuAction { get; set; }

    public static ConfigEntry<int> ConfigMaxPlayers;
    public ConfigEntry<bool> ConfigLockKiosk;
    public ConfigEntry<bool> ConfigLobbyDetails;
    public ConfigEntry<bool> ConfigExtraMarshmallows;
    public ConfigEntry<bool> ConfigLateMarshmallows;
    public ConfigEntry<int> ConfigCheatExtraMarshmallows;
    public ConfigEntry<bool> ConfigExtraBackpacks;
    public ConfigEntry<int> ConfigCheatExtraBackpacks;
    public ConfigEntry<float> ConfigBackpacksPerExtraPlayer;
    public ConfigEntry<float> ConfigLuggageLootScale;
    public ConfigEntry<int> ConfigCheatLuggageItems;
    public ConfigEntry<string> ConfigVisibleLogTypes;
    public ConfigEntry<float> ConfigHotDogChance;
    public ConfigEntry<string> ConfigMenuKey;
    public ConfigEntry<bool> ConfigVoiceFix;
    public ConfigEntry<bool> ConfigAllScoutsHelicopter;
    public ConfigEntry<bool> ConfigNamePlateFix;
    public ConfigEntry<int> ConfigMenuScale;
    public ConfigEntry<int> ConfigProfileSlot;
    
    
    public int MaxPlayers => ConfigMaxPlayers.Value;
    public bool LockKiosk => ConfigLockKiosk.Value;
    public bool IsLobbyDetailsEnabled => ConfigLobbyDetails.Value;
    public bool IsExtraMarshmallowsEnabled => ConfigExtraMarshmallows.Value;
    public bool IsLateMarshmallowsEnabled => ConfigLateMarshmallows.Value;
    public int CheatMarshmallows => ConfigCheatExtraMarshmallows.Value;
    public bool IsExtraBackpacksEnabled => ConfigExtraBackpacks.Value;
    public string VisibleLogTypes => ConfigVisibleLogTypes.Value;
    public int CheatBackpacks => ConfigCheatExtraBackpacks.Value;
    public int CheatLuggageItems => ConfigCheatLuggageItems.Value;
    public bool AllScoutsHelicopter => ConfigAllScoutsHelicopter.Value;
    public bool NamePlateFix => ConfigNamePlateFix.Value;

    public const int MenuScaleMin = -2;
    public const int MenuScaleMax = 8;

    /// <summary>Short key name for display, e.g. "&lt;Keyboard&gt;/f2" or "/Keyboard/f2" -> "F2".</summary>
    public string MenuKeyName => KeyName(ConfigMenuKey.Value);

    public static string KeyName(string controlPath)
    {
        if (string.IsNullOrWhiteSpace(controlPath)) return "?";
        string[] parts = controlPath.Split('/');
        return parts[^1].ToUpperInvariant();
    }
    
    
    public ConfigurationHandler(ConfigFile configFile)
    {
        _config = configFile;
        
        Plugin.Logger.LogInfo("ConfigurationHandler initialising");
        ConfigMaxPlayers = _config.Bind
        (
            "General",
            "MaxPlayers",
            20,
            "The maximum number of players you want to be able to join your lobby (Including yourself). Warning: untested, higher numbers may be unstable! Range: 1-30"
        );
        if (ConfigMaxPlayers.Value == 0)
        {
            ConfigMaxPlayers.Value = 1;
        }
        else if (ConfigMaxPlayers.Value > 30)
        {
            ConfigMaxPlayers.Value = 30;
        }
        Plugin.Logger.LogInfo("ConfigurationHandler: Max Players Loaded: " + ConfigMaxPlayers.Value);
        
        //ConfigMaxPlayers.SettingChanged += OnMaxPlayersChanged;
        
        ConfigLockKiosk = _config.Bind
        (
            "General",
            "LockKiosk",
            false,
            "Allows you to stop other players starting the game from the Airport Kiosk"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Lock Kiosk enabled: " + ConfigLockKiosk.Value);
        
        ConfigLobbyDetails = _config.Bind
        (
            "General",
            "LobbyDetails",
            true,
            "Prints the lobby details in the join log when a game is started"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Lobby details enabled: " + ConfigLobbyDetails.Value);
        
        ConfigExtraMarshmallows = _config.Bind
        (
            "General",
            "ExtraMarshmallows",
            true,
            "Controls whether additional marshmallows and hot dogs are spawned for the extra players"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Extra marshmallows enabled: " + ConfigExtraMarshmallows.Value);
        
        ConfigHotDogChance = _config.Bind
        (
            "General",
            "HotDogChance",
            0.375f,
            "Chance that each piece of campfire food spawned by the mod is a hot dog instead of a marshmallow. The mod spawns all campfire food, so this applies to every piece. Range: 0-1"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Hot dog chance set to: " + ConfigHotDogChance.Value);
        if (ConfigHotDogChance.Value < 0f)
        {
            ConfigHotDogChance.Value = 0f;
        }
        else if (ConfigHotDogChance.Value > 1f)
        {
            ConfigHotDogChance.Value = 1f;
        }
        
        ConfigExtraBackpacks = _config.Bind
        (
            "General",
            "ExtraBackpacks",
            true,
            "Controls whether additional backpacks have a chance to be spawned for extra players"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Extra backpacks enabled: " + ConfigExtraBackpacks.Value);

        ConfigBackpacksPerExtraPlayer = _config.Bind
        (
            "General",
            "BackpacksPerExtraPlayer",
            0.25f,
            "Extra backpacks per campfire for each player above 4, when ExtraBackpacks is on. 0.25 means one more backpack for every 4 extra players; fractions are a chance of one more. Range: 0-1"
        );
        ConfigBackpacksPerExtraPlayer.Value = Mathf.Clamp(ConfigBackpacksPerExtraPlayer.Value, 0f, 1f);
        Plugin.Logger.LogInfo("ConfigurationHandler: Backpacks per extra player: " + ConfigBackpacksPerExtraPlayer.Value);

        ConfigLuggageLootScale = _config.Bind
        (
            "General",
            "LuggageLootScale",
            0.5f,
            "How much luggage contents grow with players above 4. 0 = vanilla, 1 = in proportion to the lobby (12 players get 3x the items of 4), 0.5 = half of that. Range: 0-1"
        );
        ConfigLuggageLootScale.Value = Mathf.Clamp(ConfigLuggageLootScale.Value, 0f, 1f);
        Plugin.Logger.LogInfo("ConfigurationHandler: Luggage loot scale: " + ConfigLuggageLootScale.Value);

        ConfigCheatLuggageItems = _config.Bind
        (
            "General",
            "Cheat Luggage Items",
            0,
            "(Cheat, disabled by default) Adds this many items to every piece of luggage, whatever the lobby size, instead of Luggage Loot Scaling. Capped at 10."
        );
        ConfigCheatLuggageItems.Value = Mathf.Clamp(ConfigCheatLuggageItems.Value, 0, 10);
        Plugin.Logger.LogInfo("ConfigurationHandler: Cheat luggage items: " + ConfigCheatLuggageItems.Value);

        ConfigVisibleLogTypes = _config.Bind(
            "General",
            "VisibleLogTypes",
            $"{nameof(DebugLogType.PatchingLogic)}, {nameof(DebugLogType.NetworkingLogic)}",
            $"Determines what types of debug messages are visible in the Bepinex Logs, Options include: {string.Join(", ", Enum.GetNames(typeof(DebugLogType)))}"
        );
        Plugin.Logger.LogInfo($"ConfigurationHandler: Log Types Enabled: {ConfigVisibleLogTypes.Value}");
        
        ConfigLateMarshmallows = _config.Bind
        (
            "General",
            "LateJoinMarshmallows",
            true,
            "Controls whether additional marshmallows are spawned for players who join late (mid run), and removed for those who leave early"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Late Marshmallows enabled: " + ConfigLateMarshmallows.Value);

        ConfigCheatExtraMarshmallows = _config.Bind
        (
            "General",
            "Cheat Marshmallows",
            0,
            "(Cheat, disabled by default) Spawns this many marshmallows and hot dogs at every campfire instead of one per player. Works whether ExtraMarshmallows is on or off. Capped at 30."
        );
        if (ConfigCheatExtraMarshmallows.Value > 30)
        {
            ConfigCheatExtraMarshmallows.Value = 30;
        }
        else if (ConfigCheatExtraMarshmallows.Value < 0)
        {
            ConfigCheatExtraMarshmallows.Value = 0;
        }
        Plugin.Logger.LogInfo("ConfigurationHandler: Cheat Marshmallows set to: " + ConfigCheatExtraMarshmallows.Value);
        
        ConfigMenuKey = _config.Bind
        (
            "General",
            "Config Menu Key",
            "<Keyboard>/f2",
            "Control path for opening the mod configuration menu (e.g. <Keyboard>/f2, <Keyboard>/space, <Keyboard>/escape)"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Config Menu Key: " + ConfigMenuKey.Value);
        SetupInputAction();
        ConfigMenuKey.SettingChanged += OnMenuKeyChanged;
        
        ConfigCheatExtraBackpacks = _config.Bind
        (
            "General",
            "Cheat Backpacks",
            0,
            "(Cheat, disabled by default) Sets how many backpacks will spawn as a cheat, requires ExtraBackpacks to also be enabled. Capped at 10."
        );
        if (ConfigCheatExtraBackpacks.Value > 10)
        {
            ConfigCheatExtraBackpacks.Value = 10;
        }
        else if (ConfigCheatExtraBackpacks.Value < 0)
        {
            ConfigCheatExtraBackpacks.Value = 0;
        }
        Plugin.Logger.LogInfo("ConfigurationHandler: Cheat Backpacks set to: " + ConfigCheatExtraBackpacks.Value);
        
        ConfigVoiceFix = _config.Bind
        (
            "Experimental",
            "VoiceFix",
            true,
            "The game has 4 voice groups. In lobbies of 6 or more, players past the 4th other player get no group, so their voice skips the voice mixer and ignores their volume slider. This puts them in a shared group. Only affects those players; no restart needed."
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Voice fix enabled: " + ConfigVoiceFix.Value);
        
        ConfigAllScoutsHelicopter = _config.Bind
        (
            "Experimental",
            "AllScoutsInHelicopter",
            false,
            "If enabled, the mod will try to put all of the (alive) scouts into the helicopter when you escape."
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Helicopter fix enabled: " + ConfigAllScoutsHelicopter.Value);
        
        ConfigNamePlateFix = _config.Bind
        (
            "Extra",
            "Nameplate fix",
            true,
            "Fixes incorrect nameplates above people's heads. Should be on, only turn off if it is causing issues"
        );
        Plugin.Logger.LogInfo("ConfigurationHandler: Nameplate fix enabled: " + ConfigNamePlateFix.Value);

        ConfigMenuScale = _config.Bind
        (
            "Menu",
            "Scale",
            0,
            "Size of the in-game settings menu, in steps from the default (-2 to 8). Changed with +/- while the menu is open."
        );
        ConfigMenuScale.Value = Mathf.Clamp(ConfigMenuScale.Value, MenuScaleMin, MenuScaleMax);

        ConfigProfileSlot = _config.Bind
        (
            "Menu",
            "ProfileSlot",
            1,
            "Profile slot selected in the menu (1-3). Profiles are saved next to this file as PEAKUnlimited.profileN.cfg."
        );
        ConfigProfileSlot.Value = Mathf.Clamp(ConfigProfileSlot.Value, 1, ProfileStore.SlotCount);


        
        // BIG COMMENT SO I DON'T ACCIDENTALLY
        // PUT OPTIONS AFTER IT!
        Plugin.Logger.LogInfo("ConfigurationHandler initialised");
    }
    
    //private void OnMaxPlayersChanged(object sender, System.EventArgs e)
    //{
    //    NetworkConnector.MAX_PLAYERS = MaxPlayers;
    //    Plugin.Logger.LogInfo($"Set the Max Players to " + NetworkConnector.MAX_PLAYERS + "!");
    //}

    private void OnMenuKeyChanged(object sender, System.EventArgs e)
    {
        SetupInputAction();
    }
    
    private void SetupInputAction()
    {
        MenuAction?.Dispose();

        MenuAction = new InputAction(type: InputActionType.Button);
        MenuAction.AddBinding(ConfigMenuKey.Value);
        MenuAction.Enable();
    }
    
}