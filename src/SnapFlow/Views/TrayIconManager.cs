using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Resources;
using Hardcodet.Wpf.TaskbarNotification;

namespace SnapFlow.Views;

/// <summary>
/// Manages the system tray icon and context menu.
/// </summary>
public class TrayIconManager : IDisposable
{
    private TaskbarIcon? _trayIcon;
    private bool _disposed;

    public event EventHandler? ShowOverlayRequested;
    public event EventHandler? ShowControlsRequested;
    public event EventHandler? ShowLayoutEditorRequested;
    public event EventHandler? ExitRequested;

    public void Initialize()
    {
        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "SnapFlow - Window Layout Manager",
            Icon = CreateDefaultIcon(),
            ContextMenu = CreateContextMenu()
        };

        _trayIcon.TrayMouseDoubleClick += (s, e) => ShowOverlayRequested?.Invoke(this, EventArgs.Empty);
    }

    private System.Windows.Controls.ContextMenu CreateContextMenu()
    {
        var menu = new System.Windows.Controls.ContextMenu();

        var showOverlayItem = new System.Windows.Controls.MenuItem { Header = "Select Layout" };
        showOverlayItem.Click += (s, e) => ShowOverlayRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(showOverlayItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var controlsItem = new System.Windows.Controls.MenuItem { Header = "Controls" };
        controlsItem.Click += (s, e) => ShowControlsRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(controlsItem);

        var editorItem = new System.Windows.Controls.MenuItem { Header = "Layout Editor" };
        editorItem.Click += (s, e) => ShowLayoutEditorRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(editorItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var exitItem = new System.Windows.Controls.MenuItem { Header = "Exit" };
        exitItem.Click += (s, e) => ExitRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(exitItem);

        return menu;
    }

    private Icon CreateDefaultIcon()
    {
        // Try to load from embedded resource first
        try
        {
            var uri = new Uri("pack://application:,,,/Assets/icon.ico", UriKind.Absolute);
            StreamResourceInfo resourceInfo = Application.GetResourceStream(uri);
            if (resourceInfo != null)
            {
                return new Icon(resourceInfo.Stream);
            }
        }
        catch
        {
            // Fall through to programmatic creation
        }

        // Create icon programmatically as fallback
        var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Background rounded rectangle
            using (var bgBrush = new SolidBrush(Color.FromArgb(0, 122, 204)))
            {
                FillRoundedRectangle(g, bgBrush, 0, 0, 31, 31, 6);
            }

            // Draw grid pattern representing window zones
            using (var zoneBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            {
                // Top-left zone
                FillRoundedRectangle(g, zoneBrush, 4, 4, 11, 11, 2);
                // Top-right zone
                FillRoundedRectangle(g, zoneBrush, 17, 4, 11, 11, 2);
                // Bottom zone (full width)
                FillRoundedRectangle(g, zoneBrush, 4, 17, 24, 11, 2);
            }
        }

        var handle = bitmap.GetHicon();
        return Icon.FromHandle(handle);
    }

    private static void FillRoundedRectangle(Graphics g, Brush brush, int x, int y, int width, int height, int radius)
    {
        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
        {
            path.AddArc(x, y, radius * 2, radius * 2, 180, 90);
            path.AddArc(x + width - radius * 2, y, radius * 2, radius * 2, 270, 90);
            path.AddArc(x + width - radius * 2, y + height - radius * 2, radius * 2, radius * 2, 0, 90);
            path.AddArc(x, y + height - radius * 2, radius * 2, radius * 2, 90, 90);
            path.CloseFigure();
            g.FillPath(brush, path);
        }
    }

    public void ShowBalloonTip(string title, string message, BalloonIcon icon = BalloonIcon.Info)
    {
        _trayIcon?.ShowBalloonTip(title, message, icon);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _trayIcon?.Dispose();
        _disposed = true;
    }
}
