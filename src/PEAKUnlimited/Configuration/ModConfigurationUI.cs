#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using PEAKUnlimited.Util;
using ImGuiInjection = DearImGuiInjection.DearImGuiInjection;

namespace PEAKUnlimited.Configuration;

/// <summary>
/// The settings menu. The game's MenuWindow frees the cursor, blocks game input and closes on Escape;
/// the panel itself is drawn with Dear ImGui (see <see cref="ImGuiMenu"/>). The DearImGuiInjection cursor key is never
/// toggled, because that shows every ImGui mod's window (PEAK AIO's too); the renderer lets ImGui use the mouse instead. All settings are read and changed here,
/// on the main thread; the renderer sends its clicks back through <see cref="Enqueue"/>.
/// </summary>
public class ModConfigurationUI : MenuWindow
{
    public static ModConfigurationUI? Instance;

    /// <summary>Frame on which the menu key was last rebound; the plugin ignores the menu key on that frame.</summary>
    public static int LastRebindFrame = -1;

    public override bool closeOnUICancel => true;

    // MenuWindow.Start opens the window when this is true. Only the menu key opens this one.
    public override bool openOnStart => false;

    /// <summary>True while the menu is open; the game's UI ignores the mouse then (see EventSystemUpdatePatch).</summary>
    public static bool BlocksGameUI => Instance != null && Instance.isOpen;

    // MenuWindow hides its panel on close with SetActive(false). By default the panel is this object, which would stop
    // Update, so the ImGui window would stay on screen after F2 or Escape and notices would never show. An empty
    // child takes that role instead.
    private GameObject? _panel;
    public override GameObject panel => _panel != null ? _panel : gameObject;

    private List<Option> _options = new();
    private readonly ConcurrentQueue<Action> _commands = new();
    private readonly ImGuiMenu _renderer = new();
    private volatile MenuView _view = new();
    private int _serial;
    private float _nextViewBuild;
    private bool _viewDirty = true;

    private bool _readOnly;
    private List<(string Label, string Value)> _hostRows = new();
    private string _hostVersion = "";
    private string? _hostPayload;

    private Option? _bindingTarget;
    private string? _pendingGameKey;
    private float _confirmRestoreUntil = -1f;
    private const float ConfirmSeconds = 3f;

    private string _status = "";
    private bool _statusWarning;
    private float _statusTime = -100f;
    private const float StatusSeconds = 5f;

    private string _notice = "";
    private float _noticeTime = -100f;
    private const float NoticeSeconds = 4f;

    private List<LobbyPlayers.Entry> _players = new();
    private float _nextPlayersRefresh;

    private static readonly Key[] ReservedKeys =
    {
        Key.Tab, Key.Enter, Key.NumpadEnter, Key.Space, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow
    };

    // Keys PEAK uses for play, checked when the game's own actions aren't enabled while the menu is open.
    private static readonly Key[] CommonGameKeys =
    {
        Key.W, Key.A, Key.S, Key.D, Key.LeftShift, Key.LeftCtrl, Key.E, Key.F, Key.Q, Key.R, Key.C, Key.Z, Key.X,
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

    public MenuView View => _view;

    private void Awake()
    {
        if (Instance != null && Instance != this)
            Destroy(Instance);

        Instance = this;
        DontDestroyOnLoad(gameObject);
        _panel = new GameObject("PEAKUnlimitedMenuPanel");
        _panel.transform.SetParent(transform, false);
        StartClosed();
        ImGuiInjection.Render += RenderImGui;
    }

    private void RenderImGui() => _renderer.Draw(this);

    public void Init(List<Option> options) => _options = options ?? new List<Option>();

    /// <summary>Runs an action from the renderer on the main thread, before the next view is built.</summary>
    public void Enqueue(Action command) => _commands.Enqueue(command);

    public void ToggleMenu()
    {
        if (isOpen)
        {
            Close();
            return;
        }

        _readOnly = false;
        OpenMenu();
    }

    /// <summary>Opens the menu read-only with the settings the host published, if there are any.</summary>
    public bool OpenHostSettings()
    {
        string? payload = HostSettings.ReadFromRoom();
        if (!HostSettings.TryParse(payload, out _hostVersion, out _hostRows)) return false;

        _hostPayload = payload;
        _readOnly = true;
        OpenMenu();
        return true;
    }

    private void OpenMenu()
    {
        if (!ImGuiInjection.Initialized)
        {
            Plugin.Logger.LogWarning("The settings menu needs DearImGuiInjection, which hasn't started. Check the BepInEx log for its errors.");
            return;
        }

        _viewDirty = true;
        Open();
    }

    /// <summary>Shows a short message on screen while the menu is closed.</summary>
    public void ShowNotice(string message)
    {
        _notice = message;
        _noticeTime = Time.unscaledTime;
        _viewDirty = true;
    }

    public override void OnClose()
    {
        base.OnClose();
        _bindingTarget = null;
        _pendingGameKey = null;
        _confirmRestoreUntil = -1f;
        _readOnly = false;
        _viewDirty = true;
    }

    private void SetStatus(string message, bool warning = false)
    {
        _status = message;
        _statusWarning = warning;
        _statusTime = Time.unscaledTime;
        _viewDirty = true;
    }

    public override void Update()
    {
        while (_commands.TryDequeue(out var command))
        {
            try { command(); }
            catch (Exception e) { Plugin.Logger.LogError($"Settings menu action failed: {e}"); }
            _viewDirty = true;
        }

        if (_bindingTarget != null)
            HandleBinding();
        else
            base.Update();

        if (isOpen && _readOnly)
            RefreshHostSettings();

        BuildView();
    }

    /// <summary>Follows changes the host makes while a guest has the menu open; closes it if the host's settings go away.</summary>
    private void RefreshHostSettings()
    {
        string? payload = HostSettings.ReadFromRoom();
        if (payload == _hostPayload) return;

        if (!HostSettings.TryParse(payload, out _hostVersion, out _hostRows))
        {
            Close();
            ShowNotice("The host's settings are no longer available");
            return;
        }

        _hostPayload = payload;
        SetStatus("The host changed a setting");
    }

    private void HandleBinding()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.anyKey.wasPressedThisFrame) return;

        var target = _bindingTarget!;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            _bindingTarget = null;
            _pendingGameKey = null;
            SetStatus($"{target.Label} unchanged");
            return;
        }

        foreach (KeyControl key in keyboard.allKeys)
        {
            if (key == null || !key.wasPressedThisFrame) continue;

            string keyName = ConfigurationHandler.KeyName(key.path);

            if (Array.IndexOf(ReservedKeys, key.keyCode) >= 0)
            {
                SetStatus($"{keyName} moves around this menu. Press another key, or Escape to cancel", true);
                return;
            }

            string path = "<Keyboard>/" + key.name;
            string? gameUse = GameUseOf(key);
            if (gameUse != null && _pendingGameKey != path)
            {
                _pendingGameKey = path;
                SetStatus($"{keyName} is also {gameUse}. Press {keyName} again to use it anyway, or another key", true);
                return;
            }

            LastRebindFrame = Time.frameCount;
            target.StringEntry!.Value = path;
            Plugin.Logger.LogInfo($"Rebound {target.Label} to {path}");
            SetStatus($"{target.Label} set to {target.DisplayValue()}");
            _bindingTarget = null;
            _pendingGameKey = null;
            return;
        }
    }

    /// <summary>Describes what the game uses this key for, or null when it is free.</summary>
    private static string? GameUseOf(KeyControl key)
    {
        var menuAction = Plugin.ConfigurationHandler.MenuAction;
        foreach (var action in InputSystem.ListEnabledActions())
        {
            if (action == menuAction) continue;
            foreach (var control in action.controls)
            {
                if (control == key)
                    return $"the game's \"{action.name}\" key";
            }
        }

        return Array.IndexOf(CommonGameKeys, key.keyCode) >= 0 ? "a game control key" : null;
    }

    // ---------------------------------------------------------------- commands from the renderer

    private Option? Editable(int index)
    {
        if (_readOnly || index < 0 || index >= _options.Count) return null;
        var option = _options[index];
        string? reason = option.DisabledReason();
        if (reason == null) return option;
        SetStatus($"{option.Label} is locked: {reason}", true);
        return null;
    }

    public void SetBool(int index, bool value)
    {
        var option = Editable(index);
        if (option?.BoolEntry == null || option.BoolEntry.Value == value) return;
        option.BoolEntry.Value = value;
        ReportChange(option);
    }

    public void SetStep(int index, int step)
    {
        var option = Editable(index);
        if (option == null) return;

        if (option.IntEntry != null)
        {
            int value = Mathf.Clamp(option.MinInt + step * option.Step, option.MinInt, option.MaxInt);
            if (value == option.IntEntry.Value) return;
            option.IntEntry.Value = value;
        }
        else if (option.FloatEntry != null)
        {
            float old = option.FloatEntry.Value;
            option.SetFloat(option.MinFloat + step * option.FloatStep);
            if (Mathf.Approximately(old, option.FloatEntry.Value)) return;
        }
        else return;

        ReportChange(option);
    }

    public void Reset(int index)
    {
        var option = Editable(index);
        if (option == null || option.IsDefault) return;
        option.ResetToDefault();
        ReportChange(option, "reset to");
    }

    public void Run(int index)
    {
        var option = Editable(index);
        if (option == null) return;
        var (message, warning) = option.Run();
        SetStatus(message, warning);
    }

    public void StartBinding(int index)
    {
        var option = Editable(index);
        if (option?.StringEntry == null) return;
        _bindingTarget = option;
        _pendingGameKey = null;
        SetStatus($"Press a key for {option.Label}. Escape cancels");
    }

    public void RestoreDefaults()
    {
        if (_readOnly) return;
        if (Time.unscaledTime >= _confirmRestoreUntil)
        {
            _confirmRestoreUntil = Time.unscaledTime + ConfirmSeconds;
            SetStatus("Restore every setting to its default? Press Restore again within 3 seconds to confirm", true);
            return;
        }

        _confirmRestoreUntil = -1f;
        int count = 0, skipped = 0;
        foreach (var option in _options)
        {
            if (option.IsDefault) continue;
            if (option.IsDisabled())
            {
                skipped++;
                continue;
            }

            option.ResetToDefault();
            count++;
        }

        string message = count == 0 ? "Nothing to restore, all settings are at their defaults" : $"Restored {count} setting{(count == 1 ? "" : "s")} to defaults";
        if (skipped > 0)
            message += $" ({skipped} locked right now)";
        SetStatus(message);
    }

    public void Scale(int delta)
    {
        var entry = Plugin.ConfigurationHandler.ConfigMenuScale;
        int next = Mathf.Clamp(entry.Value + delta, ConfigurationHandler.MenuScaleMin, ConfigurationHandler.MenuScaleMax);
        if (next == entry.Value)
        {
            SetStatus(delta > 0 ? "The menu is at its largest size" : "The menu is at its smallest size");
            return;
        }

        entry.Value = next;
    }

    public void CloseFromRenderer()
    {
        if (isOpen) Close();
    }

    private void ReportChange(Option option, string verb = "set to")
    {
        string message = $"{option.Label} {verb} {option.DisplayValue()}";
        if (!string.IsNullOrEmpty(option.ChangeNote))
            message += $". {option.ChangeNote}";
        SetStatus(message);
    }

    // ---------------------------------------------------------------- view

    private void BuildView()
    {
        float now = Time.unscaledTime;
        bool noticeVisible = !isOpen && !string.IsNullOrEmpty(_notice) && now - _noticeTime < NoticeSeconds;

        if (!isOpen && !noticeVisible)
        {
            if (_view.Open || _view.Notice.Length > 0) _view = new MenuView { Serial = ++_serial };
            return;
        }

        // Settings can change from outside the menu (config file, host), so rebuild a few times a second anyway.
        if (!_viewDirty && now < _nextViewBuild) return;
        _viewDirty = false;
        _nextViewBuild = now + 0.2f;

        if (isOpen && now >= _nextPlayersRefresh)
        {
            _players = LobbyPlayers.Snapshot();
            _nextPlayersRefresh = now + 0.5f;
        }

        var view = new MenuView
        {
            Serial = ++_serial,
            Open = isOpen,
            ReadOnly = _readOnly,
            Title = _readOnly ? $"Host's settings (PEAK Unlimited {_hostVersion})" : $"PEAK Unlimited {Plugin.Version}",
            HostRows = _hostRows,
            Players = _players,
            MaxPlayers = LobbyPlayers.MaxPlayers,
            InRoom = PhotonNetwork.InRoom,
            Status = now - _statusTime < StatusSeconds ? _status : "",
            StatusWarning = _statusWarning,
            Notice = noticeVisible ? _notice : "",
            ConfirmingRestore = now < _confirmRestoreUntil,
            Scale = Plugin.ConfigurationHandler.ConfigMenuScale.Value,
            MenuKey = Plugin.ConfigurationHandler.MenuKeyName
        };

        if (isOpen && !_readOnly)
        {
            for (int i = 0; i < _options.Count; i++)
                view.Rows.Add(BuildRow(i, _options[i]));
            BuildLoot(view);
        }

        _view = view;
    }

    private static void BuildLoot(MenuView view)
    {
        // In a lobby the preview follows the players who are there; outside one it shows a full lobby.
        bool live = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null;
        view.LootPlayersAreLive = live;
        view.LootPlayers = live ? PhotonNetwork.CurrentRoom!.PlayerCount : Plugin.ConfigurationHandler.MaxPlayers;
        view.LootPreview = LootReport.Preview(view.LootPlayers);
        view.LootGuest = live && !PhotonNetwork.IsMasterClient;

        if (LootReport.Campfires > 0)
        {
            view.LootSpawned.Add(("Campfires", LootReport.Campfires.ToString()));
            view.LootSpawned.Add(("Food at campfires", LootReport.CampfireFood.ToString()));
            view.LootSpawned.Add(("Extra backpacks", LootReport.ExtraBackpacks.ToString()));
            view.LootSpawned.Add(("Last campfire", LootReport.LastCampfire));
        }
        if (LootReport.Luggage > 0)
        {
            view.LootSpawned.Add(("Luggage with extra loot", LootReport.Luggage.ToString()));
            view.LootSpawned.Add(("Extra luggage items", LootReport.LuggageExtraItems.ToString()));
            view.LootSpawned.Add(("Last luggage", LootReport.LastLuggage));
        }
    }

    private MenuView.Row BuildRow(int index, Option option)
    {
        string? locked = option.DisabledReason();
        var row = new MenuView.Row
        {
            Index = index,
            Section = option.Section,
            Label = option.Label,
            Type = option.Type,
            Value = option.DisplayValue(),
            LockedReason = locked,
            CanReset = locked == null && !option.IsDefault && option.Entry != null && !option.IsMenuState,
            Binding = _bindingTarget == option,
            BoolValue = option.BoolEntry?.Value ?? false
        };

        string detail = option.Entry == null || option.IsMenuState ? "" : $"Default: {option.DefaultDisplayValue()}";
        if (!string.IsNullOrEmpty(option.ChangeNote))
            detail += (detail.Length > 0 ? ". " : "") + option.ChangeNote;
        row.Detail = detail;

        if (option.IntEntry != null)
        {
            row.StepCount = (option.MaxInt - option.MinInt) / option.Step + 1;
            row.StepIndex = (option.IntEntry.Value - option.MinInt) / option.Step;
            row.StepLabels = new string[row.StepCount];
            for (int s = 0; s < row.StepCount; s++)
                row.StepLabels[s] = option.FormatValue(option.MinInt + s * option.Step);
        }
        else if (option.FloatEntry != null)
        {
            row.StepCount = Mathf.RoundToInt((option.MaxFloat - option.MinFloat) / option.FloatStep) + 1;
            row.StepIndex = Mathf.RoundToInt((option.FloatEntry.Value - option.MinFloat) / option.FloatStep);
            row.StepLabels = new string[row.StepCount];
            for (int s = 0; s < row.StepCount; s++)
                row.StepLabels[s] = option.FormatValue((float)Math.Round(option.MinFloat + s * option.FloatStep, 4));
        }

        return row;
    }

    private new void OnDestroy()
    {
        ImGuiInjection.Render -= RenderImGui;
        base.OnDestroy();
        if (Instance == this)
            Instance = null;
    }
}
