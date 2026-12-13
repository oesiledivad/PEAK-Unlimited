#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;

namespace PEAKUnlimited.Configuration;

/// <summary>
/// Saves and loads the shared game settings in numbered slots, one file each in BepInEx/config.
/// The menu key and menu layout are personal and are not part of a profile.
/// </summary>
public static class ProfileStore
{
    public const int SlotCount = 3;
    private const float ConfirmSeconds = 3f;

    private static int _armedSlot = -1;
    private static float _armedUntil;

    public static string PathFor(int slot) => Path.Combine(Paths.ConfigPath, $"PEAKUnlimited.profile{slot}.cfg");

    public static bool Exists(int slot) => File.Exists(PathFor(slot));

    public static string Describe(int slot) =>
        Exists(slot) ? $"{slot}, saved {File.GetLastWriteTime(PathFor(slot)):d MMM HH:mm}" : $"{slot}, empty";

    public static (string Message, bool Warning) Save(IReadOnlyList<Option> options, int slot)
    {
        if (Exists(slot) && !(_armedSlot == slot && Time.unscaledTime < _armedUntil))
        {
            _armedSlot = slot;
            _armedUntil = Time.unscaledTime + ConfirmSeconds;
            return ($"Profile {slot} already has settings. Press again within 3 seconds to replace them", true);
        }

        _armedSlot = -1;
        var lines = new List<string> { $"# PEAK Unlimited {Plugin.Version} profile {slot}" };
        foreach (var option in options)
        {
            var entry = option.Entry;
            if (entry == null || !option.IsSharedWithGuests) continue;
            lines.Add($"{entry.Definition.Section}.{entry.Definition.Key}={entry.GetSerializedValue()}");
        }

        try
        {
            File.WriteAllLines(PathFor(slot), lines);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Couldn't save profile {slot}: {e}");
            return ($"Couldn't save profile {slot}: {e.Message}", true);
        }

        return ($"Saved {lines.Count - 1} settings to profile {slot}", false);
    }

    public static (string Message, bool Warning) Load(IReadOnlyList<Option> options, int slot)
    {
        Dictionary<string, string> values;
        try
        {
            values = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(PathFor(slot)))
            {
                if (line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq > 0) values[line.Substring(0, eq)] = line.Substring(eq + 1);
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Couldn't read profile {slot}: {e}");
            return ($"Couldn't read profile {slot}: {e.Message}", true);
        }

        int changed = 0, locked = 0, bad = 0;
        foreach (var option in options)
        {
            var entry = option.Entry;
            if (entry == null || !option.IsSharedWithGuests) continue;
            if (!values.TryGetValue($"{entry.Definition.Section}.{entry.Definition.Key}", out string value)) continue;
            if (value == entry.GetSerializedValue()) continue;
            if (option.IsDisabled())
            {
                locked++;
                continue;
            }

            try
            {
                entry.SetSerializedValue(value);
                changed++;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning($"Profile {slot}: bad value for {entry.Definition.Key}: {e.Message}");
                bad++;
            }
        }

        string message = changed == 0 && locked == 0 && bad == 0
            ? $"Profile {slot} matches your current settings"
            : $"Loaded profile {slot}: {changed} setting{(changed == 1 ? "" : "s")} changed";
        if (locked > 0) message += $", {locked} locked right now and left as they are";
        if (bad > 0) message += $", {bad} unreadable (see the log)";
        return (message, locked > 0 || bad > 0);
    }
}
