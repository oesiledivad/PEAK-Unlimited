#nullable enable
using System.Collections.Generic;
using System.Text;
using PEAKUnlimited.Configuration;
using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace PEAKUnlimited.Util;

/// <summary>
/// The host publishes its settings in a room property so guests running the mod can read them.
/// Guests without the mod ignore the property.
/// </summary>
public static class HostSettings
{
    public const string RoomPropertyKey = "PEAKUnlimited.Settings";
    private const float PublishInterval = 1f;

    private static string? _lastPublished;
    private static string? _lastRoom;
    private static float _nextCheck;

    /// <summary>Called every frame by the plugin; publishes when the host's settings or room change.</summary>
    public static void Tick(IReadOnlyList<Option> options)
    {
        if (Time.unscaledTime < _nextCheck) return;
        _nextCheck = Time.unscaledTime + PublishInterval;

        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null)
        {
            _lastPublished = null;
            return;
        }

        string roomName = PhotonNetwork.CurrentRoom.Name;
        string payload = Build(options);
        if (payload == _lastPublished && roomName == _lastRoom) return;

        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { RoomPropertyKey, payload } });
        _lastPublished = payload;
        _lastRoom = roomName;
    }

    /// <summary>First line is the host's mod version, then one "label TAB value" line per setting.</summary>
    private static string Build(IReadOnlyList<Option> options)
    {
        var sb = new StringBuilder(Plugin.Version);
        foreach (var option in options)
        {
            if (!option.IsSharedWithGuests) continue;
            sb.Append('\n').Append(Clean(option.Label)).Append('\t').Append(Clean(option.DisplayValue()));
        }
        return sb.ToString();
    }

    private static string Clean(string text) => text.Replace('\t', ' ').Replace('\n', ' ');

    /// <summary>The published settings of the current room, or null when there are none.</summary>
    public static string? ReadFromRoom()
    {
        var room = PhotonNetwork.CurrentRoom;
        if (room == null || room.CustomProperties == null) return null;
        return room.CustomProperties.TryGetValue(RoomPropertyKey, out object value) ? value as string : null;
    }

    public static bool TryParse(string? payload, out string version, out List<(string Label, string Value)> rows)
    {
        version = "";
        rows = new List<(string, string)>();
        if (string.IsNullOrEmpty(payload)) return false;

        string[] lines = payload!.Split('\n');
        version = lines[0];
        for (int i = 1; i < lines.Length; i++)
        {
            int tab = lines[i].IndexOf('\t');
            if (tab <= 0) continue;
            rows.Add((lines[i].Substring(0, tab), lines[i].Substring(tab + 1)));
        }
        return true;
    }
}
