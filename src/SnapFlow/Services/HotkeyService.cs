using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using SnapFlow.Models;

namespace SnapFlow.Services;

/// <summary>
/// Service for global hotkey registration and management using Win32 APIs.
/// </summary>
public class HotkeyService : IDisposable
{
    #region Win32 Imports

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // Modifier key constants for RegisterHotKey
    private const uint MOD_NONE = 0x0000;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;

    private const int WM_HOTKEY = 0x0312;

    #endregion

    private readonly Dictionary<int, RegisteredHotkey> _registeredHotkeys = new();
    private readonly ConfigService _configService;
    private int _nextHotkeyId = 1;
    private IntPtr _windowHandle = IntPtr.Zero;
    private HwndSource? _hwndSource;
    private bool _disposed;

    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    public HotkeyService(ConfigService configService)
    {
        _configService = configService;
    }

    /// <summary>
    /// Initializes the hotkey service with a window handle for receiving messages.
    /// Must be called after the main window is created.
    /// </summary>
    public void Initialize(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _windowHandle = helper.Handle;

        _hwndSource = HwndSource.FromHwnd(_windowHandle);
        _hwndSource?.AddHook(WndProc);
    }

    /// <summary>
    /// Loads and registers all hotkeys from configuration.
    /// </summary>
    public async Task LoadAndRegisterHotkeysAsync()
    {
        var config = await _configService.LoadKeybindingsAsync();

        // Register action hotkeys
        foreach (var actionHotkey in config.ActionHotkeys.Where(h => h.IsEnabled))
        {
            RegisterActionHotkey(actionHotkey);
        }

        // Register layout hotkeys
        foreach (var layoutBinding in config.LayoutBindings.Where(b => b.IsEnabled))
        {
            RegisterLayoutHotkey(layoutBinding);
        }
    }

    /// <summary>
    /// Registers a hotkey for a specific action.
    /// </summary>
    public bool RegisterActionHotkey(ActionHotkey hotkey)
    {
        if (_windowHandle == IntPtr.Zero)
            return false;

        var id = _nextHotkeyId++;
        var modifiers = ConvertModifiers(hotkey.Modifiers);
        var vk = KeyInterop.VirtualKeyFromKey(hotkey.Key);

        if (RegisterHotKey(_windowHandle, id, modifiers | MOD_NOREPEAT, (uint)vk))
        {
            _registeredHotkeys[id] = new RegisteredHotkey
            {
                Id = id,
                Action = hotkey.Action,
                LayoutId = null,
                Key = hotkey.Key,
                Modifiers = hotkey.Modifiers
            };
            return true;
        }

        return false;
    }

    /// <summary>
    /// Registers a hotkey for a specific layout.
    /// </summary>
    public bool RegisterLayoutHotkey(HotkeyBinding binding)
    {
        if (_windowHandle == IntPtr.Zero)
            return false;

        var id = _nextHotkeyId++;
        var modifiers = ConvertModifiers(binding.Modifiers);
        var vk = KeyInterop.VirtualKeyFromKey(binding.Key);

        if (RegisterHotKey(_windowHandle, id, modifiers | MOD_NOREPEAT, (uint)vk))
        {
            _registeredHotkeys[id] = new RegisteredHotkey
            {
                Id = id,
                Action = null,
                LayoutId = binding.LayoutId,
                Key = binding.Key,
                Modifiers = binding.Modifiers
            };
            return true;
        }

        return false;
    }

    /// <summary>
    /// Unregisters all hotkeys.
    /// </summary>
    public void UnregisterAllHotkeys()
    {
        if (_windowHandle == IntPtr.Zero)
            return;

        foreach (var id in _registeredHotkeys.Keys.ToList())
        {
            UnregisterHotKey(_windowHandle, id);
        }

        _registeredHotkeys.Clear();
    }

    /// <summary>
    /// Unregisters a specific hotkey by its registered ID.
    /// </summary>
    public void UnregisterHotkey(int hotkeyId)
    {
        if (_windowHandle == IntPtr.Zero || !_registeredHotkeys.ContainsKey(hotkeyId))
            return;

        UnregisterHotKey(_windowHandle, hotkeyId);
        _registeredHotkeys.Remove(hotkeyId);
    }

    /// <summary>
    /// Checks if a key combination conflicts with any registered hotkey.
    /// </summary>
    public bool HasConflict(Key key, ModifierKeys modifiers, string? excludeLayoutId = null)
    {
        return _registeredHotkeys.Values.Any(h =>
            h.Key == key &&
            h.Modifiers == modifiers &&
            h.LayoutId != excludeLayoutId);
    }

    /// <summary>
    /// Gets all currently registered hotkeys.
    /// </summary>
    public IReadOnlyList<RegisteredHotkey> GetRegisteredHotkeys()
    {
        return _registeredHotkeys.Values.ToList();
    }

    /// <summary>
    /// Re-registers all hotkeys from configuration (useful after config changes).
    /// </summary>
    public async Task RefreshHotkeysAsync()
    {
        UnregisterAllHotkeys();
        await LoadAndRegisterHotkeysAsync();
    }

    private uint ConvertModifiers(ModifierKeys modifiers)
    {
        uint result = MOD_NONE;

        if (modifiers.HasFlag(ModifierKeys.Alt))
            result |= MOD_ALT;
        if (modifiers.HasFlag(ModifierKeys.Control))
            result |= MOD_CONTROL;
        if (modifiers.HasFlag(ModifierKeys.Shift))
            result |= MOD_SHIFT;
        if (modifiers.HasFlag(ModifierKeys.Windows))
            result |= MOD_WIN;

        return result;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            var hotkeyId = wParam.ToInt32();

            if (_registeredHotkeys.TryGetValue(hotkeyId, out var hotkey))
            {
                HotkeyPressed?.Invoke(this, new HotkeyPressedEventArgs(hotkey));
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        UnregisterAllHotkeys();
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource?.Dispose();
        _disposed = true;
    }
}

/// <summary>
/// Represents a registered hotkey with its action or layout association.
/// </summary>
public class RegisteredHotkey
{
    public int Id { get; set; }
    public HotkeyAction? Action { get; set; }
    public string? LayoutId { get; set; }
    public Key Key { get; set; }
    public ModifierKeys Modifiers { get; set; }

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
/// Event args for hotkey pressed events.
/// </summary>
public class HotkeyPressedEventArgs : EventArgs
{
    public RegisteredHotkey Hotkey { get; }

    public HotkeyPressedEventArgs(RegisteredHotkey hotkey)
    {
        Hotkey = hotkey;
    }
}
