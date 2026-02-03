using System.Windows.Input;

namespace SnapFlow.Models;

/// <summary>
/// Represents a hotkey binding that maps a key combination to a layout.
/// </summary>
public class HotkeyBinding
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string LayoutId { get; set; } = string.Empty;
    public Key Key { get; set; }
    public ModifierKeys Modifiers { get; set; }
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets a display string for this hotkey combination
    /// </summary>
    public string DisplayString
    {
        get
        {
            var parts = new List<string>();

            if (Modifiers.HasFlag(ModifierKeys.Windows))
                parts.Add("Win");
            if (Modifiers.HasFlag(ModifierKeys.Control))
                parts.Add("Ctrl");
            if (Modifiers.HasFlag(ModifierKeys.Alt))
                parts.Add("Alt");
            if (Modifiers.HasFlag(ModifierKeys.Shift))
                parts.Add("Shift");

            parts.Add(Key.ToString());

            return string.Join(" + ", parts);
        }
    }

    /// <summary>
    /// Checks if this binding conflicts with another binding
    /// </summary>
    public bool ConflictsWith(HotkeyBinding other)
    {
        if (other == null) return false;
        return Key == other.Key && Modifiers == other.Modifiers;
    }

    /// <summary>
    /// Checks if the given key and modifiers match this binding
    /// </summary>
    public bool Matches(Key key, ModifierKeys modifiers)
    {
        return Key == key && Modifiers == modifiers;
    }
}

/// <summary>
/// Special action hotkeys (not layout-specific)
/// </summary>
public class ActionHotkey
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public HotkeyAction Action { get; set; }
    public Key Key { get; set; }
    public ModifierKeys Modifiers { get; set; }
    public bool IsEnabled { get; set; } = true;

    public string DisplayString
    {
        get
        {
            var parts = new List<string>();

            if (Modifiers.HasFlag(ModifierKeys.Windows))
                parts.Add("Win");
            if (Modifiers.HasFlag(ModifierKeys.Control))
                parts.Add("Ctrl");
            if (Modifiers.HasFlag(ModifierKeys.Alt))
                parts.Add("Alt");
            if (Modifiers.HasFlag(ModifierKeys.Shift))
                parts.Add("Shift");

            parts.Add(Key.ToString());

            return string.Join(" + ", parts);
        }
    }
}

/// <summary>
/// Predefined actions that can be bound to hotkeys
/// </summary>
public enum HotkeyAction
{
    ShowOverlay,
    ShowControls,
    ShowLayoutEditor,
    Cancel
}
