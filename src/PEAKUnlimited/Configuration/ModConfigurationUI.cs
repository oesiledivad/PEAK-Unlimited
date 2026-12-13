#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PEAKUnlimited.Configuration;

public class ModConfigurationUI : MenuWindow
{
    public static ModConfigurationUI? Instance;

    /// <summary>Frame on which the menu key was last rebound; the plugin ignores the menu key on that frame.</summary>
    public static int LastRebindFrame = -1;

    // Escape closes the menu through the game's own window handling.
    public override bool closeOnUICancel => true;

    private List<Option> _options = new();
    private int _selectedIndex;

    private Option? _bindingTarget;
    private bool _confirmRestore;

    private string _status = "";
    private float _statusTime = -100f;
    private const float StatusSeconds = 5f;

    private Rect _panelRect;
    private Vector2 _lastMousePosition;
    private bool _mouseMoved;
    private Texture2D? _whiteTex;
    private GUIStyle _titleStyle = null!;
    private GUIStyle _labelStyle = null!;
    private GUIStyle _valueStyle = null!;
    private GUIStyle _smallStyle = null!;
    private GUIStyle _buttonStyle = null!;
    private int _stylesScale = int.MinValue;

    private const int Pad = 12;
    private const int MinPanelWidth = 480;

    // Palette: all text is at least 4.5:1 against the panel and row backgrounds.
    private static readonly Color PanelColor = new(0.07f, 0.08f, 0.10f, 0.94f);
    private static readonly Color RowColor = new(0.15f, 0.16f, 0.19f, 1f);
    private static readonly Color RowHoverColor = new(0.22f, 0.23f, 0.27f, 1f);
    private static readonly Color AccentColor = new(1f, 0.78f, 0.35f, 1f);
    private static readonly Color TextColor = new(0.95f, 0.95f, 0.95f, 1f);
    private static readonly Color DimTextColor = new(0.68f, 0.70f, 0.74f, 1f);
    private static readonly Color WarnColor = new(1f, 0.62f, 0.55f, 1f);

    private static readonly Key[] ReservedKeys =
    {
        Key.Tab, Key.Enter, Key.NumpadEnter, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow,
        Key.Backspace, Key.Delete, Key.Equals, Key.Minus, Key.NumpadPlus, Key.NumpadMinus
    };

    private static int ScaleStep => Plugin.ConfigurationHandler?.ConfigMenuScale?.Value ?? 0;
    private int TitleFontSize => 22 + ScaleStep * 2;
    private int OptionFontSize => 16 + ScaleStep * 2;
    private int SmallFontSize => 13 + ScaleStep * 2;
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
        _selectedIndex = 0;
    }

    public void ToggleMenu()
    {
        if (isOpen)
        {
            Close();
            return;
        }

        Open();
        if (_options.Count > 0 && _options[_selectedIndex].IsDisabled())
            CycleSelection(1);
    }

    public override void OnClose()
    {
        base.OnClose();
        _bindingTarget = null;
        _confirmRestore = false;
    }

    private void SetStatus(string message)
    {
        _status = message;
        _statusTime = Time.unscaledTime;
    }

    public override void Update()
    {
        if (_bindingTarget != null)
        {
            HandleBinding();
            return;
        }

        base.Update();

        if (!isOpen || _options.Count == 0) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.tabKey.wasPressedThisFrame)
            CycleSelection(keyboard.shiftKey.isPressed ? -1 : 1);
        if (keyboard.upArrowKey.wasPressedThisFrame)
            CycleSelection(-1);
        if (keyboard.downArrowKey.wasPressedThisFrame)
            CycleSelection(1);

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            ToggleSelected();

        if (keyboard.leftArrowKey.wasPressedThisFrame)
            AdjustNumerical(-1);
        if (keyboard.rightArrowKey.wasPressedThisFrame)
            AdjustNumerical(1);

        if (keyboard.backspaceKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame)
            ResetSelected();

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
            if (scroll != 0f && _panelRect.Contains(guiPos))
                AdjustNumerical(scroll > 0f ? 1 : -1);
        }
    }

    private void HandleBinding()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.anyKey.wasPressedThisFrame) return;

        var target = _bindingTarget!;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            _bindingTarget = null;
            SetStatus($"{target.Label} unchanged");
            return;
        }

        foreach (KeyControl key in keyboard.allKeys)
        {
            if (key == null || !key.wasPressedThisFrame) continue;

            if (System.Array.IndexOf(ReservedKeys, key.keyCode) >= 0)
            {
                SetStatus($"{ConfigurationHandler.KeyName(key.path)} is used by this menu. Press another key, or Escape to cancel");
                return;
            }

            LastRebindFrame = Time.frameCount;
            target.StringEntry!.Value = "<Keyboard>/" + key.name;
            Plugin.Logger.LogInfo($"Rebound {target.Label} to {target.StringEntry.Value}");
            SetStatus($"{target.Label} set to {target.DisplayValue()}");
            _bindingTarget = null;
            return;
        }
    }

    private void ToggleSelected()
    {
        if (_options.Count == 0) return;
        var option = _options[_selectedIndex];
        if (ExplainIfDisabled(option)) return;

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

            case Option.OptionType.InputAction:
                _bindingTarget = option;
                SetStatus("Press a key for the menu. Escape cancels");
                return;
        }

        ReportChange(option);
    }

    private void AdjustNumerical(int delta)
    {
        if (_options.Count == 0) return;
        var option = _options[_selectedIndex];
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

    private void ResetSelected()
    {
        if (_options.Count == 0) return;
        var option = _options[_selectedIndex];
        if (ExplainIfDisabled(option)) return;
        if (option.IsDefault)
        {
            SetStatus($"{option.Label} is already at its default ({option.DisplayValue()})");
            return;
        }

        option.ResetToDefault();
        ReportChange(option, "reset to");
    }

    private void RestoreDefaults()
    {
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
        SetStatus($"{option.Label} is locked: {reason}");
        return true;
    }

    private void CycleSelection(int delta)
    {
        if (_options.Count == 0) return;

        int startIndex = _selectedIndex;
        do
        {
            _selectedIndex = (_selectedIndex + delta + _options.Count) % _options.Count;
            if (!_options[_selectedIndex].IsDisabled())
                break;
        } while (_selectedIndex != startIndex);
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

    private void EnsureStyles()
    {
        if (_whiteTex == null)
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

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

        _valueStyle = new GUIStyle(_labelStyle)
        {
            alignment = TextAnchor.MiddleRight,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(8, 12, 2, 2),
            normal = { textColor = AccentColor }
        };

        _smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = SmallFontSize,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            normal = { textColor = DimTextColor }
        };

        _buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = SmallFontSize + 1,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(10, 10, 4, 4)
        };
    }

    private string HintText =>
        $"{Plugin.ConfigurationHandler.MenuKeyName} or Esc: close • Tab/↑↓: move • Enter/click: change • ←/→ or wheel: adjust • Backspace: reset • +/-: size";

    private float PanelWidth()
    {
        float width = _titleStyle.CalcSize(new GUIContent(TitleText)).x;
        foreach (var option in _options)
        {
            float w = _labelStyle.CalcSize(new GUIContent(option.Label)).x
                      + _valueStyle.CalcSize(new GUIContent(option.DisplayValue() + "  (locked)")).x + 24;
            width = Mathf.Max(width, w);
        }

        int min = MinPanelWidth + ScaleStep * 30;
        return Mathf.Clamp(width + Pad * 2, min, Screen.width - 40);
    }

    private static string TitleText => "PEAK Unlimited  v" + Plugin.Version;

    private void OnGUI()
    {
        if (!isOpen) return;

        EnsureStyles();

        if (Event.current.type == EventType.Repaint)
        {
            _mouseMoved = Event.current.mousePosition != _lastMousePosition;
            _lastMousePosition = Event.current.mousePosition;
        }

        float width = PanelWidth();
        float inner = width - Pad * 2;
        float titleHeight = _titleStyle.CalcHeight(new GUIContent(TitleText), inner);
        float rowsHeight = _options.Count * (RowHeight + 4);

        string detail = DetailText();
        float detailHeight = _smallStyle.CalcHeight(new GUIContent(detail), inner);
        float hintHeight = _smallStyle.CalcHeight(new GUIContent(HintText), inner);
        float buttonHeight = SmallFontSize + 16;

        float height = Pad + titleHeight + 8 + rowsHeight + 6 + detailHeight + 8 + buttonHeight + 8 + hintHeight + Pad;
        _panelRect = new Rect(20, 20, width, Mathf.Min(height, Screen.height - 40));

        Fill(_panelRect, PanelColor);

        float y = _panelRect.y + Pad;
        GUI.Label(new Rect(_panelRect.x + Pad, y, inner, titleHeight), TitleText, _titleStyle);
        y += titleHeight + 8;

        for (int i = 0; i < _options.Count; i++)
        {
            DrawRow(i, new Rect(_panelRect.x + Pad, y, inner, RowHeight));
            y += RowHeight + 4;
        }

        y += 6;
        var detailStyle = new GUIStyle(_smallStyle) { normal = { textColor = DetailColor() } };
        GUI.Label(new Rect(_panelRect.x + Pad, y, inner, detailHeight), detail, detailStyle);
        y += detailHeight + 8;

        DrawButtons(new Rect(_panelRect.x + Pad, y, inner, buttonHeight));
        y += buttonHeight + 8;

        GUI.Label(new Rect(_panelRect.x + Pad, y, inner, hintHeight), HintText, _smallStyle);
    }

    private void DrawRow(int index, Rect rowRect)
    {
        var option = _options[index];
        bool disabled = option.IsDisabled();
        bool binding = _bindingTarget == option;
        bool hover = rowRect.Contains(Event.current.mousePosition);

        // Hovering selects a row only when the mouse actually moves, so it doesn't fight keyboard navigation.
        if (hover && !disabled && _mouseMoved)
            _selectedIndex = index;

        bool selected = index == _selectedIndex && !disabled;

        Fill(rowRect, selected || hover && !disabled ? RowHoverColor : RowColor);
        if (selected)
            Fill(new Rect(rowRect.x, rowRect.y, 4, rowRect.height), AccentColor);

        var labelStyle = _labelStyle;
        var valueStyle = _valueStyle;
        if (disabled)
        {
            labelStyle = new GUIStyle(_labelStyle) { normal = { textColor = DimTextColor } };
            valueStyle = new GUIStyle(_valueStyle) { normal = { textColor = DimTextColor }, fontStyle = FontStyle.Normal };
        }

        string label = option.IsDefault ? option.Label : option.Label + "  •";
        string value = binding ? "Press a key…" : option.DisplayValue();
        if (disabled) value += "  (locked)";

        GUI.Label(rowRect, label, labelStyle);
        GUI.Label(rowRect, value, valueStyle);

        if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
        {
            _selectedIndex = index;
            ToggleSelected();
        }
    }

    private void DrawButtons(Rect rect)
    {
        float small = rect.height + 8;
        string restoreText = _confirmRestore ? "Click again to restore defaults" : "Restore defaults";
        float restoreWidth = _buttonStyle.CalcSize(new GUIContent("Click again to restore defaults")).x;

        if (GUI.Button(new Rect(rect.x, rect.y, restoreWidth, rect.height), restoreText, _buttonStyle))
        {
            if (_confirmRestore)
            {
                _confirmRestore = false;
                RestoreDefaults();
            }
            else
            {
                _confirmRestore = true;
                SetStatus("Restore every setting to its default? Click again to confirm");
            }
        }

        if (GUI.Button(new Rect(rect.xMax - small * 2 - 4, rect.y, small, rect.height), "−", _buttonStyle))
            Scale(-1);
        if (GUI.Button(new Rect(rect.xMax - small, rect.y, small, rect.height), "+", _buttonStyle))
            Scale(1);
    }

    private string DetailText()
    {
        if (Time.unscaledTime - _statusTime < StatusSeconds && !string.IsNullOrEmpty(_status))
            return _status;

        if (_options.Count == 0) return "";
        var option = _options[_selectedIndex];
        string? reason = option.DisabledReason();
        if (reason != null) return $"{option.Label} is locked: {reason}";

        string text = $"Default: {option.DefaultDisplayValue()}";
        if (!string.IsNullOrEmpty(option.ChangeNote))
            text += $". {option.ChangeNote}";
        return text;
    }

    private Color DetailColor()
    {
        bool showingStatus = Time.unscaledTime - _statusTime < StatusSeconds && !string.IsNullOrEmpty(_status);
        if (showingStatus) return _status.Contains("locked") || _status.Contains("used by") ? WarnColor : TextColor;
        return _options.Count > 0 && _options[_selectedIndex].IsDisabled() ? WarnColor : DimTextColor;
    }

    private void Fill(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, _whiteTex);
        GUI.color = previous;
    }

    private new void OnDestroy()
    {
        base.OnDestroy();

        if (_whiteTex != null)
        {
            Destroy(_whiteTex);
            _whiteTex = null;
        }

        if (Instance == this)
            Instance = null;
    }
}
