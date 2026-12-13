using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;
using Photon.Pun;
using PEAKUnlimited.Util;
using PEAKUnlimited.Util.Debugging;
using UnityEngine;

namespace PEAKUnlimited.Patches;

/// <summary>
/// Adds items to luggage for players above 4. Spawner.SpawnItems only runs on the master client; the items added
/// here go into the returned list, which the game records in its spawn history, so a reloaded save gets them back.
/// </summary>
public class LuggageSpawnItemsPatch
{
    private static bool _spawningExtra;

    [HarmonyPatch(typeof(Spawner), nameof(Spawner.SpawnItems))]
    [HarmonyPostfix]
    static void Postfix(Spawner __instance, List<Transform> spawnSpots, ref List<PhotonView> __result)
    {
        if (_spawningExtra || __result == null || !PhotonNetwork.IsMasterClient) return;
        // RespawnChest is the revive coffin; only real luggage gets extra loot.
        if (__instance is not Luggage || __instance is RespawnChest) return;

        if (spawnSpots == null || spawnSpots.Count == 0) return;
        float scale = Plugin.ConfigurationHandler.ConfigLuggageLootScale.Value;
        int cheat = Plugin.ConfigurationHandler.CheatLuggageItems;
        int extraPlayers = PhotonNetwork.CurrentRoom == null ? 0 : PhotonNetwork.CurrentRoom.PlayerCount - Plugin.VanillaMaxPlayers;

        int count;
        if (cheat > 0)
        {
            count = cheat;
        }
        else
        {
            if (scale <= 0f || extraPlayers <= 0) return;
            // Vanilla luggage is balanced for 4 players: at scale 1 the loot grows in proportion to the lobby.
            float extra = spawnSpots.Count * extraPlayers / (float)Plugin.VanillaMaxPlayers * scale;
            count = (int)extra;
            if (Random.Range(0f, 1f) < extra - count) count++;
        }
        if (count <= 0) return;

        var spots = new List<Transform>(count);
        for (int i = 0; i < count; i++)
            spots.Add(spawnSpots[i % spawnSpots.Count]);

        List<PhotonView> added;
        _spawningExtra = true;
        try
        {
            added = __instance.SpawnItems(spots);
        }
        finally
        {
            _spawningExtra = false;
        }

        // Items share spawn spots with the originals; spread them so they don't start inside each other.
        foreach (var view in added)
        {
            if (view == null) continue;
            Vector2 nudge = Random.insideUnitCircle * 0.25f;
            view.transform.position += new Vector3(nudge.x, 0.15f, nudge.y);
        }

        __result.AddRange(added);
        LootReport.RecordLuggage(spawnSpots.Count, added.Count, PhotonNetwork.CurrentRoom!.PlayerCount);
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info, DebugLogType.LuggageLogic,
            cheat > 0
                ? $"{__instance.name}: {spawnSpots.Count} items plus {added.Count} (Cheat Luggage Items)"
                : $"{__instance.name}: {spawnSpots.Count} items plus {added.Count} for {extraPlayers} extra players");
    }
}
