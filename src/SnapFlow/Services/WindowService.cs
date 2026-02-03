using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using SnapFlow.Models;

namespace SnapFlow.Services;

/// <summary>
/// Service for window enumeration and positioning using Win32 APIs.
/// </summary>
public class WindowService
{
    #region Win32 Imports

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out bool pvAttribute, int cbAttribute);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    // Constants
    private const int GWL_STYLE = -16;
    private const int GWL_EXSTYLE = -20;
    private const uint WS_VISIBLE = 0x10000000;
    private const uint WS_MINIMIZE = 0x20000000;
    private const uint WS_CAPTION = 0x00C00000;
    private const uint WS_EX_TOOLWINDOW = 0x00000080;
    private const uint WS_EX_APPWINDOW = 0x00040000;
    private const uint WS_EX_NOACTIVATE = 0x08000000;

    private const int SW_RESTORE = 9;
    private const int SW_SHOW = 5;
    private const int SW_MINIMIZE = 6;
    private const int SW_MAXIMIZE = 3;

    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const uint SWP_FRAMECHANGED = 0x0020;

    private const int DWMWA_CLOAKED = 14;

    private const uint GW_OWNER = 4;

    #endregion

    private readonly IntPtr _shellWindow;

    public WindowService()
    {
        _shellWindow = GetShellWindow();
    }

    /// <summary>
    /// Gets a list of all visible, user-interactive windows.
    /// </summary>
    public List<WindowInfo> GetOpenWindows()
    {
        var windows = new List<WindowInfo>();

        EnumWindows((hWnd, lParam) =>
        {
            if (!IsWindowVisible(hWnd))
                return true;

            if (hWnd == _shellWindow)
                return true;

            // Skip windows without a title
            var titleLength = GetWindowTextLength(hWnd);
            if (titleLength == 0)
                return true;

            // Get window title
            var titleBuilder = new StringBuilder(titleLength + 1);
            GetWindowText(hWnd, titleBuilder, titleBuilder.Capacity);
            var title = titleBuilder.ToString();

            // Skip certain system windows
            if (string.IsNullOrWhiteSpace(title))
                return true;

            // Check window styles
            var style = GetWindowLong(hWnd, GWL_STYLE);
            var exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);

            // Skip tool windows that aren't also app windows
            if ((exStyle & WS_EX_TOOLWINDOW) != 0 && (exStyle & WS_EX_APPWINDOW) == 0)
                return true;

            // Skip windows without caption (usually invisible or system windows)
            if ((style & WS_CAPTION) == 0)
                return true;

            // Skip owned windows (child windows)
            if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero)
                return true;

            // Skip cloaked windows (virtual desktop, etc.)
            if (IsWindowCloaked(hWnd))
                return true;

            // Get process info
            GetWindowThreadProcessId(hWnd, out uint processId);
            string processName;
            try
            {
                var process = Process.GetProcessById((int)processId);
                processName = process.ProcessName;
            }
            catch
            {
                processName = "Unknown";
            }

            // Skip our own windows
            if (processName == "SnapFlow")
                return true;

            // Get window rect
            GetWindowRect(hWnd, out RECT rect);

            windows.Add(new WindowInfo
            {
                Handle = hWnd,
                Title = title,
                ProcessName = processName,
                ProcessId = (int)processId,
                Left = rect.Left,
                Top = rect.Top,
                Width = rect.Right - rect.Left,
                Height = rect.Bottom - rect.Top,
                IsMinimized = IsIconic(hWnd),
                IsMaximized = IsZoomed(hWnd)
            });

            return true;
        }, IntPtr.Zero);

        return windows.OrderBy(w => w.ProcessName).ThenBy(w => w.Title).ToList();
    }

    private bool IsWindowCloaked(IntPtr hWnd)
    {
        try
        {
            var result = DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out bool cloaked, Marshal.SizeOf<bool>());
            return result == 0 && cloaked;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Positions a window to fill a specific zone on screen.
    /// </summary>
    public void PositionWindow(IntPtr hWnd, LayoutZone zone, Rect workArea)
    {
        // Restore if minimized
        if (IsIconic(hWnd))
        {
            ShowWindow(hWnd, SW_RESTORE);
        }

        // If maximized, restore first
        if (IsZoomed(hWnd))
        {
            ShowWindow(hWnd, SW_RESTORE);
        }

        // Calculate absolute position from zone percentages
        var x = (int)(workArea.Left + zone.X * workArea.Width);
        var y = (int)(workArea.Top + zone.Y * workArea.Height);
        var width = (int)(zone.Width * workArea.Width);
        var height = (int)(zone.Height * workArea.Height);

        // Set window position and bring to front (IntPtr.Zero = HWND_TOP when SWP_NOZORDER is not set)
        SetWindowPos(
            hWnd,
            IntPtr.Zero,
            x, y, width, height,
            SWP_SHOWWINDOW | SWP_FRAMECHANGED
        );

        // Also call SetForegroundWindow to ensure it's activated
        SetForegroundWindow(hWnd);
    }

    /// <summary>
    /// Gets the work area of the primary monitor (excluding taskbar).
    /// </summary>
    public Rect GetPrimaryWorkArea()
    {
        return SystemParameters.WorkArea;
    }

    /// <summary>
    /// Gets the work area of all monitors.
    /// </summary>
    public List<Rect> GetAllMonitorWorkAreas()
    {
        var areas = new List<Rect>();

        // Primary monitor work area
        areas.Add(SystemParameters.WorkArea);

        // For multi-monitor, we'd need to use Screen class or additional P/Invoke
        // This is a simplified version that uses primary monitor only

        return areas;
    }

    /// <summary>
    /// Brings a window to the foreground.
    /// </summary>
    public void BringToFront(IntPtr hWnd)
    {
        if (IsIconic(hWnd))
        {
            ShowWindow(hWnd, SW_RESTORE);
        }

        SetForegroundWindow(hWnd);
    }

    /// <summary>
    /// Minimizes a window.
    /// </summary>
    public void MinimizeWindow(IntPtr hWnd)
    {
        ShowWindow(hWnd, SW_MINIMIZE);
    }

    /// <summary>
    /// Maximizes a window.
    /// </summary>
    public void MaximizeWindow(IntPtr hWnd)
    {
        ShowWindow(hWnd, SW_MAXIMIZE);
    }

    /// <summary>
    /// Restores a window from minimized/maximized state.
    /// </summary>
    public void RestoreWindow(IntPtr hWnd)
    {
        ShowWindow(hWnd, SW_RESTORE);
    }

    /// <summary>
    /// Gets the currently focused window.
    /// </summary>
    public IntPtr GetActiveWindow()
    {
        return GetForegroundWindow();
    }

    /// <summary>
    /// Gets information about a specific window handle.
    /// </summary>
    public WindowInfo? GetWindowInfo(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return null;

        var titleLength = GetWindowTextLength(hWnd);
        if (titleLength == 0)
            return null;

        var titleBuilder = new StringBuilder(titleLength + 1);
        GetWindowText(hWnd, titleBuilder, titleBuilder.Capacity);

        GetWindowThreadProcessId(hWnd, out uint processId);
        string processName;
        try
        {
            var process = Process.GetProcessById((int)processId);
            processName = process.ProcessName;
        }
        catch
        {
            processName = "Unknown";
        }

        GetWindowRect(hWnd, out RECT rect);

        return new WindowInfo
        {
            Handle = hWnd,
            Title = titleBuilder.ToString(),
            ProcessName = processName,
            ProcessId = (int)processId,
            Left = rect.Left,
            Top = rect.Top,
            Width = rect.Right - rect.Left,
            Height = rect.Bottom - rect.Top,
            IsMinimized = IsIconic(hWnd),
            IsMaximized = IsZoomed(hWnd)
        };
    }
}
