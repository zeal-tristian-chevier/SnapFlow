using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SnapFlow.Models;
using SnapFlow.Services;

namespace SnapFlow.ViewModels;

/// <summary>
/// ViewModel for the layout editor window.
/// </summary>
public partial class LayoutEditorViewModel : ViewModelBase
{
    private readonly LayoutService _layoutService;
    private readonly ConfigService _configService;

    [ObservableProperty]
    private string _layoutName = string.Empty;

    [ObservableProperty]
    private string _layoutDescription = string.Empty;

    [ObservableProperty]
    private ObservableCollection<EditableZone> _zones = new();

    [ObservableProperty]
    private EditableZone? _selectedZone;

    [ObservableProperty]
    private int _gridSize = 12;

    [ObservableProperty]
    private bool _isEditMode;

    [ObservableProperty]
    private string? _editingLayoutId;

    [ObservableProperty]
    private string? _validationError;

    [ObservableProperty]
    private bool _showGrid = true;

    public event EventHandler? SaveCompleted;
    public event EventHandler? CloseRequested;

    public LayoutEditorViewModel(LayoutService layoutService, ConfigService configService)
    {
        _layoutService = layoutService;
        _configService = configService;
    }

    public async Task LoadSettingsAsync()
    {
        var settings = await _configService.LoadSettingsAsync();
        GridSize = settings.LayoutEditorGridSize;
    }

    public void LoadLayout(Layout layout)
    {
        IsEditMode = true;
        EditingLayoutId = layout.Id;
        LayoutName = layout.Name;
        LayoutDescription = layout.Description;

        Zones.Clear();
        int order = 0;
        foreach (var zone in layout.Zones)
        {
            Zones.Add(new EditableZone
            {
                Id = zone.Id,
                Name = zone.Name,
                X = zone.X,
                Y = zone.Y,
                Width = zone.Width,
                Height = zone.Height,
                Order = order++
            });
        }
    }

    public void NewLayout()
    {
        IsEditMode = false;
        EditingLayoutId = null;
        LayoutName = string.Empty;
        LayoutDescription = string.Empty;
        Zones.Clear();
        SelectedZone = null;
    }

    [RelayCommand]
    private void AddZone(Rect bounds)
    {
        // Convert pixel bounds to percentage (0-1 range)
        var zone = new EditableZone
        {
            Id = Guid.NewGuid().ToString(),
            Name = $"Zone {Zones.Count + 1}",
            X = bounds.X,
            Y = bounds.Y,
            Width = bounds.Width,
            Height = bounds.Height,
            Order = Zones.Count
        };

        Zones.Add(zone);
        SelectedZone = zone;
        ValidateLayout();
    }

    [RelayCommand]
    private void UpdateZone(EditableZone zone)
    {
        ValidateLayout();
    }

    [RelayCommand]
    private void DeleteZone(EditableZone? zone)
    {
        zone ??= SelectedZone;
        if (zone == null) return;

        Zones.Remove(zone);
        SelectedZone = Zones.LastOrDefault();

        // Reorder remaining zones
        for (int i = 0; i < Zones.Count; i++)
        {
            Zones[i].Order = i;
        }

        ValidateLayout();
    }

    [RelayCommand]
    private void SelectZone(EditableZone zone)
    {
        SelectedZone = zone;
    }

    [RelayCommand]
    private void ClearAllZones()
    {
        Zones.Clear();
        SelectedZone = null;
        ValidationError = null;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!ValidateLayout())
            return;

        var layout = new Layout
        {
            Id = IsEditMode && !string.IsNullOrEmpty(EditingLayoutId) ? EditingLayoutId : Guid.NewGuid().ToString(),
            Name = LayoutName.Trim(),
            Description = LayoutDescription.Trim(),
            IsBuiltIn = false,
            IsEnabled = true,
            Zones = Zones.Select(z => new LayoutZone
            {
                Id = z.Id,
                Name = z.Name,
                X = z.X,
                Y = z.Y,
                Width = z.Width,
                Height = z.Height,
                Order = z.Order
            }).ToList()
        };

        if (IsEditMode)
        {
            await _layoutService.UpdateLayoutAsync(layout);
        }
        else
        {
            await _configService.AddLayoutAsync(layout);
        }

        SaveCompleted?.Invoke(this, EventArgs.Empty);
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private bool ValidateLayout()
    {
        ValidationError = null;

        if (string.IsNullOrWhiteSpace(LayoutName))
        {
            ValidationError = "Layout name is required.";
            return false;
        }

        if (Zones.Count == 0)
        {
            ValidationError = "At least one zone is required.";
            return false;
        }

        foreach (var zone in Zones)
        {
            if (zone.Width < 0.05 || zone.Height < 0.05)
            {
                ValidationError = $"Zone '{zone.Name}' is too small (minimum 5% of screen).";
                return false;
            }

            if (zone.X < 0 || zone.Y < 0 || zone.X + zone.Width > 1.01 || zone.Y + zone.Height > 1.01)
            {
                ValidationError = $"Zone '{zone.Name}' extends outside screen boundaries.";
                return false;
            }
        }

        return true;
    }

    public Point SnapToGrid(Point point, Size canvasSize)
    {
        var cellWidth = canvasSize.Width / GridSize;
        var cellHeight = canvasSize.Height / GridSize;

        var snappedX = Math.Round(point.X / cellWidth) * cellWidth;
        var snappedY = Math.Round(point.Y / cellHeight) * cellHeight;

        return new Point(
            Math.Max(0, Math.Min(canvasSize.Width, snappedX)),
            Math.Max(0, Math.Min(canvasSize.Height, snappedY))
        );
    }

    public Rect SnapRectToGrid(Rect rect, Size canvasSize)
    {
        var topLeft = SnapToGrid(rect.TopLeft, canvasSize);
        var bottomRight = SnapToGrid(rect.BottomRight, canvasSize);

        return new Rect(topLeft, bottomRight);
    }
}

/// <summary>
/// Editable zone representation for the editor.
/// </summary>
public partial class EditableZone : ObservableObject
{
    [ObservableProperty]
    private string _id = Guid.NewGuid().ToString();

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    [ObservableProperty]
    private double _width;

    [ObservableProperty]
    private double _height;

    [ObservableProperty]
    private int _order;

    [ObservableProperty]
    private bool _isSelected;
}
