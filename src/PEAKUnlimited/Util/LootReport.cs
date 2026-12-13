#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PEAKUnlimited.Util;

/// <summary>
/// What the mod spawned this run, and what it would spawn for a given lobby size, for the menu's Loot page.
/// Written by the spawn patches and read by the menu, both on the main thread. Only the host spawns loot,
/// so a guest's report stays empty.
/// </summary>
public static class LootReport
{
    public static int Campfires { get; private set; }
    public static int CampfireFood { get; private set; }
    public static int ExtraBackpacks { get; private set; }
    public static int Luggage { get; private set; }
    public static int LuggageExtraItems { get; private set; }

    public static string LastCampfire { get; private set; } = "";
    public static string LastLuggage { get; private set; } = "";

    // Food and backpacks for one campfire are added by separate calls; both land on the same line.
    private static int _lastFood = -1;
    private static int _lastBackpacks = -1;
    private static int _lastPlayers;

    public static void Reset()
    {
        Campfires = CampfireFood = ExtraBackpacks = Luggage = LuggageExtraItems = 0;
        LastCampfire = LastLuggage = "";
        _lastFood = _lastBackpacks = -1;
    }

    public static void RecordCampfire(int players)
    {
        Campfires++;
        _lastFood = _lastBackpacks = -1;
        _lastPlayers = players;
        UpdateLastCampfire();
    }

    public static void RecordFood(int count)
    {
        CampfireFood += count;
        _lastFood = count;
        UpdateLastCampfire();
    }

    public static void RecordBackpacks(int extra)
    {
        ExtraBackpacks += Math.Max(0, extra);
        _lastBackpacks = Math.Max(0, extra);
        UpdateLastCampfire();
    }

    public static void RecordLuggage(int vanillaItems, int extraItems, int players)
    {
        Luggage++;
        LuggageExtraItems += extraItems;
        LastLuggage = $"{vanillaItems} items + {extraItems} extra, {players} players";
    }

    private static void UpdateLastCampfire()
    {
        var parts = new List<string>();
        parts.Add(_lastFood >= 0 ? $"{_lastFood} food" : "no food");
        if (_lastBackpacks >= 0) parts.Add($"{_lastBackpacks + 1} backpacks");
        parts.Add($"{_lastPlayers} players");
        LastCampfire = string.Join(", ", parts);
    }

    /// <summary>Rows describing what each campfire and piece of luggage gets with this many players.</summary>
    public static List<(string Label, string Value)> Preview(int players)
    {
        var config = Plugin.ConfigurationHandler;
        var rows = new List<(string, string)>();
        int extraPlayers = Math.Max(0, players - Plugin.VanillaMaxPlayers);

        int food = Utility.FoodPerCampfire(players);
        string foodNote = config.CheatMarshmallows != 0 ? " (cheat)" : "";
        float hotDog = Mathf.Clamp01(config.ConfigHotDogChance.Value);
        rows.Add(("Food per campfire", $"{food}{foodNote}, each a hot dog {Percent(hotDog)} of the time"));

        if (config.CheatBackpacks != 0)
            rows.Add(("Backpacks per campfire", $"{config.CheatBackpacks} (cheat)"));
        else if (!config.IsExtraBackpacksEnabled)
            rows.Add(("Backpacks per campfire", "1 (extra backpacks off)"));
        else
        {
            double extra = extraPlayers * config.ConfigBackpacksPerExtraPlayer.Value;
            rows.Add(("Backpacks per campfire", extra <= 0 ? "1" : $"1 + {Average(extra)} on average"));
        }

        float scale = config.ConfigLuggageLootScale.Value;
        if (config.CheatLuggageItems > 0)
            rows.Add(("Luggage loot", $"{config.CheatLuggageItems} more items each (cheat)"));
        else if (scale <= 0f)
            rows.Add(("Luggage loot", "Vanilla (scaling off)"));
        else if (extraPlayers == 0)
            rows.Add(("Luggage loot", "Vanilla (4 players or fewer)"));
        else
        {
            float more = extraPlayers / (float)Plugin.VanillaMaxPlayers * scale;
            rows.Add(("Luggage loot", $"{Percent(more)} more items"));
        }

        return rows;
    }

    private static string Percent(float fraction) => $"{Mathf.RoundToInt(fraction * 100f)}%";

    private static string Average(double value) =>
        Math.Abs(value - Math.Round(value)) < 0.01 ? $"{Math.Round(value):0}" : $"{value:0.##}";
}
