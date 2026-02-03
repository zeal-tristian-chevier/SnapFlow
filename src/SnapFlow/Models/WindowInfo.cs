namespace SnapFlow.Models;

/// <summary>
/// Represents information about an open window.
/// </summary>
public class WindowInfo
{
    public IntPtr Handle { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public int ProcessId { get; set; }
    public string? IconPath { get; set; }
    public int Left { get; set; }
    public int Top { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool IsMinimized { get; set; }
    public bool IsMaximized { get; set; }

    public override string ToString() => $"{ProcessName}: {Title}";
}

/// <summary>
/// Represents a window assignment to a zone within a layout.
/// </summary>
public class ZoneAssignment
{
    public string ZoneId { get; set; } = string.Empty;
    public IntPtr WindowHandle { get; set; }
    public WindowInfo? WindowInfo { get; set; }
}
