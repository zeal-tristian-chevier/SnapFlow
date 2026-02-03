using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SnapFlow.Models;
using SnapFlow.Services;

namespace SnapFlow.ViewModels;

/// <summary>
/// ViewModel for the controls/settings window.
/// </summary>
public partial class ControlsViewModel : ViewModelBase
{
    private readonly LayoutService _layoutService;
    private readonly ConfigService _configService;
    private readonly HotkeyService _hotkeyService;

    [ObservableProperty]
    private ObservableCollection<LayoutWithBinding> _layouts = new();

    [ObservableProperty]
    private LayoutWithBinding? _selectedLayout;

    [ObservableProperty]
    private bool _isCapturingHotkey;

    [ObservableProperty]
    private string? _capturedHotkeyDisplay;

    [ObservableProperty]
    private Key _capturedKey;

    [ObservableProperty]
    private ModifierKeys _capturedModifiers;

    [ObservableProperty]
    private AppConfig _settings = new();

    [ObservableProperty]
    private string? _statusMessage;

    public event EventHandler? CloseRequested;
    public event EventHandler<Layout>? EditLayoutRequested;
    public event EventHandler? NewLayoutRequested;
    public event EventHandler<Layout>? ApplyLayoutRequested;

    public ControlsViewModel(LayoutService layoutService, ConfigService configService, HotkeyService hotkeyService)
    {
        _layoutService = layoutService;
        _configService = configService;
        _hotkeyService = hotkeyService;
    }

    public async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            await LoadLayoutsAsync();
            Settings = await _configService.LoadSettingsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task LoadLayoutsAsync()
    {
        var layouts = await _layoutService.GetLayoutsAsync();
        var keybindings = await _configService.LoadKeybindingsAsync();

        var layoutsWithBindings = layouts.Select(l => new LayoutWithBinding
        {
            Layout = l,
            Binding = keybindings.LayoutBindings.FirstOrDefault(b => b.LayoutId == l.Id)
        }).ToList();

        Layouts = new ObservableCollection<LayoutWithBinding>(layoutsWithBindings);
    }

    [RelayCommand]
    private void SelectLayout(LayoutWithBinding layout)
    {
        SelectedLayout = layout;
    }

    [RelayCommand]
    private void ApplyLayout(LayoutWithBinding layoutWithBinding)
    {
        ApplyLayoutRequested?.Invoke(this, layoutWithBinding.Layout);
        ShowStatus($"Layout '{layoutWithBinding.Layout.Name}' applied");
    }

    [RelayCommand]
    private void EditLayout(LayoutWithBinding layoutWithBinding)
    {
        if (layoutWithBinding.Layout.IsBuiltIn)
        {
            ShowStatus("Built-in layouts cannot be edited");
            return;
        }

        EditLayoutRequested?.Invoke(this, layoutWithBinding.Layout);
    }

    [RelayCommand]
    private async Task DeleteLayoutAsync(LayoutWithBinding layoutWithBinding)
    {
        if (layoutWithBinding.Layout.IsBuiltIn)
        {
            ShowStatus("Built-in layouts cannot be deleted");
            return;
        }

        await _layoutService.DeleteLayoutAsync(layoutWithBinding.Layout.Id);
        Layouts.Remove(layoutWithBinding);
        await _hotkeyService.RefreshHotkeysAsync();
        ShowStatus($"Layout '{layoutWithBinding.Layout.Name}' deleted");
    }

    [RelayCommand]
    private async Task ToggleLayoutEnabledAsync(LayoutWithBinding layoutWithBinding)
    {
        layoutWithBinding.Layout.IsEnabled = !layoutWithBinding.Layout.IsEnabled;
        await _layoutService.UpdateLayoutAsync(layoutWithBinding.Layout);
        await _hotkeyService.RefreshHotkeysAsync();

        var status = layoutWithBinding.Layout.IsEnabled ? "enabled" : "disabled";
        ShowStatus($"Layout '{layoutWithBinding.Layout.Name}' {status}");
    }

    [RelayCommand]
    private void NewLayout()
    {
        NewLayoutRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void StartCaptureHotkey(LayoutWithBinding layoutWithBinding)
    {
        SelectedLayout = layoutWithBinding;
        IsCapturingHotkey = true;
        CapturedHotkeyDisplay = "Press a key combination...";
        CapturedKey = Key.None;
        CapturedModifiers = ModifierKeys.None;
    }

    [RelayCommand]
    private void CancelCaptureHotkey()
    {
        IsCapturingHotkey = false;
        CapturedHotkeyDisplay = null;
    }

    public void ProcessKeyDown(Key key, ModifierKeys modifiers)
    {
        if (!IsCapturingHotkey || SelectedLayout == null)
            return;

        // Ignore modifier-only keys
        if (key == Key.LeftCtrl || key == Key.RightCtrl ||
            key == Key.LeftAlt || key == Key.RightAlt ||
            key == Key.LeftShift || key == Key.RightShift ||
            key == Key.LWin || key == Key.RWin ||
            key == Key.System)
        {
            return;
        }

        CapturedKey = key;
        CapturedModifiers = modifiers;
        UpdateCapturedHotkeyDisplay();
    }

    private void UpdateCapturedHotkeyDisplay()
    {
        var parts = new List<string>();

        if (CapturedModifiers.HasFlag(ModifierKeys.Windows))
            parts.Add("Win");
        if (CapturedModifiers.HasFlag(ModifierKeys.Control))
            parts.Add("Ctrl");
        if (CapturedModifiers.HasFlag(ModifierKeys.Alt))
            parts.Add("Alt");
        if (CapturedModifiers.HasFlag(ModifierKeys.Shift))
            parts.Add("Shift");

        if (CapturedKey != Key.None)
            parts.Add(CapturedKey.ToString());

        CapturedHotkeyDisplay = parts.Count > 0 ? string.Join(" + ", parts) : "Press a key combination...";
    }

    [RelayCommand]
    private async Task SaveCapturedHotkeyAsync()
    {
        if (!IsCapturingHotkey || SelectedLayout == null || CapturedKey == Key.None)
            return;

        // Check for conflicts
        if (_hotkeyService.HasConflict(CapturedKey, CapturedModifiers, SelectedLayout.Layout.Id))
        {
            ShowStatus("This hotkey is already in use");
            return;
        }

        var binding = new HotkeyBinding
        {
            Id = Guid.NewGuid().ToString(),
            LayoutId = SelectedLayout.Layout.Id,
            Key = CapturedKey,
            Modifiers = CapturedModifiers,
            IsEnabled = true
        };

        await _configService.SetLayoutBindingAsync(binding);
        await _hotkeyService.RefreshHotkeysAsync();

        SelectedLayout.Binding = binding;
        IsCapturingHotkey = false;

        ShowStatus($"Hotkey set for '{SelectedLayout.Layout.Name}'");
    }

    [RelayCommand]
    private async Task ClearHotkeyAsync(LayoutWithBinding layoutWithBinding)
    {
        if (layoutWithBinding.Binding == null)
            return;

        await _configService.RemoveLayoutBindingAsync(layoutWithBinding.Layout.Id);
        await _hotkeyService.RefreshHotkeysAsync();

        layoutWithBinding.Binding = null;
        ShowStatus($"Hotkey cleared for '{layoutWithBinding.Layout.Name}'");
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        await _configService.SaveSettingsAsync(Settings);
        ShowStatus("Settings saved");
    }

    [RelayCommand]
    private async Task ExportLayoutsAsync()
    {
        var json = await _layoutService.ExportLayoutsAsync(false);
        System.Windows.Clipboard.SetText(json);
        ShowStatus("Layouts copied to clipboard");
    }

    [RelayCommand]
    private async Task ImportLayoutsAsync()
    {
        try
        {
            var json = System.Windows.Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(json))
            {
                ShowStatus("Clipboard is empty");
                return;
            }

            var count = await _layoutService.ImportLayoutsAsync(json);
            await LoadLayoutsAsync();
            ShowStatus($"Imported {count} layout(s)");
        }
        catch (Exception)
        {
            ShowStatus("Failed to import layouts - invalid format");
        }
    }

    [RelayCommand]
    private void Close()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void ShowStatus(string message)
    {
        StatusMessage = message;

        // Auto-clear after 3 seconds
        Task.Delay(3000).ContinueWith(_ =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                if (StatusMessage == message)
                    StatusMessage = null;
            });
        });
    }
}

/// <summary>
/// Combines a layout with its hotkey binding for display.
/// </summary>
public partial class LayoutWithBinding : ObservableObject
{
    [ObservableProperty]
    private Layout _layout = new();

    [ObservableProperty]
    private HotkeyBinding? _binding;

    public string HotkeyDisplay => Binding?.DisplayString ?? "Not set";
    public bool HasHotkey => Binding != null;
}
