#nullable enable
using System;
using BepInEx.Configuration;

namespace PEAKUnlimited.Configuration;

public class Option
{
    public enum OptionType { Bool, Int, String, InputAction, Float, Action }

    public string Label { get; set; }
    /// <summary>Heading the option is listed under in the menu.</summary>
    public string Section { get; set; } = "";
    public OptionType Type { get; set; }
    public ConfigEntry<bool>? BoolEntry { get; set; }
    public ConfigEntry<int>? IntEntry { get; set; }
    public ConfigEntry<string>? StringEntry { get; set; }
    public int MinInt { get; set; }
    public int MaxInt { get; set; }
    public int Step { get; set; }

    /// <summary>Returns why the option can't be changed right now, or null when it can.</summary>
    public Func<string?> DisabledReason { get; set; } = () => null;
    /// <summary>Turns a value of this option's type into display text.</summary>
    private Func<object, string> _format = v => v?.ToString() ?? "";

    /// <summary>Optional note shown in the status line after the value changes (e.g. when it takes effect).</summary>
    public string? ChangeNote { get; set; }

    public ConfigEntry<float>? FloatEntry { get; set; }
    public float MinFloat { get; set; }
    public float MaxFloat { get; set; }
    public float FloatStep { get; set; }

    private Option(string label, OptionType type)
    {
        Label = label;
        Type = type;
    }

    public bool IsDisabled() => DisabledReason() != null;

    /// <summary>Personal settings (like the menu key) are not shown to guests.</summary>
    public bool IsSharedWithGuests => Type != OptionType.InputAction && Type != OptionType.Action && !IsMenuState;

    /// <summary>Menu state (like the profile slot) rather than a game setting: not shared, not restored, no "changed" marker.</summary>
    public bool IsMenuState { get; set; }

    private Func<string>? _valueText;
    private Func<(string Message, bool Warning)>? _run;

    public ConfigEntryBase? Entry => (ConfigEntryBase?)BoolEntry ?? (ConfigEntryBase?)IntEntry ?? (ConfigEntryBase?)FloatEntry ?? StringEntry;

    public bool IsDefault => IsMenuState || Entry == null || Equals(Entry.BoxedValue, Entry.DefaultValue);

    /// <summary>Runs an Action option and returns the status message.</summary>
    public (string Message, bool Warning) Run() => _run?.Invoke() ?? ("", false);

    public string DisplayValue() => _valueText != null ? _valueText() : Entry == null ? "" : _format(Entry.BoxedValue);

    public string DefaultDisplayValue() => Entry == null ? "" : _format(Entry.DefaultValue);

    /// <summary>Display text for any value of this option's type, e.g. each position of a slider.</summary>
    public string FormatValue(object value) => _format(value);

    public void ResetToDefault()
    {
        var entry = Entry;
        if (entry != null) entry.BoxedValue = entry.DefaultValue;
    }

    /// <summary>Sets a float value clamped to range and snapped to the step, so repeated changes don't drift (0.8049996).</summary>
    public void SetFloat(float value)
    {
        if (FloatEntry == null) return;
        float clamped = Math.Max(MinFloat, Math.Min(MaxFloat, value));
        if (FloatStep > 0f)
            clamped = (float)Math.Round(Math.Round(clamped / FloatStep) * FloatStep, 4);
        FloatEntry.Value = clamped;
    }

    public static Option Action(string label, Func<string> value, Func<(string Message, bool Warning)> run, Func<string?>? disabledReason = null)
    {
        return new Option(label, OptionType.Action)
        {
            _valueText = value,
            _run = run,
            DisabledReason = disabledReason ?? (() => null)
        };
    }

    public static Option Float(string label, ConfigEntry<float> entry, float min, float max, float step = 0.05f,
        Func<string?>? disabledReason = null, Func<float, string>? format = null)
    {
        return new Option(label, OptionType.Float)
        {
            FloatEntry = entry,
            MinFloat = min,
            MaxFloat = max,
            FloatStep = step,
            DisabledReason = disabledReason ?? (() => null),
            _format = v => format != null ? format((float)v) : ((float)v).ToString("0.###")
        };
    }

    public static Option Bool(string label, ConfigEntry<bool> entry, Func<string?>? disabledReason = null)
    {
        return new Option(label, OptionType.Bool)
        {
            BoolEntry = entry,
            DisabledReason = disabledReason ?? (() => null),
            _format = v => (bool)v ? "ON" : "OFF"
        };
    }

    public static Option InputAction(string label, ConfigEntry<string> entry, Func<string?>? disabledReason = null)
    {
        return new Option(label, OptionType.InputAction)
        {
            StringEntry = entry,
            DisabledReason = disabledReason ?? (() => null),
            _format = v => ConfigurationHandler.KeyName((string)v)
        };
    }

    public static Option Int(string label, ConfigEntry<int> entry, int min, int max, int step = 1,
        Func<string?>? disabledReason = null, Func<int, string>? format = null)
    {
        return new Option(label, OptionType.Int)
        {
            IntEntry = entry,
            MinInt = min,
            MaxInt = max,
            Step = step,
            DisabledReason = disabledReason ?? (() => null),
            _format = v => format != null ? format((int)v) : ((int)v).ToString()
        };
    }
}
