#nullable enable
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace PEAKUnlimited.Util;

/// <summary>
/// Every player running the mod publishes its version and ping as player properties, so the menu can list who has
/// the mod. Photon has no way to read another player's ping, so players without the mod show none.
/// </summary>
public static class LobbyPlayers
{
    private const string VersionKey = "PEAKUnlimited.Version";
    private const string PingKey = "PEAKUnlimited.Ping";
    private const float PublishInterval = 5f;
    private const int PingChangeToSend = 10;

    public readonly struct Entry
    {
        public readonly string Name;
        public readonly bool IsHost;
        public readonly bool IsLocal;
        public readonly string? ModVersion;
        public readonly int Ping;

        public Entry(string name, bool isHost, bool isLocal, string? modVersion, int ping)
        {
            Name = name;
            IsHost = isHost;
            IsLocal = isLocal;
            ModVersion = modVersion;
            Ping = ping;
        }
    }

    private static float _nextPublish;
    private static int _lastSentPing = int.MinValue;
    private static string? _lastRoom;

    public static void Tick()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.OfflineMode || PhotonNetwork.LocalPlayer == null)
        {
            _lastRoom = null;
            return;
        }
        if (Time.unscaledTime < _nextPublish) return;
        _nextPublish = Time.unscaledTime + PublishInterval;

        string room = PhotonNetwork.CurrentRoom.Name;
        int ping = PhotonNetwork.GetPing();
        bool newRoom = room != _lastRoom;
        if (!newRoom && Mathf.Abs(ping - _lastSentPing) < PingChangeToSend) return;

        var props = new Hashtable { { PingKey, ping } };
        if (newRoom) props[VersionKey] = Plugin.Version;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        _lastSentPing = ping;
        _lastRoom = room;
    }

    /// <summary>Players in the current room, host first; empty when not in an online room.</summary>
    public static List<Entry> Snapshot()
    {
        var list = new List<Entry>();
        if (!PhotonNetwork.InRoom || PhotonNetwork.OfflineMode) return list;

        foreach (Photon.Realtime.Player player in PhotonNetwork.PlayerList)
        {
            var props = player.CustomProperties;
            string? version = props != null && props.TryGetValue(VersionKey, out object v) ? v as string : null;
            int ping = props != null && props.TryGetValue(PingKey, out object p) && p is int i ? i : -1;
            if (player.IsLocal) ping = PhotonNetwork.GetPing();

            list.Add(new Entry(
                string.IsNullOrWhiteSpace(player.NickName) ? $"Player {player.ActorNumber}" : player.NickName,
                player.IsMasterClient, player.IsLocal, player.IsLocal ? Plugin.Version : version, ping));
        }

        list.Sort((a, b) => a.IsHost != b.IsHost ? (a.IsHost ? -1 : 1) : string.Compare(a.Name, b.Name, System.StringComparison.OrdinalIgnoreCase));
        return list;
    }

    public static int MaxPlayers => PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0;
}
