#nullable enable
using System;
using BepInEx.Logging;
using Peak.Network;
using PEAKUnlimited.Util.Debugging;
using Photon.Pun;
using Steamworks;

namespace PEAKUnlimited.Util;

/// <summary>
/// PEAK reads the max player count only when it creates the Photon room and the Steam lobby. When the host changes
/// Max Players while in a lobby, this applies the new limit to both right away, never below the players already in it.
/// </summary>
public static class MaxPlayersUpdater
{
    public static void Register()
    {
        ConfigurationHandler.ConfigMaxPlayers.SettingChanged += (_, _) => ApplyToCurrentLobby();
    }

    /// <summary>The limit the current lobby actually has, or null when not hosting one.</summary>
    public static int? CurrentLimit => CanApply ? PhotonNetwork.CurrentRoom.MaxPlayers : null;

    private static bool CanApply =>
        PhotonNetwork.InRoom && !PhotonNetwork.OfflineMode && PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null;

    public static void ApplyToCurrentLobby()
    {
        if (!CanApply) return;

        var room = PhotonNetwork.CurrentRoom;
        int limit = Math.Max(ConfigurationHandler.ConfigMaxPlayers.Value, room.PlayerCount);
        room.MaxPlayers = limit;

        bool steamUpdated = false;
        try
        {
            CSteamID lobby = SteamLobbyAPI.LobbyHandler.LobbySteamId;
            if (lobby.IsValid() && Steamworks.SteamMatchmaking.GetLobbyOwner(lobby) == SteamUser.GetSteamID())
                steamUpdated = Steamworks.SteamMatchmaking.SetLobbyMemberLimit(lobby, limit);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Couldn't update the Steam lobby limit: {e.Message}");
        }

        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info, DebugLogType.NetworkingLogic,
            $"Lobby limit set to {limit} (Photon room updated, Steam lobby {(steamUpdated ? "updated" : "not updated")})");
    }
}
