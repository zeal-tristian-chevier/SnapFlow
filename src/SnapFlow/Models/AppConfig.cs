namespace SnapFlow.Models;

/// <summary>
/// Application-wide settings and configuration.
/// </summary>
public class AppConfig
{
    /// <summary>
    /// Whether the application should start with Windows
    /// </summary>
    public bool StartWithWindows { get; set; }

    /// <summary>
    /// Whether to show the overlay animation
    /// </summary>
    public bool ShowOverlayAnimation { get; set; } = true;

    /// <summary>
    /// Overlay opacity (0.0 to 1.0)
    /// </summary>
    public double OverlayOpacity { get; set; } = 0.85;

    /// <summary>
    /// Whether to show window previews in the picker
    /// </summary>
    public bool ShowWindowPreviews { get; set; } = true;

    /// <summary>
    /// Theme setting
    /// </summary>
    public AppTheme Theme { get; set; } = AppTheme.System;

    /// <summary>
    /// Whether to minimize to tray on close
    /// </summary>
    public bool MinimizeToTray { get; set; } = true;

    /// <summary>
    /// Whether to show notifications
    /// </summary>
    public bool ShowNotifications { get; set; } = true;

    /// <summary>
    /// Last selected monitor index for multi-monitor setups
    /// </summary>
    public int LastMonitorIndex { get; set; }

    /// <summary>
    /// Grid size for the layout editor (NxN)
    /// </summary>
    public int LayoutEditorGridSize { get; set; } = 12;
}

public enum AppTheme
{
    Light,
    Dark,
    System
}
