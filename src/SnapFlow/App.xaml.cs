using System.Windows;
using SnapFlow.Models;
using SnapFlow.Services;
using SnapFlow.ViewModels;
using SnapFlow.Views;

namespace SnapFlow;

public partial class App : Application
{
    private TrayIconManager? _trayIconManager;
    private HotkeyService? _hotkeyService;
    private ConfigService? _configService;
    private WindowService? _windowService;
    private LayoutService? _layoutService;

    private Window? _hiddenWindow;
    private OverlayWindow? _overlayWindow;
    private ControlsWindow? _controlsWindow;
    private LayoutEditorWindow? _layoutEditorWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Initialize services
        _configService = new ConfigService();
        _windowService = new WindowService();
        _layoutService = new LayoutService(_windowService, _configService);
        _hotkeyService = new HotkeyService(_configService);

        // Create hidden window for hotkey registration
        _hiddenWindow = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false
        };
        _hiddenWindow.Show();
        _hiddenWindow.Hide();

        // Initialize hotkey service
        _hotkeyService.Initialize(_hiddenWindow);
        _hotkeyService.HotkeyPressed += HotkeyService_HotkeyPressed;
        await _hotkeyService.LoadAndRegisterHotkeysAsync();

        // Initialize tray icon
        _trayIconManager = new TrayIconManager();
        _trayIconManager.ShowOverlayRequested += (s, e) => ShowOverlay();
        _trayIconManager.ShowControlsRequested += (s, e) => ShowControls();
        _trayIconManager.ShowLayoutEditorRequested += (s, e) => ShowLayoutEditor();
        _trayIconManager.ExitRequested += (s, e) => ExitApplication();
        _trayIconManager.Initialize();

        // Show balloon tip on startup
        _trayIconManager.ShowBalloonTip(
            "SnapFlow Running",
            "Press Win+Shift+L to select a layout");
    }

    private void HotkeyService_HotkeyPressed(object? sender, HotkeyPressedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            if (e.Hotkey.Action.HasValue)
            {
                switch (e.Hotkey.Action.Value)
                {
                    case HotkeyAction.ShowOverlay:
                        ShowOverlay();
                        break;
                    case HotkeyAction.ShowControls:
                        ShowControls();
                        break;
                    case HotkeyAction.ShowLayoutEditor:
                        ShowLayoutEditor();
                        break;
                    case HotkeyAction.Cancel:
                        CloseAllWindows();
                        break;
                }
            }
            else if (!string.IsNullOrEmpty(e.Hotkey.LayoutId))
            {
                ApplyLayoutDirectly(e.Hotkey.LayoutId);
            }
        });
    }

    private void ShowOverlay()
    {
        // If overlay exists and is visible, close it (toggle behavior)
        if (_overlayWindow != null)
        {
            if (_overlayWindow.IsVisible)
            {
                _overlayWindow.Close();
                return;
            }
            else
            {
                // Window exists but not visible - clean it up
                _overlayWindow = null;
            }
        }

        var viewModel = new OverlayViewModel(_layoutService!, _windowService!);
        _overlayWindow = new OverlayWindow(viewModel);
        _overlayWindow.Closed += (s, e) => _overlayWindow = null;
        _overlayWindow.Show();
        _overlayWindow.Activate();
    }

    private void ShowControls()
    {
        if (_controlsWindow != null && _controlsWindow.IsVisible)
        {
            _controlsWindow.Activate();
            return;
        }

        var viewModel = new ControlsViewModel(_layoutService!, _configService!, _hotkeyService!);
        viewModel.EditLayoutRequested += (s, layout) =>
        {
            _controlsWindow?.Close();
            ShowLayoutEditor(layout);
        };
        viewModel.NewLayoutRequested += (s, e) =>
        {
            _controlsWindow?.Close();
            ShowLayoutEditor();
        };
        viewModel.ApplyLayoutRequested += (s, layout) =>
        {
            ApplyLayoutWithWindows(layout);
        };

        _controlsWindow = new ControlsWindow(viewModel);
        _controlsWindow.Closed += (s, e) => _controlsWindow = null;
        _controlsWindow.Show();
        _controlsWindow.Activate();
    }

    private void ShowLayoutEditor(Layout? layoutToEdit = null)
    {
        if (_layoutEditorWindow != null && _layoutEditorWindow.IsVisible)
        {
            _layoutEditorWindow.Activate();
            return;
        }

        var viewModel = new LayoutEditorViewModel(_layoutService!, _configService!);
        viewModel.SaveCompleted += async (s, e) =>
        {
            // Refresh hotkeys in case layout IDs changed
            if (_hotkeyService != null)
            {
                await _hotkeyService.RefreshHotkeysAsync();
            }
        };

        _layoutEditorWindow = new LayoutEditorWindow(viewModel);
        _layoutEditorWindow.Closed += (s, e) => _layoutEditorWindow = null;

        if (layoutToEdit != null)
        {
            viewModel.LoadLayout(layoutToEdit);
        }
        else
        {
            viewModel.NewLayout();
        }

        _layoutEditorWindow.Show();
        _layoutEditorWindow.Activate();
    }

    private async void ApplyLayoutDirectly(string layoutId)
    {
        var layout = await _layoutService!.GetLayoutByIdAsync(layoutId);
        if (layout != null)
        {
            ApplyLayoutWithWindows(layout);
        }
    }

    private void ApplyLayoutWithWindows(Layout layout)
    {
        // Get windows and apply layout sequentially
        var windows = _windowService!.GetOpenWindows();
        _layoutService!.ApplyLayoutSequentially(layout, windows);

        _trayIconManager?.ShowBalloonTip(
            "Layout Applied",
            $"Applied '{layout.Name}' to {Math.Min(windows.Count, layout.ZoneCount)} windows");
    }

    private void CloseAllWindows()
    {
        _overlayWindow?.Close();
        _controlsWindow?.Close();
        _layoutEditorWindow?.Close();
    }

    private void ExitApplication()
    {
        CloseAllWindows();
        _hotkeyService?.Dispose();
        _trayIconManager?.Dispose();
        _hiddenWindow?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _trayIconManager?.Dispose();
        base.OnExit(e);
    }
}
