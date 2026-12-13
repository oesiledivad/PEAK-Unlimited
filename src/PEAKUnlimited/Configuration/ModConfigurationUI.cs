#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using PEAKUnlimited.Util;

namespace PEAKUnlimited.Configuration;

public class ModConfigurationUI : MenuWindow
{
    public static ModConfigurationUI? Instance;

    /// <summary>Frame on which the menu key was last rebound; the plugin ignores the menu key on that frame.</summary>
    public static int LastRebindFrame = -1;

    // Escape closes the menu through the game's own window handling.
    public override bool closeOnUICancel => true;

    private enum StatusKind { Info, Warning }

    private List<Option> _options = new();

    // Read-only view of the host's settings, for guests.
    private bool _readOnly;
    private List<(string Label, string Value)> _hostRows = new();
    private string _hostVersion = "";
    private string? _hostPayload;

    private int RowCount => _readOnly ? _hostRows.Count : _options.Count;

    // Keyboard focus runs over the rows, then the three buttons under them.
    private int _focus;
    private int FocusRestore => RowCount;
    private int FocusSmaller => RowCount + 1;
    private int FocusLarger => RowCount + 2;
    private int FocusCount => RowCount + 3;

    private Option? _bindingTarget;
    private string? _pendingGameKey;
    private float _confirmRestoreUntil = -1f;
    private const float ConfirmSeconds = 3f;

    private string _status = "";
    private StatusKind _statusKind;
    private float _statusTime = -100f;
    private const float StatusSeconds = 5f;

    // Short message shown while the menu is closed (e.g. when the menu key is pressed as a guest).
    private string _notice = "";
    private float _noticeTime = -100f;
    private const float NoticeSeconds = 4f;

    private Rect _panelRect;
    private Vector2 _scroll;
    private bool _scrollToFocus;
    private Vector2 _lastMousePosition;
    private bool _mouseMoved;
    private float _cachedWidth;
    private int _cachedWidthFrame = -1;

    private Texture2D? _whiteTex;
    private Texture2D? _buttonTex, _buttonHoverTex, _buttonActiveTex;
    private GUIStyle _titleStyle = null!;
    private GUIStyle _labelStyle = null!, _labelDimStyle = null!;
    private GUIStyle _valueStyle = null!, _valueDimStyle = null!;
    private GUIStyle _smallStyle = null!, _infoStyle = null!, _warnStyle = null!;
    private GUIStyle _buttonStyle = null!;
    private GUIStyle _playersHeaderStyle = null!, _playerNameStyle = null!, _playerModStyle = null!, _playerDimStyle = null!;
    private int _stylesScale = int.MinValue;

    private const int Pad = 12;
    private const int MinPanelWidth = 480;

    // Direction (approved in audit 001): dark panel so it reads over any game scene,
    // amber accent for the campfire food this mod adds. Every text pair is at least 6.9:1.
    private static readonly Color PanelColor = new(0.07f, 0.08f, 0.10f, 0.94f);
    private static readonly Color RowColor = new(0.15f, 0.16f, 0.19f, 1f);
    private static readonly Color RowSelectedColor = new(0.22f, 0.23f, 0.27f, 1f);
    private static readonly Color ButtonBorderColor = new(0.45f, 0.47f, 0.50f, 1f);
    private static readonly Color ButtonActiveColor = new(0.30f, 0.31f, 0.36f, 1f);
    private static readonly Color AccentColor = new(1f, 0.78f, 0.35f, 1f);
    private static readonly Color TextColor = new(0.95f, 0.95f, 0.95f, 1f);
    private static readonly Color DimTextColor = new(0.68f, 0.70f, 0.74f, 1f);
    private static readonly Color WarnColor = new(1f, 0.62f, 0.55f, 1f);

    private static readonly Key[] ReservedKeys =
    {
        Key.Tab, Key.Enter, Key.NumpadEnter, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow,
        Key.Backspace, Key.Delete, Key.Equals, Key.Minus, Key.NumpadPlus, Key.NumpadMinus
    };

    // Keys PEAK uses for play, checked when the game's own actions aren't enabled while the menu is open.
    private static readonly Key[] CommonGameKeys =
    {
        Key.W, Key.A, Key.S, Key.D, Key.Space, Key.LeftShift, Key.LeftCtrl, Key.E, Key.F, Key.Q, Key.R, Key.C, Key.Z, Key.X,
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

    private static int ScaleStep => Plugin.ConfigurationHandler?.ConfigMenuScale?.Value ?? 0;
    private int TitleFontSize => 22 + ScaleStep * 2;
    private int OptionFontSize => 16 + ScaleStep * 2;
    private int SmallFontSize => Mathf.Max(11, 13 + ScaleStep * 2);
    private int RowHeight => OptionFontSize + 16;

    private void Awake()
    {
        if (Instance != null && Instance != this)
            Destroy(Instance);

        Instance = this;
        DontDestroyOnLoad(gameObject);
        StartClosed();
    }

    public void Init(List<Option> options)
    {
        _options = options ?? new List<Option>();
        _focus = 0;
    }

    public void ToggleMenu()
    {
        if (isOpen)
        {
            Close();
            return;
        }

        _readOnly = false;
        _focus = 0;
        Open();
    }

    /// <summary>Opens the menu read-only with the settings the host published, if there are any.</summary>
    public bool OpenHostSettings()
    {
        string? payload = HostSettings.ReadFromRoom();
        if (!HostSettings.TryParse(payload, out _hostVersion, out _hostRows)) return false;

        _hostPayload = payload;
        _readOnly = true;
        _focus = 0;
        Open();
        return true;
    }

    /// <summary>Shows a short message on screen while the menu is closed.</summary>
    public void ShowNotice(string message)
    {
        _notice = message;
        _noticeTime = Time.unscaledTime;
    }

    public override void OnClose()
    {
        base.OnClose();
        _bindingTarget = null;
        _pendingGameKey = null;
        _confirmRestoreUntil = -1f;
        _readOnly = false;
    }

    private void SetStatus(string message, StatusKind kind = StatusKind.Info)
    {
        _status = message;
        _statusKind = kind;
        _statusTime = Time.unscaledTime;
    }

    private bool StatusVisible => !string.IsNullOrEmpty(_status) && Time.unscaledTime - _statusTime < StatusSeconds;
    private bool ConfirmingRestore => Time.unscaledTime < _confirmRestoreUntil;
    private Option? FocusedOption => !_readOnly && _focus < _options.Count ? _options[_focus] : null;

    public override void Update()
    {
        if (_bindingTarget != null)
        {
            HandleBinding();
            return;
        }

        base.Update();

        if (!isOpen) return;

        if (_readOnly && !RefreshHostSettings()) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.tabKey.wasPressedThisFrame)
            MoveFocus(keyboard.shiftKey.isPressed ? -1 : 1);
        if (keyboard.upArrowKey.wasPressedThisFrame)
            MoveFocus(-1);
        if (keyboard.downArrowKey.wasPressedThisFrame)
            MoveFocus(1);

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            Activate(_focus);

        if (keyboard.leftArrowKey.wasPressedThisFrame)
            AdjustNumerical(-1);
        if (keyboard.rightArrowKey.wasPressedThisFrame)
            AdjustNumerical(1);

        if (keyboard.backspaceKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame)
            ResetFocused();

        if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame)
            Scale(1);
        if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)
            Scale(-1);

        // Only adjust with the wheel while the pointer is over the menu.
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 pos = mouse.position.ReadValue();
            Vector2 guiPos = new Vector2(pos.x, Screen.height - pos.y);
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f && _panelRect.Contains(guiPos) && !RowsNeedScroll())
                AdjustNumerical(scroll > 0f ? 1 : -1);
        }
    }

    /// <summary>Follows changes the host makes while a guest has the menu open; closes it if the host's settings go away.</summary>
    private bool RefreshHostSettings()
    {
        string? payload = HostSettings.ReadFromRoom();
        if (payload == _hostPayload) return true;

        if (!HostSettings.TryParse(payload, out _hostVersion, out _hostRows))
        {
            Close();
            ShowNotice("The host's settings are no longer available");
            return false;
        }

        _hostPayload = payload;
        _focus = Mathf.Min(_focus, FocusCount - 1);
        SetStatus("The host changed a setting");
        return true;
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

            if (System.Array.IndexOf(ReservedKeys, key.keyCode) >= 0)
            {
                SetStatus($"{keyName} is used by this menu. Press another key, or Escape to cancel", StatusKind.Warning);
                return;
            }

            string path = "<Keyboard>/" + key.name;
            string? gameUse = GameUseOf(key);
            if (gameUse != null && _pendingGameKey != path)
            {
                _pendingGameKey = path;
                SetStatus($"{keyName} is also {gameUse}. Press {keyName} again to use it anyway, or another key", StatusKind.Warning);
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

        return System.Array.IndexOf(CommonGameKeys, key.keyCode) >= 0 ? "a game control key" : null;
    }

    private void Activate(int index)
    {
        if (_readOnly && index < RowCount)
        {
            SetStatus("Only the host can change this", StatusKind.Warning);
            return;
        }
        if (index == FocusRestore) { RestoreDefaultsPressed(); return; }
        if (index == FocusSmaller) { Scale(-1); return; }
        if (index == FocusLarger) { Scale(1); return; }

        var option = FocusedOption;
        if (option == null || ExplainIfDisabled(option)) return;

        switch (option.Type)
        {
            case Option.OptionType.Bool:
                option.BoolEntry!.Value = !option.BoolEntry.Value;
                break;

            case Option.OptionType.Int:
                int next = option.IntEntry!.Value + option.Step;
                option.IntEntry.Value = next > option.MaxInt ? option.MinInt : next;
                break;

            case Option.OptionType.Float:
                float nextFloat = option.FloatEntry!.Value + option.FloatStep;
                option.SetFloat(nextFloat > option.MaxFloat + 0.0001f ? option.MinFloat : nextFloat);
                break;

            case Option.OptionType.Action:
                var (message, warning) = option.Run();
                SetStatus(message, warning ? StatusKind.Warning : StatusKind.Info);
                return;

            case Option.OptionType.InputAction:
                _bindingTarget = option;
                _pendingGameKey = null;
                SetStatus("Press a key for the menu. Escape cancels");
                return;
        }

        ReportChange(option);
    }

    private void AdjustNumerical(int delta)
    {
        var option = FocusedOption;
        if (option == null) return;
        if (option.Type != Option.OptionType.Int && option.Type != Option.OptionType.Float) return;
        if (ExplainIfDisabled(option)) return;

        if (option.Type == Option.OptionType.Int)
        {
            int newValue = Mathf.Clamp(option.IntEntry!.Value + delta * option.Step, option.MinInt, option.MaxInt);
            if (newValue == option.IntEntry.Value) return;
            option.IntEntry.Value = newValue;
        }
        else
        {
            float old = option.FloatEntry!.Value;
            option.SetFloat(old + delta * option.FloatStep);
            if (Mathf.Approximately(old, option.FloatEntry.Value)) return;
        }

        ReportChange(option);
    }

    private void ResetFocused()
    {
        var option = FocusedOption;
        if (option == null || ExplainIfDisabled(option)) return;
        if (option.IsDefault)
        {
            SetStatus($"{option.Label} is already at its default ({option.DisplayValue()})");
            return;
        }

        option.ResetToDefault();
        ReportChange(option, "reset to");
    }

    private void RestoreDefaultsPressed()
    {
        if (!ConfirmingRestore)
        {
            _confirmRestoreUntil = Time.unscaledTime + ConfirmSeconds;
            SetStatus("Restore every setting to its default? Press again within 3 seconds to confirm", StatusKind.Warning);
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

    private void ReportChange(Option option, string verb = "set to")
    {
        string message = $"{option.Label} {verb} {option.DisplayValue()}";
        if (!string.IsNullOrEmpty(option.ChangeNote))
            message += $". {option.ChangeNote}";
        SetStatus(message);
    }

    private bool ExplainIfDisabled(Option option)
    {
        string? reason = option.DisabledReason();
        if (reason == null) return false;
        SetStatus($"{option.Label} is locked: {reason}", StatusKind.Warning);
        return true;
    }

    // Locked rows stay focusable so their reason can be read with the keyboard too.
    private void MoveFocus(int delta)
    {
        _focus = (_focus + delta + FocusCount) % FocusCount;
        // Restore defaults isn't shown in the host's read-only view.
        if (_readOnly && _focus == FocusRestore)
            _focus = (_focus + delta + FocusCount) % FocusCount;
        _scrollToFocus = true;
    }

    private void Scale(int delta)
    {
        var entry = Plugin.ConfigurationHandler.ConfigMenuScale;
        int next = Mathf.Clamp(entry.Value + delta, ConfigurationHandler.MenuScaleMin, ConfigurationHandler.MenuScaleMax);
        if (next == entry.Value)
        {
            SetStatus(delta > 0 ? "Menu is at its largest size" : "Menu is at its smallest size");
            return;
        }

        entry.Value = next;
    }

    private static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private void EnsureStyles()
    {
        if (_whiteTex == null) _whiteTex = MakeTex(Color.white);
        if (_buttonTex == null) _buttonTex = MakeTex(RowColor);
        if (_buttonHoverTex == null) _buttonHoverTex = MakeTex(RowSelectedColor);
        if (_buttonActiveTex == null) _buttonActiveTex = MakeTex(ButtonActiveColor);

        if (_stylesScale == ScaleStep && _titleStyle != null) return;
        _stylesScale = ScaleStep;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = TitleFontSize,
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            normal = { textColor = TextColor }
        };

        _labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = OptionFontSize,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(12, 8, 2, 2),
            normal = { textColor = TextColor }
        };
        _labelDimStyle = new GUIStyle(_labelStyle) { normal = { textColor = DimTextColor } };

        _valueStyle = new GUIStyle(_labelStyle)
        {
            alignment = TextAnchor.MiddleRight,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(8, 12, 2, 2),
            normal = { textColor = AccentColor }
        };
        _valueDimStyle = new GUIStyle(_valueStyle) { fontStyle = FontStyle.Normal, normal = { textColor = DimTextColor } };

        _smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = SmallFontSize,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            normal = { textColor = DimTextColor }
        };
        _infoStyle = new GUIStyle(_smallStyle) { normal = { textColor = TextColor } };
        _warnStyle = new GUIStyle(_smallStyle) { normal = { textColor = WarnColor } };

        _playersHeaderStyle = new GUIStyle(_smallStyle) { fontStyle = FontStyle.Bold, wordWrap = false, alignment = TextAnchor.MiddleLeft, normal = { textColor = TextColor } };
        _playerNameStyle = new GUIStyle(_smallStyle) { wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 8, 0, 0), normal = { textColor = TextColor } };
        _playerModStyle = new GUIStyle(_playerNameStyle) { alignment = TextAnchor.MiddleRight, normal = { textColor = AccentColor } };
        _playerDimStyle = new GUIStyle(_playerModStyle) { normal = { textColor = DimTextColor } };

        _buttonStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = SmallFontSize + 1,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(10, 10, 4, 4),
            normal = { background = _buttonTex, textColor = TextColor },
            hover = { background = _buttonHoverTex, textColor = TextColor },
            active = { background = _buttonActiveTex, textColor = AccentColor }
        };
    }

    private string HintText => _readOnly
        ? $"{Plugin.ConfigurationHandler.MenuKeyName} or Esc: close | Tab, Up/Down: move | +/-: size | Only the host can change these"
        : $"{Plugin.ConfigurationHandler.MenuKeyName} or Esc: close | Tab, Up/Down: move | Enter or click: change | Left/Right or wheel: adjust | Backspace: reset | +/-: size | * changed from default";

    private float PanelWidth()
    {
        if (_cachedWidthFrame == Time.frameCount) return _cachedWidth;
        _cachedWidthFrame = Time.frameCount;

        float width = _titleStyle.CalcSize(new GUIContent(TitleText)).x;
        if (_readOnly)
        {
            foreach (var (label, value) in _hostRows)
                width = Mathf.Max(width, _labelStyle.CalcSize(new GUIContent(label)).x + _valueStyle.CalcSize(new GUIContent(value)).x + 24);
        }
        else foreach (var option in _options)
        {
            float w = _labelStyle.CalcSize(new GUIContent(option.Label + "  *")).x
                      + _valueStyle.CalcSize(new GUIContent(option.DisplayValue() + "  (locked)")).x + 24;
            width = Mathf.Max(width, w);
        }

        int min = MinPanelWidth + ScaleStep * 30;
        _cachedWidth = Mathf.Clamp(width + Pad * 2, Mathf.Min(min, Screen.width - 40), Screen.width - 40);
        return _cachedWidth;
    }

    private string TitleText => _readOnly
        ? $"Host's settings  (PEAK Unlimited v{_hostVersion})"
        : "PEAK Unlimited  v" + Plugin.Version;

    private float _rowsViewHeight;
    private float RowsHeight => RowCount * (RowHeight + 4);
    private float RowsContentHeight => RowsHeight + PlayersHeight;

    // Lobby player list under the settings, refreshed twice a second.
    private List<LobbyPlayers.Entry> _players = new();
    private float _nextPlayersRefresh;
    private int PlayerLineHeight => SmallFontSize + 10;
    private float PlayersHeight => 10 + PlayerLineHeight * (1 + Mathf.Max(1, _players.Count));
    private bool RowsNeedScroll() => RowsContentHeight > _rowsViewHeight + 0.5f;

    private void OnGUI()
    {
        EnsureStyles();

        if (!isOpen)
        {
            DrawNotice();
            return;
        }

        if (Event.current.type == EventType.Layout && Time.unscaledTime >= _nextPlayersRefresh)
        {
            _players = LobbyPlayers.Snapshot();
            _nextPlayersRefresh = Time.unscaledTime + 0.5f;
        }

        if (Event.current.type == EventType.Repaint)
        {
            _mouseMoved = Event.current.mousePosition != _lastMousePosition;
            _lastMousePosition = Event.current.mousePosition;
        }

        float width = PanelWidth();
        float inner = width - Pad * 2;
        float titleHeight = _titleStyle.CalcHeight(new GUIContent(TitleText), inner);

        string detail = DetailText(out GUIStyle detailStyle);
        float detailHeight = _smallStyle.CalcHeight(new GUIContent(detail), inner);
        float hintHeight = _smallStyle.CalcHeight(new GUIContent(HintText), inner);
        float buttonHeight = SmallFontSize + 16;

        float fixedHeight = Pad + titleHeight + 8 + 6 + detailHeight + 8 + buttonHeight + 8 + hintHeight + Pad;
        float maxHeight = Screen.height - 40;
        _rowsViewHeight = Mathf.Max(RowHeight + 4, Mathf.Min(RowsContentHeight, maxHeight - fixedHeight));
        _panelRect = new Rect(20, 20, width, fixedHeight + _rowsViewHeight);

        Fill(_panelRect, PanelColor);

        float x = _panelRect.x + Pad;
        float y = _panelRect.y + Pad;
        GUI.Label(new Rect(x, y, inner, titleHeight), TitleText, _titleStyle);
        y += titleHeight + 8;

        DrawRows(new Rect(x, y, inner, _rowsViewHeight));
        y += _rowsViewHeight + 6;

        GUI.Label(new Rect(x, y, inner, detailHeight), detail, detailStyle);
        y += detailHeight + 8;

        DrawButtons(new Rect(x, y, inner, buttonHeight));
        y += buttonHeight + 8;

        GUI.Label(new Rect(x, y, inner, hintHeight), HintText, _smallStyle);
    }

    private void DrawRows(Rect view)
    {
        bool scrolling = RowsNeedScroll();
        float rowWidth = scrolling ? view.width - 18 : view.width;

        if (scrolling && _scrollToFocus && _focus < RowCount)
        {
            float top = _focus * (RowHeight + 4);
            if (top < _scroll.y) _scroll.y = top;
            else if (top + RowHeight > _scroll.y + view.height) _scroll.y = top + RowHeight - view.height;
        }
        _scrollToFocus = false;

        if (scrolling)
            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0, 0, rowWidth, RowsContentHeight));
        else
            GUI.BeginGroup(view);

        for (int i = 0; i < RowCount; i++)
            if (_readOnly) DrawHostRow(i, new Rect(0, i * (RowHeight + 4), rowWidth, RowHeight));
            else DrawRow(i, new Rect(0, i * (RowHeight + 4), rowWidth, RowHeight));

        DrawPlayers(new Rect(0, RowsHeight + 10, rowWidth, PlayersHeight - 10));

        if (scrolling)
            GUI.EndScrollView();
        else
            GUI.EndGroup();
    }

    private void DrawRow(int index, Rect rowRect)
    {
        var option = _options[index];
        bool disabled = option.IsDisabled();
        bool binding = _bindingTarget == option;
        bool focused = index == _focus;
        bool hover = rowRect.Contains(Event.current.mousePosition);

        // Hovering moves focus only when the mouse actually moves, so it doesn't fight keyboard navigation.
        if (hover && _mouseMoved)
            _focus = index;

        Fill(rowRect, focused ? RowSelectedColor : RowColor);
        if (focused)
            Fill(new Rect(rowRect.x, rowRect.y, 4, rowRect.height), disabled ? DimTextColor : AccentColor);
        else if (hover)
            Outline(rowRect, DimTextColor);

        string label = option.IsDefault ? option.Label : option.Label + "  *";
        string value = binding ? "Press a key..." : option.DisplayValue();
        if (disabled) value += "  (locked)";

        GUI.Label(rowRect, label, disabled ? _labelDimStyle : _labelStyle);
        GUI.Label(rowRect, value, disabled ? _valueDimStyle : _valueStyle);

        if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
        {
            _focus = index;
            Activate(index);
        }
    }

    private void DrawPlayers(Rect area)
    {
        float y = area.y;
        int max = LobbyPlayers.MaxPlayers;
        string header = _players.Count == 0 ? "Players" : $"Players  {_players.Count}/{max}";
        GUI.Label(new Rect(area.x, y, area.width, PlayerLineHeight), header, _playersHeaderStyle);
        y += PlayerLineHeight;

        if (_players.Count == 0)
        {
            GUI.Label(new Rect(area.x, y, area.width, PlayerLineHeight), "Host or join a lobby to see who's in it", _smallStyle);
            return;
        }

        foreach (var player in _players)
        {
            var line = new Rect(area.x, y, area.width, PlayerLineHeight);
            string name = player.Name + (player.IsHost ? "  (host)" : "") + (player.IsLocal ? "  (you)" : "");
            string detail = player.ModVersion == null
                ? "no PEAK Unlimited"
                : $"PEAK Unlimited {player.ModVersion}" + (player.Ping >= 0 ? $"  |  {player.Ping} ms" : "");

            GUI.Label(new Rect(line.x, line.y, line.width * 0.55f, line.height), name, _playerNameStyle);
            GUI.Label(line, detail, player.ModVersion == null ? _playerDimStyle : _playerModStyle);
            y += PlayerLineHeight;
        }
    }

    private void DrawHostRow(int index, Rect rowRect)
    {
        var (label, value) = _hostRows[index];
        bool focused = index == _focus;
        bool hover = rowRect.Contains(Event.current.mousePosition);
        if (hover && _mouseMoved)
            _focus = index;

        Fill(rowRect, focused ? RowSelectedColor : RowColor);
        if (focused)
            Fill(new Rect(rowRect.x, rowRect.y, 4, rowRect.height), AccentColor);
        else if (hover)
            Outline(rowRect, DimTextColor);

        GUI.Label(rowRect, label, _labelStyle);
        GUI.Label(rowRect, value, _valueStyle);

        if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
        {
            _focus = index;
            Activate(index);
        }
    }

    private void DrawButtons(Rect rect)
    {
        float small = rect.height + 8;
        const string confirmText = "Press again to restore";
        string restoreText = ConfirmingRestore ? confirmText : "Restore defaults";
        float restoreWidth = _buttonStyle.CalcSize(new GUIContent(confirmText)).x;

        var restoreRect = new Rect(rect.x, rect.y, restoreWidth, rect.height);
        var smallerRect = new Rect(rect.xMax - small * 2 - 4, rect.y, small, rect.height);
        var largerRect = new Rect(rect.xMax - small, rect.y, small, rect.height);

        if (!_readOnly && GUI.Button(restoreRect, restoreText, _buttonStyle)) { _focus = FocusRestore; Activate(FocusRestore); }
        if (GUI.Button(smallerRect, "-", _buttonStyle)) { _focus = FocusSmaller; Activate(FocusSmaller); }
        if (GUI.Button(largerRect, "+", _buttonStyle)) { _focus = FocusLarger; Activate(FocusLarger); }

        if (!_readOnly) Outline(restoreRect, ButtonBorderColor);
        Outline(smallerRect, ButtonBorderColor);
        Outline(largerRect, ButtonBorderColor);

        if (_focus == FocusRestore) Outline(restoreRect, AccentColor, 2);
        if (_focus == FocusSmaller) Outline(smallerRect, AccentColor, 2);
        if (_focus == FocusLarger) Outline(largerRect, AccentColor, 2);
    }

    private string DetailText(out GUIStyle style)
    {
        if (StatusVisible)
        {
            style = _statusKind == StatusKind.Warning ? _warnStyle : _infoStyle;
            return _status;
        }

        style = _smallStyle;
        if (_readOnly && _focus < RowCount) return "Set by the host. Only the host can change it";
        if (_focus == FocusRestore) return "Resets every setting that isn't locked. Asks you to press again to confirm";
        if (_focus == FocusSmaller) return "Makes the menu smaller (also the - key)";
        if (_focus == FocusLarger) return "Makes the menu larger (also the + key)";

        var option = FocusedOption;
        if (option == null) return "";

        string? reason = option.DisabledReason();
        if (reason != null)
        {
            style = _warnStyle;
            return $"{option.Label} is locked: {reason}";
        }

        if (option.Entry == null || option.IsMenuState)
            return option.ChangeNote ?? "";

        string text = $"Default: {option.DefaultDisplayValue()}";
        if (!string.IsNullOrEmpty(option.ChangeNote))
            text += $". {option.ChangeNote}";
        return text;
    }

    private void DrawNotice()
    {
        if (string.IsNullOrEmpty(_notice) || Time.unscaledTime - _noticeTime > NoticeSeconds) return;

        float width = Mathf.Min(_smallStyle.CalcSize(new GUIContent(_notice)).x + Pad * 2, Screen.width - 40);
        float height = _infoStyle.CalcHeight(new GUIContent(_notice), width - Pad * 2) + Pad;
        var rect = new Rect(20, 20, width, height);
        Fill(rect, PanelColor);
        GUI.Label(new Rect(rect.x + Pad, rect.y + Pad / 2f, width - Pad * 2, height - Pad), _notice, _infoStyle);
    }

    private void Fill(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, _whiteTex);
        GUI.color = previous;
    }

    private void Outline(Rect rect, Color color, int thickness = 1)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
        Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
        Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }

    private new void OnDestroy()
    {
        base.OnDestroy();

        foreach (var tex in new[] { _whiteTex, _buttonTex, _buttonHoverTex, _buttonActiveTex })
        {
            if (tex != null) Destroy(tex);
        }

        if (Instance == this)
            Instance = null;
    }
}
