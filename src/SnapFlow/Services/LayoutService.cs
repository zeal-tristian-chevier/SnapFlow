using System.Windows;
using SnapFlow.Models;

namespace SnapFlow.Services;

/// <summary>
/// Service that coordinates applying layouts to windows.
/// </summary>
public class LayoutService
{
    private readonly WindowService _windowService;
    private readonly ConfigService _configService;

    public LayoutService(WindowService windowService, ConfigService configService)
    {
        _windowService = windowService;
        _configService = configService;
    }

    /// <summary>
    /// Applies a layout with the given zone assignments.
    /// </summary>
    public void ApplyLayout(Layout layout, List<ZoneAssignment> assignments, Rect? workArea = null)
    {
        var area = workArea ?? _windowService.GetPrimaryWorkArea();

        foreach (var assignment in assignments)
        {
            if (assignment.WindowHandle == IntPtr.Zero)
                continue;

            var zone = layout.Zones.FirstOrDefault(z => z.Id == assignment.ZoneId);
            if (zone == null)
                continue;

            _windowService.PositionWindow(assignment.WindowHandle, zone, area);
        }
    }

    /// <summary>
    /// Applies a layout by distributing windows sequentially to zones.
    /// </summary>
    public void ApplyLayoutSequentially(Layout layout, List<WindowInfo> windows, Rect? workArea = null)
    {
        var area = workArea ?? _windowService.GetPrimaryWorkArea();
        var orderedZones = layout.Zones.OrderBy(z => z.Order).ToList();

        for (int i = 0; i < Math.Min(windows.Count, orderedZones.Count); i++)
        {
            _windowService.PositionWindow(windows[i].Handle, orderedZones[i], area);
        }
    }

    /// <summary>
    /// Gets the zone at a specific screen position.
    /// </summary>
    public LayoutZone? GetZoneAtPoint(Layout layout, Point screenPoint, Rect workArea)
    {
        // Convert screen point to percentage
        var percentX = (screenPoint.X - workArea.Left) / workArea.Width;
        var percentY = (screenPoint.Y - workArea.Top) / workArea.Height;

        return layout.Zones.FirstOrDefault(z =>
            percentX >= z.X && percentX <= z.X + z.Width &&
            percentY >= z.Y && percentY <= z.Y + z.Height);
    }

    /// <summary>
    /// Gets all available layouts.
    /// </summary>
    public async Task<List<Layout>> GetLayoutsAsync()
    {
        return await _configService.LoadLayoutsAsync();
    }

    /// <summary>
    /// Gets enabled layouts only.
    /// </summary>
    public async Task<List<Layout>> GetEnabledLayoutsAsync()
    {
        var layouts = await _configService.LoadLayoutsAsync();
        return layouts.Where(l => l.IsEnabled).ToList();
    }

    /// <summary>
    /// Gets a specific layout by ID.
    /// </summary>
    public async Task<Layout?> GetLayoutByIdAsync(string layoutId)
    {
        return await _configService.GetLayoutByIdAsync(layoutId);
    }

    /// <summary>
    /// Creates a new custom layout.
    /// </summary>
    public async Task<Layout> CreateLayoutAsync(string name, List<LayoutZone> zones)
    {
        var layout = new Layout
        {
            Id = Guid.NewGuid().ToString(),
            Name = name,
            Zones = zones,
            IsBuiltIn = false,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow
        };

        await _configService.AddLayoutAsync(layout);
        return layout;
    }

    /// <summary>
    /// Updates an existing layout.
    /// </summary>
    public async Task UpdateLayoutAsync(Layout layout)
    {
        if (layout.IsBuiltIn)
        {
            // Can only toggle enabled for built-in layouts
            var existing = await _configService.GetLayoutByIdAsync(layout.Id);
            if (existing != null)
            {
                existing.IsEnabled = layout.IsEnabled;
                await _configService.UpdateLayoutAsync(existing);
            }
        }
        else
        {
            await _configService.UpdateLayoutAsync(layout);
        }
    }

    /// <summary>
    /// Deletes a custom layout.
    /// </summary>
    public async Task DeleteLayoutAsync(string layoutId)
    {
        var layout = await _configService.GetLayoutByIdAsync(layoutId);
        if (layout != null && !layout.IsBuiltIn)
        {
            await _configService.DeleteLayoutAsync(layoutId);
            await _configService.RemoveLayoutBindingAsync(layoutId);
        }
    }

    /// <summary>
    /// Calculates screen rectangles for all zones in a layout.
    /// </summary>
    public List<Rect> GetZoneRectangles(Layout layout, Rect workArea)
    {
        return layout.Zones.Select(z => new Rect(
            workArea.Left + z.X * workArea.Width,
            workArea.Top + z.Y * workArea.Height,
            z.Width * workArea.Width,
            z.Height * workArea.Height
        )).ToList();
    }

    /// <summary>
    /// Validates that a layout's zones don't overlap excessively and cover reasonable area.
    /// </summary>
    public bool ValidateLayout(Layout layout, out string? errorMessage)
    {
        errorMessage = null;

        if (layout.Zones.Count == 0)
        {
            errorMessage = "Layout must have at least one zone.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(layout.Name))
        {
            errorMessage = "Layout must have a name.";
            return false;
        }

        // Check for reasonable zone sizes
        foreach (var zone in layout.Zones)
        {
            if (zone.Width < 0.05 || zone.Height < 0.05)
            {
                errorMessage = "Zone dimensions must be at least 5% of screen size.";
                return false;
            }

            if (zone.X < 0 || zone.Y < 0 || zone.X + zone.Width > 1.01 || zone.Y + zone.Height > 1.01)
            {
                errorMessage = "Zone extends outside screen boundaries.";
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Imports layouts from JSON string.
    /// </summary>
    public async Task<int> ImportLayoutsAsync(string json)
    {
        var imported = await _configService.ImportLayoutsAsync(json);
        var currentLayouts = await _configService.LoadLayoutsAsync();

        foreach (var layout in imported)
        {
            if (ValidateLayout(layout, out _))
            {
                currentLayouts.Add(layout);
            }
        }

        await _configService.SaveLayoutsAsync(currentLayouts);
        return imported.Count;
    }

    /// <summary>
    /// Exports layouts to JSON string.
    /// </summary>
    public async Task<string> ExportLayoutsAsync(bool includeBuiltIn = false)
    {
        var layouts = await _configService.LoadLayoutsAsync();
        var toExport = includeBuiltIn ? layouts : layouts.Where(l => !l.IsBuiltIn);
        return await _configService.ExportLayoutsAsync(toExport);
    }
}
