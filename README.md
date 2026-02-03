# SnapFlow

<p align="center">
  <img src="docs/images/logo.png" alt="SnapFlow Logo" width="128" height="128">
</p>

<p align="center">
  <strong>A powerful, customizable window snap layout tool for Windows</strong>
</p>

<p align="center">
  Organize your desktop with custom layouts, global hotkeys, and intuitive controls.
</p>

---

## Features

- **Custom Layouts** - Create your own window arrangements with a visual drag-and-drop editor
- **Built-in Presets** - 6 ready-to-use layouts for common workflows
- **Global Hotkeys** - Activate layouts instantly from anywhere with customizable shortcuts
- **Smart Window Assignment** - Click windows to auto-assign them to zones in order
- **Grid Snapping** - Precise zone placement with configurable grid alignment
- **System Tray Integration** - Runs quietly in the background, always accessible
- **Persistent Configuration** - Your layouts and settings are saved automatically

---

## Installation

### Prerequisites
- Windows 10/11
- [.NET 8 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)

### Build from Source

```bash
git clone https://github.com/yourusername/SnapFlow.git
cd SnapFlow
dotnet build --configuration Release
dotnet run --project src/SnapFlow/SnapFlow.csproj
```

### Run the Application

```bash
cd SnapFlow
dotnet run --project src/SnapFlow/SnapFlow.csproj
```

---

## Quick Start

1. **Launch SnapFlow** - The app starts minimized to the system tray
2. **Press `Win + Shift + L`** - Opens the layout selection overlay
3. **Click a layout** - Switches to window assignment mode
4. **Click windows from the list** - Each window auto-assigns to the next available zone
5. **Click "Apply Layout"** - Arranges your windows and closes the overlay

---

## Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| `Win + Shift + L` | Open layout selection overlay |
| `Win + Shift + K` | Open controls/settings window |
| `Escape` | Cancel current operation / Close overlay |
| `Delete` | Delete selected zone (in Layout Editor) |

*All hotkeys can be customized in the Controls window.*

---

## Using the Layout Overlay

The overlay is your main interface for applying layouts to windows.

### Layout Selection Mode

1. Press `Win + Shift + L` to open the overlay
2. You'll see all available layouts as visual tiles
3. Each tile shows:
   - Layout name
   - Number of zones
   - Visual preview of zone arrangement
4. **Click a layout** to select it and enter assignment mode
5. **Press Escape** or click outside to close

### Window Assignment Mode

After selecting a layout:

1. **Available Windows** panel shows all open windows
2. **Click a window** from the list to auto-assign it to the first empty zone (left-to-right, top-to-bottom)
3. **Click an assigned zone** to clear it (window returns to the list)
4. **Click "Apply Layout"** to arrange windows and close
5. **Click "Back"** to return to layout selection

**Tips:**
- Windows are assigned in zone order (typically left-to-right)
- You don't need to assign all zones - empty zones are skipped
- The overlay shows which window is assigned to each zone

---

## Controls Window

Access via `Win + Shift + K` or right-click tray icon → "Controls"

### Layouts Tab

Manage all your layouts:

| Control | Description |
|---------|-------------|
| **Enable checkbox** | Toggle whether layout appears in overlay |
| **Apply** | Immediately apply this layout to current windows |
| **Hotkey** | Assign a direct hotkey to this layout |
| **Edit** | Open in Layout Editor (custom layouts only) |
| **X** | Delete layout (custom layouts only) |
| **+ New Layout** | Open Layout Editor to create new layout |
| **Import** | Import layouts from clipboard (JSON) |
| **Export** | Copy all custom layouts to clipboard (JSON) |

### Settings Tab

| Setting | Description |
|---------|-------------|
| **Start with Windows** | Launch SnapFlow when Windows starts |
| **Minimize to tray on close** | Hide to tray instead of exiting |
| **Show overlay animations** | Enable/disable transition effects |
| **Show notifications** | Show balloon tips for actions |
| **Overlay Opacity** | Adjust overlay background darkness (50-100%) |
| **Grid Size** | Set Layout Editor grid resolution (4x4 to 24x24) |

### Assigning Hotkeys

1. Click **"Hotkey"** next to any layout
2. A capture dialog appears
3. **Press your desired key combination** (e.g., `Ctrl + Alt + 1`)
4. Click **"Save"** to confirm or **"Clear"** to remove existing hotkey
5. The hotkey now directly applies that layout from anywhere

---

## Layout Editor

Create and edit custom layouts with the visual editor.

Access via:
- Controls window → "+ New Layout"
- Controls window → "Edit" on a custom layout
- Right-click tray icon → "Layout Editor"

### Creating Zones

1. **Click and drag** on the canvas to draw a zone
2. Zones automatically **snap to the grid** for alignment
3. Release to create the zone
4. Repeat to add more zones

### Managing Zones

| Action | How |
|--------|-----|
| **Select zone** | Click on it in the canvas or list |
| **Rename zone** | Select it, edit name in left panel |
| **Delete zone** | Select it, press `Delete` or click X button |
| **Clear all** | Click "Clear All" button |

### Grid Settings

- **Grid Size slider** - Adjust snapping precision (4-24 divisions)
- **Show Grid checkbox** - Toggle grid visibility
- Smaller grid = more precise placement
- Larger grid = easier alignment

### Saving Your Layout

1. **Enter a name** (required)
2. Optionally add a description
3. Click **"Save Layout"**
4. Your layout appears in the overlay and controls

**Validation:**
- Layout must have at least one zone
- Zones must be at least 5% of screen size
- Zones cannot extend outside screen boundaries

---

## Built-in Layouts

SnapFlow includes 6 preset layouts:

| Layout | Zones | Description |
|--------|-------|-------------|
| **Half Split** | 2 | 50/50 vertical split |
| **Third Split** | 3 | Three equal columns |
| **Quarters** | 4 | 2x2 grid |
| **Main + Side** | 2 | 70/30 split (large left, small right) |
| **Main + Stack** | 3 | 60% left, two stacked panels right |
| **Grid 6** | 6 | 3x2 grid |

*Built-in layouts cannot be edited or deleted, but can be disabled.*

---

## System Tray

SnapFlow runs in the system tray for quick access.

### Tray Icon Menu

Right-click the tray icon:

| Option | Action |
|--------|--------|
| **Select Layout** | Open layout overlay |
| **Controls** | Open controls/settings window |
| **Layout Editor** | Open layout editor |
| **Exit** | Close SnapFlow completely |

**Double-click** the tray icon to open the layout overlay.

---

## Configuration Files

Settings are stored in `%APPDATA%\SnapFlow\`:

| File | Contents |
|------|----------|
| `layouts.json` | All layout definitions (built-in + custom) |
| `keybindings.json` | Hotkey assignments |
| `settings.json` | Application preferences |

### Backup Your Settings

Copy the entire `%APPDATA%\SnapFlow\` folder to back up your configuration.

### Import/Export Layouts

**Export:**
1. Open Controls → Layouts tab
2. Click "Export"
3. Layouts are copied to clipboard as JSON
4. Paste into a file to save

**Import:**
1. Copy layout JSON to clipboard
2. Open Controls → Layouts tab
3. Click "Import"
4. Layouts are added to your collection

---

## Troubleshooting

### Hotkeys not working

- Ensure SnapFlow is running (check system tray)
- Check for conflicts with other applications
- Try a different key combination
- Restart SnapFlow

### Windows not positioning correctly

- Some applications resist being resized (e.g., some games)
- Try restoring the window from maximized state first
- Check if the application has minimum size restrictions

### Layout Editor zones not drawing

- Click and drag on the dark canvas area
- Ensure you're not clicking on existing zones
- Try increasing grid size for larger minimum zone size

### Overlay not appearing

- Press `Win + Shift + L` again to toggle
- Check if another fullscreen app is blocking it
- Try clicking the tray icon

---

## Development

### Project Structure

```
SnapFlow/
├── src/
│   ├── SnapFlow/                    # Main WPF Application
│   │   ├── App.xaml(.cs)           # Application entry point
│   │   ├── Models/                  # Data models
│   │   │   ├── Layout.cs           # Layout definition
│   │   │   ├── LayoutZone.cs       # Zone within a layout
│   │   │   ├── HotkeyBinding.cs    # Hotkey configuration
│   │   │   ├── AppConfig.cs        # App settings
│   │   │   └── WindowInfo.cs       # Window information
│   │   ├── Services/                # Business logic
│   │   │   ├── ConfigService.cs    # JSON persistence
│   │   │   ├── WindowService.cs    # Win32 window management
│   │   │   ├── HotkeyService.cs    # Global hotkey registration
│   │   │   └── LayoutService.cs    # Layout application
│   │   ├── Views/                   # WPF windows
│   │   │   ├── OverlayWindow.xaml  # Layout selection overlay
│   │   │   ├── LayoutEditorWindow.xaml  # Custom layout creator
│   │   │   ├── ControlsWindow.xaml # Settings/hotkey menu
│   │   │   └── TrayIconManager.cs  # System tray integration
│   │   ├── ViewModels/              # MVVM view models
│   │   └── Converters/              # Value converters
│   └── SnapFlow.Tests/              # Unit tests
├── config/                          # Default configuration files
├── docs/                            # Documentation
└── .github/workflows/               # CI/CD
```

### Building

```bash
dotnet restore
dotnet build
dotnet test
```

### Technologies

- **.NET 8** - Runtime
- **WPF** - UI Framework
- **CommunityToolkit.Mvvm** - MVVM helpers
- **Hardcodet.NotifyIcon.Wpf** - System tray
- **Win32 APIs** - Window management & hotkeys

---

## Contributing

Contributions are welcome! Please:

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Run tests: `dotnet test`
5. Submit a pull request

---

## License

MIT License - see [LICENSE](LICENSE) file for details.

---

## Acknowledgments

- Inspired by Windows PowerToys FancyZones
- Built with [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)
- System tray via [Hardcodet.NotifyIcon.Wpf](https://github.com/hardcodet/wpf-notifyicon)

---

<p align="center">
  Made with ❤️ for productive Windows users
</p>
