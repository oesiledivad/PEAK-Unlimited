using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Peak.Network;
using PEAKUnlimited.Configuration;
using PEAKUnlimited.LobbyMenu;
using PEAKUnlimited.Patches;
using PEAKUnlimited.Patches.Voice;
using PEAKUnlimited.Util;
using PEAKUnlimited.Util.Debugging;
using Photon.Pun;
using Photon.Realtime;
using Steamworks;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

#nullable enable annotations
namespace PEAKUnlimited;

[BepInAutoPlugin]
[BepInDependency("iDeathHD.DearImGuiInjection")]
public partial class Plugin : BaseUnityPlugin
{
    internal new static ManualLogSource Logger;
    public static ConfigurationHandler ConfigurationHandler;
    private readonly Harmony _harmony = new(Id);
    public static readonly HashSet<Campfire> CampfireList = new();
    public const int VanillaMaxPlayers = 4;
    public static readonly Dictionary<Campfire, HashSet<GameObject>> Marshmallows = new();
    public static bool HasHostStarted = false;

    private ModConfigurationUI _modConfigurationUIComponent;
    private List<Option> _options = new();
    private GameObject _modUIGameObject;

    private void Awake()
    {
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {Id} is loaded!");
        ConfigurationHandler = new ConfigurationHandler(Config);
        
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info, DebugLogType.NetworkingLogic,$"Pre-max-players change: {NetworkingUtilities.MAX_PLAYERS}! Applying patch...");
        _harmony.PatchAll(typeof(NetworkingUtilitiesGetMaxPlayersPatch));
        var value = typeof(NetworkingUtilities).GetProperty("MAX_PLAYERS").GetValue(null);
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info, DebugLogType.NetworkingLogic,$"Post-max-players patch: {value}");
        
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info, DebugLogType.PatchingLogic,$"Plugin {Id} set the Max Players to " + ConfigurationHandler.ConfigMaxPlayers.Value + "!");

        _harmony.PatchAll(typeof(NetworkingUtilitiesHostRoomOptionsPatch));
        
        //Extra marshmallow and backpack patches
        _harmony.PatchAll(typeof(CampfireAwakePatch));
        _harmony.PatchAll(typeof(OnPlayerLeftRoomPatch));
        _harmony.PatchAll(typeof(OnPlayerEnteredRoomPatch));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"Marshmallow patches successful!");

        //Lock Airport Kiosk Patches
        _harmony.PatchAll(typeof(StartGamePatch));
        _harmony.PatchAll(typeof(LoadIslandMasterPatch));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"Kiosk patches successful!");
        
        //End screen patches
        _harmony.PatchAll(typeof(EndSequenceRoutinePatch));
        _harmony.PatchAll(typeof(WaitingForPlayersUIPatch));
        _harmony.PatchAll(typeof(EndScreenStartPatch));
        _harmony.PatchAll(typeof(EndScreenNextPatch));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"End screen patches successful!");
        
        //In-game message patches
        _harmony.PatchAll(typeof(PlayerConnectionLogAwakePatch));
        _harmony.PatchAll(typeof(PlayClickedPatch));
        _harmony.PatchAll(typeof(LeaveLobbyPatch));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"Player connection log patches successful!");
        
        //Voice for 6+ players: only steps in when the game runs out of voice groups; the setting is read live
        _harmony.PatchAll(typeof(PlayerHandlerAssignMixerGroupPatch));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info, DebugLogType.PatchingLogic, "Voice patches successful!");
        
        //Disable vanilla marshmallow patch
        _harmony.PatchAll(typeof(SingleItemSpawnerTrySpawnItemsPatch));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"Item Spawner patches successful!");

        //Extra luggage loot for big lobbies
        _harmony.PatchAll(typeof(LuggageSpawnItemsPatch));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"Luggage patches successful!");

        //Extra audio sliders patch
        _harmony.PatchAll(typeof(AudioLevelsInitNavigationPatch));


        _harmony.PatchAll(typeof(UIPlayerNamesPatches));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"Nameplate patches successful!");
        
        _harmony.PatchAll(typeof(PeakHandlerPatches));
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info,DebugLogType.PatchingLogic,"Helicopter patches successful!");
        
        MaxPlayersUpdater.Register();

        //Settings menu: the game's UI behind it ignores clicks while it's open
        _harmony.PatchAll(typeof(EventSystemUpdatePatch));

        //Mod Configuration Menu
        _modUIGameObject = new GameObject("PEAKUnlimitedUI");
        DontDestroyOnLoad(_modUIGameObject);
        _modConfigurationUIComponent = _modUIGameObject.AddComponent<ModConfigurationUI>();
        string? InLobby() => PhotonNetwork.InRoom ? "leave the lobby to change this" : null;
        string? OnIsland() => PhotonNetwork.InRoom && GameHandler.IsOnIsland ? "can't be changed during a run" : null;
        const string NextRun = "Applies from the next run";
        _options = new List<Option>();
        AddSection("Lobby",
            WithNote(Option.Int("Max Players", ConfigurationHandler.ConfigMaxPlayers, 1, 30,
                format: v => MaxPlayersUpdater.CurrentLimit is int limit && limit != v ? $"{v} (lobby: {limit})" : v.ToString()),
                "In a lobby you host it applies right away, but never below the players already in it"),
            WithNote(Option.Bool("Host Only Kiosk", ConfigurationHandler.ConfigLockKiosk, disabledReason: OnIsland), "Only the host can start the run from the airport kiosk"),
            WithNote(Option.Bool("Lobby Details", ConfigurationHandler.ConfigLobbyDetails, disabledReason: OnIsland), "Lists these settings in the join log when the lobby starts"));
        AddSection("Campfires",
            WithNote(Option.Bool("Extra Campfire Food", ConfigurationHandler.ConfigExtraMarshmallows, disabledReason: OnIsland), NextRun),
            WithNote(Option.Float("Hot Dog Chance", ConfigurationHandler.ConfigHotDogChance, 0f, 1f, 0.025f, disabledReason: OnIsland, format: v => $"{v * 100f:0.#}%"), "Share of all campfire food that spawns as hot dogs instead of marshmallows"),
            WithNote(Option.Bool("Late Join Campfire Food", ConfigurationHandler.ConfigLateMarshmallows, disabledReason: OnIsland), "Adds food for players who join mid-run, removes it when they leave"),
            WithNote(Option.Int("Cheat Campfire Food", ConfigurationHandler.ConfigCheatExtraMarshmallows, 0, 30, disabledReason: OnIsland, format: v => v == 0 ? "OFF" : v.ToString()), "Fixed amount of food at every campfire, with or without Extra Campfire Food. OFF uses one per player"));
        AddSection("Loot",
            WithNote(Option.Bool("Extra Backpacks", ConfigurationHandler.ConfigExtraBackpacks, disabledReason: OnIsland), NextRun),
            WithNote(Option.Float("Backpacks per Extra Player", ConfigurationHandler.ConfigBackpacksPerExtraPlayer, 0f, 1f, 0.05f,
                disabledReason: () => OnIsland() ?? (ConfigurationHandler.ConfigExtraBackpacks.Value ? null : "turn on Extra Backpacks first"),
                format: v => v.ToString("0.00")), "Per campfire, for each player above 4. 0.25 = one more for every 4 extra players. Cheat Backpacks overrides it"),
            WithNote(Option.Int("Cheat Backpacks", ConfigurationHandler.ConfigCheatExtraBackpacks, 0, 10, disabledReason: () => OnIsland() ?? (ConfigurationHandler.ConfigExtraBackpacks.Value ? null : "turn on Extra Backpacks first"), format: v => v == 0 ? "OFF" : v.ToString()), "Fixed number of backpacks. OFF scales with players"),
            WithNote(Option.Float("Luggage Loot Scaling", ConfigurationHandler.ConfigLuggageLootScale, 0f, 1f, 0.05f,
                format: v => v <= 0f ? "OFF" : $"{v * 100f:0}%"),
                "Extra items in luggage for players above 4. 100% = in proportion to the lobby (12 players: 3x). Applies to luggage opened from now on"),
            WithNote(Option.Int("Cheat Luggage Items", ConfigurationHandler.ConfigCheatLuggageItems, 0, 10,
                format: v => v == 0 ? "OFF" : $"+{v}"),
                "Fixed number of extra items in every piece of luggage, even below 5 players. OFF uses Luggage Loot Scaling"));
        AddSection("Voice",
            WithNote(Option.Bool("Voice Fix for 6+ Players", ConfigurationHandler.ConfigVoiceFix),
                "The game has 4 voice groups; from the 5th other player on, voices share one. Applies to players who load in after the change"));
        AddSection("Experimental",
            WithNote(Option.Bool("All Scouts in Helicopter", ConfigurationHandler.ConfigAllScoutsHelicopter, disabledReason: InLobby), "Puts every living scout in the helicopter at the end"));
        AddSection("Profiles",
            MenuState(WithNote(Option.Int("Profile", ConfigurationHandler.ConfigProfileSlot, 1, ProfileStore.SlotCount,
                format: ProfileStore.Describe), "Pick a slot, then save to it or load from it")),
            WithNote(Option.Action("Save Settings to Profile", () => "", () => ProfileStore.Save(_options, ConfigurationHandler.ConfigProfileSlot.Value)),
                "Saves every setting except the menu key"),
            WithNote(Option.Action("Load Settings from Profile", () => "",
                () => ProfileStore.Load(_options, ConfigurationHandler.ConfigProfileSlot.Value),
                disabledReason: () => ProfileStore.Exists(ConfigurationHandler.ConfigProfileSlot.Value) ? null : $"profile {ConfigurationHandler.ConfigProfileSlot.Value} is empty"),
                "Settings that are locked right now are left as they are"));
        AddSection("Menu",
            Option.InputAction("Menu Key", ConfigurationHandler.ConfigMenuKey));
        _modConfigurationUIComponent.Init(_options);
        
        #if DEBUG
        Logger.LogInfo("Debug patches!");
        _harmony.PatchAll(typeof(SteamLobbyAPIPlayerIsInLobbyPatch));
        #endif
    }

    private void AddSection(string section, params Option[] options)
    {
        foreach (var option in options)
        {
            option.Section = section;
            _options.Add(option);
        }
    }

    private static Option MenuState(Option option)
    {
        option.IsMenuState = true;
        return option;
    }

    private static Option WithNote(Option option, string note)
    {
        option.ChangeNote = note;
        return option;
    }

    private void Update()
    {
        if (ConfigurationHandler.MenuAction != null && ConfigurationHandler.MenuAction.WasPerformedThisFrame()
            && Time.frameCount != ModConfigurationUI.LastRebindFrame
            && ModConfigurationUI.Instance != null)
        {
            if (CanOpenMenu())
                ModConfigurationUI.Instance.ToggleMenu();
            else if (!ModConfigurationUI.Instance.OpenHostSettings())
                ModConfigurationUI.Instance.ShowNotice(PhotonNetwork.InRoom
                    ? "This lobby's host isn't running PEAK Unlimited 4.0 or newer, so their settings can't be shown"
                    : "PEAK Unlimited settings can only be changed by the host, or from the main menu");
        }

        HostSettings.Tick(_options);
        LobbyPlayers.Tick();

        #if DEBUG
        // Friend lobby menu prototype, not finished yet.
        if (Input.GetKeyDown(KeyCode.Z))
        {
            if (GameObject.Find("FriendLobbyUI") == null)
            {
                GameObject original = GameObject.Find("NextLevelUI");
                if (original == null)
                {
                    Logger.LogError($"Invite UI couldn't be made, original UI is not found");
                    return;
                }
                GameObject unlimitedLobbyUI = Instantiate(original, original.transform.parent);
                unlimitedLobbyUI.gameObject.name = "FriendLobbyUI";
                unlimitedLobbyUI.AddComponent<FriendLobbyMenu>();
            }
        }
        #endif
    }

    /// <summary>The menu opens in the main menu and in lobbies you host (settings only apply on the host).</summary>
    private static bool CanOpenMenu()
    {
        if (ModConfigurationUI.Instance != null && ModConfigurationUI.Instance.isOpen) return true;
        // In an online room only the master client's settings apply; isHost can be left over from an earlier lobby.
        if (PhotonNetwork.InRoom && !PhotonNetwork.OfflineMode) return PhotonNetwork.IsMasterClient;
        if (PlayerConnectionLogAwakePatch.isHost) return true;
        var presence = GameHandler.GetService<RichPresenceService>();
        return presence != null && presence._presence.State == RichPresenceState.Status_MainMenu;
    }

    void OnDestroy()
    {
        _harmony.UnpatchSelf();
        Destroy(_modUIGameObject);
        Logger.LogInfo($"Plugin {Name} unloaded!");
    }
}