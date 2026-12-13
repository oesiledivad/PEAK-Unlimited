#nullable enable
extern alias ImGuiVectors;
using System;
using System.Collections.Generic;
using ImGuiNET;
using V2 = ImGuiVectors::System.Numerics.Vector2;
using V4 = ImGuiVectors::System.Numerics.Vector4;

namespace PEAKUnlimited.Configuration;

/// <summary>
/// Draws the settings menu with Dear ImGui. Runs on the render thread: it reads only the <see cref="MenuView"/>
/// copy and sends every change back to the main thread through <see cref="ModConfigurationUI.Enqueue"/>.
/// </summary>
public sealed class ImGuiMenu
{
    // Direction (approved in audit 001): dark panel so it reads over any game scene, amber accent for the campfire
    // food this mod adds. Measured on the panel: Text 16.4:1, Dim 8.7:1, Warn 9.2:1, Accent 11.9:1; Dim on a row 6.9:1.
    private static readonly V4 Panel = new(0.07f, 0.08f, 0.10f, 0.96f);
    private static readonly V4 TitleBar = new(0.11f, 0.12f, 0.15f, 1f);
    private static readonly V4 Row = new(0.15f, 0.16f, 0.19f, 1f);
    private static readonly V4 RowHover = new(0.22f, 0.23f, 0.27f, 1f);
    private static readonly V4 RowActive = new(0.30f, 0.31f, 0.36f, 1f);
    private static readonly V4 Border = new(0.45f, 0.47f, 0.50f, 1f);
    private static readonly V4 Accent = new(1f, 0.78f, 0.35f, 1f);
    private static readonly V4 AccentHover = new(1f, 0.86f, 0.55f, 1f);
    private static readonly V4 Text = new(0.95f, 0.95f, 0.95f, 1f);
    private static readonly V4 Dim = new(0.68f, 0.70f, 0.74f, 1f);
    private static readonly V4 Warn = new(1f, 0.62f, 0.55f, 1f);
    // Text on the amber of the open page: the panel's own dark, 11.9:1.
    private static readonly V4 Ink = new(0.07f, 0.08f, 0.10f, 1f);

    private const string ProfilesSection = "Profiles";
    private const string MenuSection = "Menu";
    private const string LootSection = "Loot";

    // A slider or checkbox keeps showing the value it was set to until the main thread's next view has it,
    // so it doesn't flick back for a frame.
    private int _heldRow = -1;
    private int _heldStep;
    private bool _heldBool;
    private int _heldUntilSerial;

    private int _detailRow = -1;
    private string? _lastError;

    private const string HostPage = "Host settings";
    private const string PlayersPage = "Players";
    private string _page = "";

    private bool _inputTakenByMenu;
    private bool _navWasEnabled;

    public void Draw(ModConfigurationUI menu)
    {
        try
        {
            var view = menu.View;
            UpdateInputFlags(view.Open);
            if (view.Open) DrawWindow(menu, view);
            else if (view.Notice.Length > 0) DrawNotice(view);
        }
        catch (Exception e)
        {
            // The renderer runs every frame; log each distinct failure once.
            if (e.Message != _lastError)
            {
                _lastError = e.Message;
                Plugin.Logger.LogError($"Settings menu failed to draw: {e}");
            }
        }
    }

    /// <summary>
    /// DearImGuiInjection keeps ImGui's mouse off (NoMouse) until its own cursor key is pressed, and that key shows every
    /// ImGui mod's window, PEAK AIO's included. So while this menu is open it only lifts NoMouse for ImGui and puts it back
    /// when it closes. The cursor on screen is the game's (from MenuWindow), so ImGui doesn't draw a second one.
    /// </summary>
    private void UpdateInputFlags(bool open)
    {
        var io = ImGui.GetIO();
        if (open)
        {
            if (!_inputTakenByMenu)
            {
                _inputTakenByMenu = true;
                _navWasEnabled = (io.ConfigFlags & ImGuiConfigFlags.NavEnableKeyboard) != 0;
            }
            io.ConfigFlags &= ~ImGuiConfigFlags.NoMouse;
        }
        else if (_inputTakenByMenu)
        {
            _inputTakenByMenu = false;
            if (!DearImGuiInjection.DearImGuiInjection.IsCursorVisible)
                io.ConfigFlags |= ImGuiConfigFlags.NoMouse;
            if (_navWasEnabled) io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
            else io.ConfigFlags &= ~ImGuiConfigFlags.NavEnableKeyboard;
        }
    }

    private static int PushColors()
    {
        var colors = new (ImGuiCol, V4)[]
        {
            (ImGuiCol.Text, Text), (ImGuiCol.TextDisabled, Dim),
            (ImGuiCol.WindowBg, Panel), (ImGuiCol.ChildBg, new V4(0, 0, 0, 0)), (ImGuiCol.PopupBg, TitleBar),
            (ImGuiCol.Border, Border), (ImGuiCol.Separator, Border),
            (ImGuiCol.TitleBg, TitleBar), (ImGuiCol.TitleBgActive, TitleBar), (ImGuiCol.TitleBgCollapsed, TitleBar),
            (ImGuiCol.FrameBg, Row), (ImGuiCol.FrameBgHovered, RowHover), (ImGuiCol.FrameBgActive, RowActive),
            (ImGuiCol.Button, Row), (ImGuiCol.ButtonHovered, RowHover), (ImGuiCol.ButtonActive, RowActive),
            (ImGuiCol.Header, RowHover), (ImGuiCol.HeaderHovered, RowHover), (ImGuiCol.HeaderActive, RowActive),
            (ImGuiCol.CheckMark, Accent), (ImGuiCol.SliderGrab, Accent), (ImGuiCol.SliderGrabActive, AccentHover),
            (ImGuiCol.Tab, Row), (ImGuiCol.TabHovered, RowHover), (ImGuiCol.TabActive, RowActive),
            (ImGuiCol.TabUnfocused, Row), (ImGuiCol.TabUnfocusedActive, RowActive),
            (ImGuiCol.TableHeaderBg, Row), (ImGuiCol.TableBorderStrong, Border), (ImGuiCol.TableBorderLight, RowActive),
            (ImGuiCol.TableRowBg, new V4(0, 0, 0, 0)), (ImGuiCol.TableRowBgAlt, new V4(1, 1, 1, 0.03f)),
            (ImGuiCol.ScrollbarBg, new V4(0, 0, 0, 0)), (ImGuiCol.ScrollbarGrab, RowActive),
            (ImGuiCol.ScrollbarGrabHovered, Border), (ImGuiCol.ScrollbarGrabActive, Accent),
            (ImGuiCol.ResizeGrip, RowActive), (ImGuiCol.ResizeGripHovered, Border), (ImGuiCol.ResizeGripActive, Accent),
            // Keyboard focus is the amber ring, the same color as a selected value.
            (ImGuiCol.NavHighlight, Accent)
        };
        foreach (var (col, value) in colors)
            ImGui.PushStyleColor(col, value);
        return colors.Length;
    }

    private static int PushStyle()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 6f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 4f);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 4f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new V2(12, 10));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new V2(8, 5));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new V2(8, 6));
        ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, new V2(6, 4));
        // Locked rows stay readable: ImGui's default fades disabled items to 60%.
        ImGui.PushStyleVar(ImGuiStyleVar.DisabledAlpha, 0.75f);
        return 9;
    }

    private void DrawWindow(ModConfigurationUI menu, MenuView view)
    {
        float scale = 1f + view.Scale * 0.1f;
        bool binding = view.Rows.Exists(r => r.Binding);

        var io = ImGui.GetIO();
        // While a key is being captured, Space and Enter must not also press the focused button.
        if (binding) io.ConfigFlags &= ~ImGuiConfigFlags.NavEnableKeyboard;
        else io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;

        int colors = PushColors();
        int styles = PushStyle();

        ImGui.SetNextWindowPos(new V2(20, 20), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(new V2(680, 560), ImGuiCond.FirstUseEver);
        // Wide enough for the page list and a row of settings side by side.
        ImGui.SetNextWindowSizeConstraints(new V2(600, 360), new V2(4096, 4096));

        bool open = true;
        if (ImGui.Begin(view.Title + "###PEAKUnlimitedSettings", ref open, ImGuiWindowFlags.NoCollapse))
        {
            ImGui.SetWindowFontScale(scale);
            _detailRow = -1;

            float footer = ImGui.GetTextLineHeightWithSpacing() * 2 + ImGui.GetFrameHeightWithSpacing() + ImGui.GetStyle().ItemSpacing.Y * 3;

            // Pages down the left, one per group of settings, so no page holds everything at once.
            var pages = Pages(view);
            if (!pages.Contains(_page)) _page = pages[0];

            float navWidth = 0;
            foreach (string page in pages)
                navWidth = Math.Max(navWidth, ImGui.CalcTextSize(PageLabel(view, page)).X);
            navWidth += ImGui.GetStyle().WindowPadding.X * 2 + 16;

            ImGui.BeginChild("##nav", new V2(navWidth, -footer), true);
            foreach (string page in pages)
            {
                if (NavItem(PageLabel(view, page) + "###page" + page, page == _page))
                    _page = page;
            }
            ImGui.EndChild();

            ImGui.SameLine();
            ImGui.BeginChild("##page", new V2(0, -footer), true);
            switch (_page)
            {
                case HostPage: DrawHostSettings(view); break;
                case ProfilesSection: DrawProfiles(menu, view); break;
                case PlayersPage: DrawPlayers(view); break;
                case MenuSection: DrawMenuTab(menu, view); break;
                default:
                    string section = _page;
                    DrawRows(menu, view, r => r.Section == section, false);
                    if (section == LootSection) DrawLootReport(view);
                    break;
            }
            ImGui.EndChild();

            DrawFooter(menu, view);
        }
        ImGui.End();

        ImGui.PopStyleVar(styles);
        ImGui.PopStyleColor(colors);

        if (!open) menu.Enqueue(menu.CloseFromRenderer);
    }

    private static List<string> Pages(MenuView view)
    {
        var pages = new List<string>();
        if (view.ReadOnly) pages.Add(HostPage);
        else
        {
            foreach (var row in view.Rows)
            {
                if (row.Section != ProfilesSection && row.Section != MenuSection && !pages.Contains(row.Section))
                    pages.Add(row.Section);
            }
            pages.Add(ProfilesSection);
        }
        pages.Add(PlayersPage);
        pages.Add(MenuSection);
        return pages;
    }

    private static string PageLabel(MenuView view, string page) =>
        page == PlayersPage && view.Players.Count > 0 ? $"Players ({view.Players.Count})" : page;

    /// <summary>A page in the left column. The open page is amber with dark text, the mod's one accent.</summary>
    private static bool NavItem(string label, bool selected)
    {
        if (selected)
        {
            ImGui.PushStyleColor(ImGuiCol.Header, Accent);
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, AccentHover);
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, Accent);
            ImGui.PushStyleColor(ImGuiCol.Text, Ink);
        }
        bool clicked = ImGui.Selectable(label, selected);
        if (selected) ImGui.PopStyleColor(4);
        return clicked;
    }

    // ---------------------------------------------------------------- settings rows

    private void DrawRows(ModConfigurationUI menu, MenuView view, Predicate<MenuView.Row> include, bool headings)
    {
        string? section = null;
        bool tableOpen = false;

        foreach (var row in view.Rows)
        {
            if (!include(row) || row.Type == Option.OptionType.Action) continue;

            if (row.Section != section || !tableOpen)
            {
                if (tableOpen) ImGui.EndTable();
                section = row.Section;
                if (headings && section.Length > 0)
                {
                    ImGui.Spacing();
                    ImGui.SeparatorText(section);
                }

                tableOpen = ImGui.BeginTable("##rows" + section, 3, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg);
                if (!tableOpen) continue;
                ImGui.TableSetupColumn("Setting", ImGuiTableColumnFlags.WidthStretch, 0.46f);
                ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthStretch, 0.54f);
                ImGui.TableSetupColumn("Reset", ImGuiTableColumnFlags.WidthFixed, ImGui.CalcTextSize("Reset").X + 16);
            }

            DrawRow(menu, view, row);
        }

        if (tableOpen) ImGui.EndTable();
    }

    private void DrawRow(ModConfigurationUI menu, MenuView view, MenuView.Row row)
    {
        bool locked = row.LockedReason != null;
        // "###" keeps the ID stable when the visible text changes (On/Off, Press a key), so keyboard focus stays put.
        string id = "##row" + row.Index;
        string stableId = "###row" + row.Index;

        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        ImGui.AlignTextToFramePadding();
        if (locked) Colored(Dim, row.Label);
        else ImGui.TextUnformatted(row.Label);
        TrackDetail(row);

        ImGui.TableNextColumn();
        ImGui.BeginDisabled(locked);
        ImGui.SetNextItemWidth(-1);

        switch (row.Type)
        {
            case Option.OptionType.Bool:
            {
                bool value = Held(view, row) ? _heldBool : row.BoolValue;
                if (ImGui.Checkbox((value ? "On" : "Off") + stableId, ref value))
                {
                    Hold(view, row, 0, value);
                    int index = row.Index;
                    menu.Enqueue(() => menu.SetBool(index, value));
                }
                break;
            }

            case Option.OptionType.Int:
            case Option.OptionType.Float:
            {
                if (row.StepCount < 2) break;
                int step = Held(view, row) ? _heldStep : row.StepIndex;
                step = Math.Max(0, Math.Min(row.StepCount - 1, step));
                // The format is the value's own text, so the slider shows "OFF" or "25%" instead of a raw number.
                string shown = row.StepLabels[step].Replace("%", "%%");
                ImGui.SliderInt(id, ref step, 0, row.StepCount - 1, shown, ImGuiSliderFlags.AlwaysClamp | ImGuiSliderFlags.NoInput);
                if (ImGui.IsItemActive())
                    Hold(view, row, step, false);
                if (ImGui.IsItemDeactivatedAfterEdit())
                {
                    Hold(view, row, step, false);
                    int index = row.Index, chosen = step;
                    menu.Enqueue(() => menu.SetStep(index, chosen));
                }
                break;
            }

            case Option.OptionType.InputAction:
            {
                string text = row.Binding ? "Press a key (Esc cancels)" : row.Value;
                if (row.Binding) ImGui.PushStyleColor(ImGuiCol.Text, Accent);
                if (ImGui.Button(text + stableId, new V2(-1, 0)))
                {
                    int index = row.Index;
                    menu.Enqueue(() => menu.StartBinding(index));
                }
                if (row.Binding) ImGui.PopStyleColor();
                break;
            }

            case Option.OptionType.String:
                ImGui.TextUnformatted(row.Value);
                break;
        }

        ImGui.EndDisabled();
        TrackDetail(row);
        if (locked)
            Colored(Dim, "Locked: " + row.LockedReason);

        ImGui.TableNextColumn();
        if (row.CanReset)
        {
            if (ImGui.Button("Reset" + id))
            {
                int index = row.Index;
                menu.Enqueue(() => menu.Reset(index));
            }
            TrackDetail(row);
        }
    }

    private void TrackDetail(MenuView.Row row)
    {
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) || ImGui.IsItemFocused())
            _detailRow = row.Index;
    }

    private bool Held(MenuView view, MenuView.Row row)
    {
        if (_heldRow != row.Index) return false;
        bool arrived = row.Type == Option.OptionType.Bool ? row.BoolValue == _heldBool : row.StepIndex == _heldStep;
        if (arrived || view.Serial > _heldUntilSerial)
        {
            _heldRow = -1;
            return false;
        }
        return true;
    }

    private void Hold(MenuView view, MenuView.Row row, int step, bool value)
    {
        _heldRow = row.Index;
        _heldStep = step;
        _heldBool = value;
        _heldUntilSerial = view.Serial + 3;
    }

    // ---------------------------------------------------------------- tabs

    private void DrawProfiles(ModConfigurationUI menu, MenuView view)
    {
        Hint("A profile keeps every setting except the menu key and size. Pick a slot, then save to it or load it.");
        ImGui.Spacing();
        DrawRows(menu, view, r => r.Section == ProfilesSection, false);
        ImGui.Spacing();

        bool first = true;
        foreach (var row in view.Rows)
        {
            if (row.Section != ProfilesSection || row.Type != Option.OptionType.Action) continue;
            if (!first) ImGui.SameLine();
            first = false;

            ImGui.BeginDisabled(row.LockedReason != null);
            if (ImGui.Button(row.Label + "##action" + row.Index))
            {
                int index = row.Index;
                menu.Enqueue(() => menu.Run(index));
            }
            ImGui.EndDisabled();
            TrackDetail(row);
        }

        foreach (var row in view.Rows)
        {
            if (row.Section == ProfilesSection && row.Type == Option.OptionType.Action && row.LockedReason != null)
                Colored(Dim, $"{row.Label}: {row.LockedReason}");
        }
    }

    private static void DrawHostSettings(MenuView view)
    {
        Hint("These are the host's settings for this lobby. Only the host can change them.");
        ImGui.Spacing();

        if (!ImGui.BeginTable("##host", 2, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg)) return;
        ImGui.TableSetupColumn("Setting", ImGuiTableColumnFlags.WidthStretch, 0.6f);
        ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthStretch, 0.4f);
        foreach (var (label, value) in view.HostRows)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(label);
            ImGui.TableNextColumn();
            Colored(Accent, value);
        }
        ImGui.EndTable();
    }

    private static void DrawLootReport(MenuView view)
    {
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        string who = view.LootPlayersAreLive ? "this lobby" : "a full lobby";
        ImGui.TextUnformatted($"With {view.LootPlayers} players ({who})");
        Hint("Vanilla loot is balanced for 4. These numbers follow the settings above as you change them.");
        PairTable("##lootPreview", view.LootPreview);

        ImGui.Spacing();
        ImGui.TextUnformatted("Spawned this run");
        if (view.LootGuest)
            Hint("Only the host spawns loot, so this stays empty while you're a guest.");
        else if (view.LootSpawned.Count == 0)
            Hint("Nothing yet. Campfires add their food and backpacks when they load, and luggage adds its extra items when it's opened.");
        else
            PairTable("##lootSpawned", view.LootSpawned);
    }

    private static void PairTable(string id, List<(string Label, string Value)> rows)
    {
        if (!ImGui.BeginTable(id, 2, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg)) return;
        ImGui.TableSetupColumn("Item", ImGuiTableColumnFlags.WidthStretch, 0.4f);
        ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthStretch, 0.6f);
        foreach (var (label, value) in rows)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(label);
            ImGui.TableNextColumn();
            Wrapped(value);
        }
        ImGui.EndTable();
    }

    private static void DrawPlayers(MenuView view)
    {
        if (!view.InRoom || view.Players.Count == 0)
        {
            Hint("Host or join a lobby to see who's in it.");
            return;
        }

        ImGui.TextUnformatted($"{view.Players.Count} of {view.MaxPlayers} players");
        Hint("Shows who runs PEAK Unlimited. Nothing else about players is shared.");
        ImGui.Spacing();

        if (!ImGui.BeginTable("##playersTable", 3, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH)) return;
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch, 0.5f);
        ImGui.TableSetupColumn("Role", ImGuiTableColumnFlags.WidthStretch, 0.2f);
        ImGui.TableSetupColumn("PEAK Unlimited", ImGuiTableColumnFlags.WidthStretch, 0.3f);
        ImGui.TableHeadersRow();

        foreach (var player in view.Players)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(player.Name);
            ImGui.TableNextColumn();
            string role = player.IsHost && player.IsLocal ? "Host, you" : player.IsHost ? "Host" : player.IsLocal ? "You" : "";
            ImGui.TextUnformatted(role);
            ImGui.TableNextColumn();
            if (player.ModVersion == null) Colored(Dim, "Not installed");
            else Colored(Accent, player.ModVersion);
        }
        ImGui.EndTable();
    }

    private void DrawMenuTab(ModConfigurationUI menu, MenuView view)
    {
        if (!view.ReadOnly)
            DrawRows(menu, view, r => r.Section == MenuSection, false);

        ImGui.Spacing();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted($"Text size: {100 + view.Scale * 10}%");
        ImGui.SameLine();
        if (ImGui.Button("Smaller"))
            menu.Enqueue(() => menu.Scale(-1));
        ImGui.SameLine();
        if (ImGui.Button("Larger"))
            menu.Enqueue(() => menu.Scale(1));

        ImGui.Spacing();
        Hint($"{view.MenuKey} or Esc closes this menu. Tab and the arrow keys move between controls, Space changes the focused one, Left and Right move a focused slider.");
        Hint("This menu opens on its own: it doesn't show other mods' ImGui windows.");
    }

    // ---------------------------------------------------------------- footer and notice

    private void DrawFooter(ModConfigurationUI menu, MenuView view)
    {
        ImGui.Separator();

        // Two lines are always reserved so the buttons don't jump when the text wraps.
        float lines = ImGui.GetTextLineHeightWithSpacing() * 2;
        ImGui.BeginChild("##detail", new V2(0, lines), false, ImGuiWindowFlags.NoScrollbar);
        if (view.Status.Length > 0)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, view.StatusWarning ? Warn : Text);
            Wrapped(view.Status);
            ImGui.PopStyleColor();
        }
        else
        {
            var row = _detailRow >= 0 ? view.Rows.Find(r => r.Index == _detailRow) : null;
            string text = row == null
                ? (view.ReadOnly ? "Only the host can change these settings." : "Point at a setting, or focus it with Tab, to see its default and when it takes effect.")
                : row.LockedReason != null ? $"{row.Label} is locked: {row.LockedReason}" : row.Detail;
            ImGui.PushStyleColor(ImGuiCol.Text, row?.LockedReason != null ? Warn : Dim);
            Wrapped(text);
            ImGui.PopStyleColor();
        }
        ImGui.EndChild();

        if (!view.ReadOnly)
        {
            string restore = view.ConfirmingRestore ? "Press again to restore all" : "Restore defaults";
            if (ImGui.Button(restore + "###restore"))
                menu.Enqueue(menu.RestoreDefaults);
            ImGui.SameLine();
        }

        string close = $"Close ({view.MenuKey})";
        float width = ImGui.CalcTextSize(close).X + ImGui.GetStyle().FramePadding.X * 2;
        ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(), ImGui.GetWindowContentRegionMax().X - width));
        if (ImGui.Button(close + "###close"))
            menu.Enqueue(menu.CloseFromRenderer);
    }

    private static void DrawNotice(MenuView view)
    {
        int colors = PushColors();
        int styles = PushStyle();
        ImGui.SetNextWindowPos(new V2(20, 20), ImGuiCond.Always);
        ImGui.SetNextWindowSizeConstraints(new V2(0, 0), new V2(520, 400));
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.AlwaysAutoResize
                                       | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoSavedSettings;
        if (ImGui.Begin("##PEAKUnlimitedNotice", flags))
        {
            ImGui.PushTextWrapPos(500);
            ImGui.TextUnformatted(view.Notice);
            ImGui.PopTextWrapPos();
        }
        ImGui.End();
        ImGui.PopStyleVar(styles);
        ImGui.PopStyleColor(colors);
    }

    // ImGui.Text, TextWrapped and TextColored read their text as a printf format, so "25% of" prints "2530f" and a
    // host's setting value could carry format codes. Everything shown goes through TextUnformatted instead.
    private static void Wrapped(string text)
    {
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }

    private static void Colored(V4 color, string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
    }

    private static void Hint(string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, Dim);
        Wrapped(text);
        ImGui.PopStyleColor();
    }
}
