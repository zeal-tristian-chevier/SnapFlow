using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SnapFlow.Models;
using SnapFlow.Services;

namespace SnapFlow.ViewModels;

/// <summary>
/// ViewModel for the layout selection overlay.
/// </summary>
public partial class OverlayViewModel : ViewModelBase
{
    private readonly LayoutService _layoutService;
    private readonly WindowService _windowService;

    [ObservableProperty]
    private ObservableCollection<Layout> _layouts = new();

    [ObservableProperty]
    private Layout? _selectedLayout;

    [ObservableProperty]
    private ObservableCollection<WindowInfo> _availableWindows = new();

    [ObservableProperty]
    private ObservableCollection<ZoneAssignment> _assignments = new();

    [ObservableProperty]
    private OverlayState _currentState = OverlayState.SelectingLayout;

    [ObservableProperty]
    private WindowInfo? _selectedWindow;

    [ObservableProperty]
    private LayoutZone? _hoveredZone;

    public bool IsSelectingLayout => CurrentState == OverlayState.SelectingLayout;

    public event EventHandler? CloseRequested;
    public event EventHandler? LayoutApplied;

    public OverlayViewModel(LayoutService layoutService, WindowService windowService)
    {
        _layoutService = layoutService;
        _windowService = windowService;
    }

    public async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            var layouts = await _layoutService.GetEnabledLayoutsAsync();
            Layouts = new ObservableCollection<Layout>(layouts);
            RefreshWindows();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void RefreshWindows()
    {
        var windows = _windowService.GetOpenWindows();
        AvailableWindows = new ObservableCollection<WindowInfo>(windows);
    }

    [RelayCommand]
    private void SelectLayout(Layout layout)
    {
        SelectedLayout = layout;
        Assignments.Clear();

        // Initialize assignments for each zone
        foreach (var zone in layout.Zones)
        {
            Assignments.Add(new ZoneAssignment { ZoneId = zone.Id });
        }

        CurrentState = OverlayState.AssigningWindows;
        OnPropertyChanged(nameof(IsSelectingLayout));
    }

    [RelayCommand]
    private void SelectWindow(WindowInfo window)
    {
        if (SelectedLayout == null)
            return;

        // Auto-assign to the first available zone (ordered by zone Order for left-to-right)
        var orderedZones = SelectedLayout.Zones.OrderBy(z => z.Order).ToList();
        var firstAvailableZone = orderedZones.FirstOrDefault(z =>
        {
            var assignment = Assignments.FirstOrDefault(a => a.ZoneId == z.Id);
            return assignment == null || assignment.WindowInfo == null;
        });

        if (firstAvailableZone != null)
        {
            var assignment = Assignments.FirstOrDefault(a => a.ZoneId == firstAvailableZone.Id);
            if (assignment != null)
            {
                assignment.WindowHandle = window.Handle;
                assignment.WindowInfo = window;
            }

            // Remove from available windows
            AvailableWindows.Remove(window);

            // Notify UI to refresh
            OnPropertyChanged(nameof(Assignments));
        }

        // Clear selection
        SelectedWindow = null;
    }

    [RelayCommand]
    private void ToggleZoneAssignment(LayoutZone zone)
    {
        var assignment = Assignments.FirstOrDefault(a => a.ZoneId == zone.Id);
        if (assignment?.WindowInfo != null)
        {
            // Zone has a window - clear it
            AvailableWindows.Add(assignment.WindowInfo);
            assignment.WindowHandle = IntPtr.Zero;
            assignment.WindowInfo = null;
            OnPropertyChanged(nameof(Assignments));
        }
        // If zone is empty, do nothing (user needs to select a window first)
    }

    [RelayCommand]
    private void ApplyLayout()
    {
        if (SelectedLayout == null)
            return;

        var assignmentsToApply = Assignments.Where(a => a.WindowHandle != IntPtr.Zero).ToList();
        _layoutService.ApplyLayout(SelectedLayout, assignmentsToApply);

        LayoutApplied?.Invoke(this, EventArgs.Empty);
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void QuickApplyLayout(Layout layout)
    {
        // Quick apply: takes first N windows and distributes them to zones
        var windows = AvailableWindows.Take(layout.Zones.Count).ToList();
        _layoutService.ApplyLayoutSequentially(layout, windows);

        LayoutApplied?.Invoke(this, EventArgs.Empty);
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel()
    {
        if (CurrentState == OverlayState.AssigningWindows)
        {
            // Go back to layout selection
            CurrentState = OverlayState.SelectingLayout;
            SelectedLayout = null;
            Assignments.Clear();
            RefreshWindows();
            OnPropertyChanged(nameof(IsSelectingLayout));
        }
        else
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    private void Close()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    public WindowInfo? GetAssignedWindow(string zoneId)
    {
        return Assignments.FirstOrDefault(a => a.ZoneId == zoneId)?.WindowInfo;
    }

    public Rect GetZoneScreenRect(LayoutZone zone)
    {
        var workArea = _windowService.GetPrimaryWorkArea();
        return new Rect(
            workArea.Left + zone.X * workArea.Width,
            workArea.Top + zone.Y * workArea.Height,
            zone.Width * workArea.Width,
            zone.Height * workArea.Height
        );
    }
}

public enum OverlayState
{
    SelectingLayout,
    AssigningWindows
}
