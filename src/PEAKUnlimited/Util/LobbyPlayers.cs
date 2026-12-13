#nullable enable
using System.Collections.Generic;
using Photon.Pun;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace PEAKUnlimited.Util;

/// <summary>
/// Every player running the mod publishes its version once per room as a player property, so the menu can list
/// who has the mod. Nothing else is shared.
/// </summary>
public static class LobbyPlayers
{
    private const string VersionKey = "PEAKUnlimited.Version";

    public readonly struct Entry
    {
        public readonly string Name;
        public readonly bool IsHost;
        public readonly bool IsLocal;
        public readonly string? ModVersion;

        public Entry(string name, bool isHost, bool isLocal, string? modVersion)
        {
            Name = name;
            IsHost = isHost;
            IsLocal = isLocal;
            ModVersion = modVersion;
        }
    }

    private static string? _publishedRoom;

    public static void Tick()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.OfflineMode || PhotonNetwork.LocalPlayer == null)
        {
            _publishedRoom = null;
            return;
        }

        string room = PhotonNetwork.CurrentRoom.Name;
        if (room == _publishedRoom) return;

        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { VersionKey, Plugin.Version } });
        _publishedRoom = room;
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

            list.Add(new Entry(
                string.IsNullOrWhiteSpace(player.NickName) ? $"Player {player.ActorNumber}" : player.NickName,
                player.IsMasterClient, player.IsLocal, player.IsLocal ? Plugin.Version : version));
        }

        list.Sort((a, b) => a.IsHost != b.IsHost ? (a.IsHost ? -1 : 1) : string.Compare(a.Name, b.Name, System.StringComparison.OrdinalIgnoreCase));
        return list;
    }

    public static int MaxPlayers => PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0;
}
