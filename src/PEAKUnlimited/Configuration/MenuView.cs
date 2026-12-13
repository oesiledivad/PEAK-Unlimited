#nullable enable
using System.Collections.Generic;
using PEAKUnlimited.Util;

namespace PEAKUnlimited.Configuration;

/// <summary>
/// What the menu shows in one frame. ImGui draws on the render thread, where game and Photon state must not be read,
/// so the main thread builds this copy and the renderer only reads it.
/// </summary>
public sealed class MenuView
{
    public sealed class Row
    {
        public int Index;
        public string Section = "";
        public string Label = "";
        public Option.OptionType Type;
        public string Value = "";
        public string? LockedReason;
        public bool CanReset;
        public bool Binding;
        public string Detail = "";

        public bool BoolValue;
        // Ints and floats are edited as a step index, so every position on the slider is a valid value.
        public int StepIndex;
        public int StepCount;
        public string[] StepLabels = System.Array.Empty<string>();
    }

    public int Serial;
    public bool Open;
    public bool ReadOnly;
    public string Title = "";
    public List<Row> Rows = new();
    public List<(string Label, string Value)> HostRows = new();
    public List<LobbyPlayers.Entry> Players = new();
    public int MaxPlayers;
    public bool InRoom;

    // The Loot page: what each campfire and piece of luggage gets at this lobby size, and what this run spawned.
    public int LootPlayers;
    public bool LootPlayersAreLive;
    public List<(string Label, string Value)> LootPreview = new();
    public List<(string Label, string Value)> LootSpawned = new();
    public bool LootGuest;

    public string Status = "";
    public bool StatusWarning;
    public string Notice = "";

    public bool ConfirmingRestore;
    public int Scale;
    public string MenuKey = "";
}
