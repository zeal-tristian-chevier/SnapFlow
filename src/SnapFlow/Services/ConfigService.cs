using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using SnapFlow.Models;

namespace SnapFlow.Services;

/// <summary>
/// Service for reading and writing JSON configuration files.
/// </summary>
public class ConfigService
{
    private readonly string _configDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    private const string LayoutsFileName = "layouts.json";
    private const string KeybindingsFileName = "keybindings.json";
    private const string SettingsFileName = "settings.json";

    public ConfigService()
    {
        _configDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SnapFlow"
        );

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };

        EnsureConfigDirectoryExists();
    }

    public ConfigService(string configDirectory) : this()
    {
        _configDirectory = configDirectory;
        EnsureConfigDirectoryExists();
    }

    private void EnsureConfigDirectoryExists()
    {
        if (!Directory.Exists(_configDirectory))
        {
            Directory.CreateDirectory(_configDirectory);
        }
    }

    private string GetFilePath(string fileName) => Path.Combine(_configDirectory, fileName);

    #region Layouts

    public async Task<List<Layout>> LoadLayoutsAsync()
    {
        var filePath = GetFilePath(LayoutsFileName);

        if (!File.Exists(filePath))
        {
            var defaultLayouts = Layout.GetDefaultLayouts();
            await SaveLayoutsAsync(defaultLayouts);
            return defaultLayouts;
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            var layouts = JsonSerializer.Deserialize<List<Layout>>(json, _jsonOptions);
            return layouts ?? Layout.GetDefaultLayouts();
        }
        catch (Exception)
        {
            return Layout.GetDefaultLayouts();
        }
    }

    public async Task SaveLayoutsAsync(List<Layout> layouts)
    {
        var filePath = GetFilePath(LayoutsFileName);
        var json = JsonSerializer.Serialize(layouts, _jsonOptions);
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<Layout?> GetLayoutByIdAsync(string layoutId)
    {
        var layouts = await LoadLayoutsAsync();
        return layouts.FirstOrDefault(l => l.Id == layoutId);
    }

    public async Task AddLayoutAsync(Layout layout)
    {
        var layouts = await LoadLayoutsAsync();
        layout.CreatedAt = DateTime.UtcNow;
        layout.ModifiedAt = DateTime.UtcNow;
        layouts.Add(layout);
        await SaveLayoutsAsync(layouts);
    }

    public async Task UpdateLayoutAsync(Layout layout)
    {
        var layouts = await LoadLayoutsAsync();
        var index = layouts.FindIndex(l => l.Id == layout.Id);
        if (index >= 0)
        {
            layout.ModifiedAt = DateTime.UtcNow;
            layouts[index] = layout;
            await SaveLayoutsAsync(layouts);
        }
    }

    public async Task DeleteLayoutAsync(string layoutId)
    {
        var layouts = await LoadLayoutsAsync();
        layouts.RemoveAll(l => l.Id == layoutId && !l.IsBuiltIn);
        await SaveLayoutsAsync(layouts);
    }

    #endregion

    #region Keybindings

    public async Task<KeybindingsConfig> LoadKeybindingsAsync()
    {
        var filePath = GetFilePath(KeybindingsFileName);

        if (!File.Exists(filePath))
        {
            var defaultConfig = KeybindingsConfig.GetDefault();
            await SaveKeybindingsAsync(defaultConfig);
            return defaultConfig;
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            var config = JsonSerializer.Deserialize<KeybindingsConfig>(json, _jsonOptions);
            return config ?? KeybindingsConfig.GetDefault();
        }
        catch (Exception)
        {
            return KeybindingsConfig.GetDefault();
        }
    }

    public async Task SaveKeybindingsAsync(KeybindingsConfig config)
    {
        var filePath = GetFilePath(KeybindingsFileName);
        var json = JsonSerializer.Serialize(config, _jsonOptions);
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<HotkeyBinding?> GetBindingForLayoutAsync(string layoutId)
    {
        var config = await LoadKeybindingsAsync();
        return config.LayoutBindings.FirstOrDefault(b => b.LayoutId == layoutId);
    }

    public async Task SetLayoutBindingAsync(HotkeyBinding binding)
    {
        var config = await LoadKeybindingsAsync();

        // Remove any existing binding for this layout
        config.LayoutBindings.RemoveAll(b => b.LayoutId == binding.LayoutId);

        // Remove any conflicting bindings
        config.LayoutBindings.RemoveAll(b => b.ConflictsWith(binding));

        config.LayoutBindings.Add(binding);
        await SaveKeybindingsAsync(config);
    }

    public async Task RemoveLayoutBindingAsync(string layoutId)
    {
        var config = await LoadKeybindingsAsync();
        config.LayoutBindings.RemoveAll(b => b.LayoutId == layoutId);
        await SaveKeybindingsAsync(config);
    }

    #endregion

    #region Settings

    public async Task<AppConfig> LoadSettingsAsync()
    {
        var filePath = GetFilePath(SettingsFileName);

        if (!File.Exists(filePath))
        {
            var defaultSettings = new AppConfig();
            await SaveSettingsAsync(defaultSettings);
            return defaultSettings;
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            var settings = JsonSerializer.Deserialize<AppConfig>(json, _jsonOptions);
            return settings ?? new AppConfig();
        }
        catch (Exception)
        {
            return new AppConfig();
        }
    }

    public async Task SaveSettingsAsync(AppConfig settings)
    {
        var filePath = GetFilePath(SettingsFileName);
        var json = JsonSerializer.Serialize(settings, _jsonOptions);
        await File.WriteAllTextAsync(filePath, json);
    }

    #endregion

    #region Import/Export

    public Task<string> ExportLayoutsAsync(IEnumerable<Layout> layouts)
    {
        return Task.FromResult(JsonSerializer.Serialize(layouts, _jsonOptions));
    }

    public Task<List<Layout>> ImportLayoutsAsync(string json)
    {
        var imported = JsonSerializer.Deserialize<List<Layout>>(json, _jsonOptions);
        if (imported == null) return Task.FromResult(new List<Layout>());

        // Reset IDs to prevent conflicts
        foreach (var layout in imported)
        {
            layout.Id = Guid.NewGuid().ToString();
            layout.IsBuiltIn = false;
            layout.CreatedAt = DateTime.UtcNow;
            layout.ModifiedAt = DateTime.UtcNow;
            foreach (var zone in layout.Zones)
            {
                zone.Id = Guid.NewGuid().ToString();
            }
        }

        return Task.FromResult(imported);
    }

    #endregion
}

/// <summary>
/// Container for all keybinding configuration
/// </summary>
public class KeybindingsConfig
{
    public List<HotkeyBinding> LayoutBindings { get; set; } = new();
    public List<ActionHotkey> ActionHotkeys { get; set; } = new();

    public static KeybindingsConfig GetDefault()
    {
        return new KeybindingsConfig
        {
            LayoutBindings = new List<HotkeyBinding>(),
            ActionHotkeys = new List<ActionHotkey>
            {
                new()
                {
                    Action = HotkeyAction.ShowOverlay,
                    Key = System.Windows.Input.Key.L,
                    Modifiers = System.Windows.Input.ModifierKeys.Windows | System.Windows.Input.ModifierKeys.Shift
                },
                new()
                {
                    Action = HotkeyAction.ShowControls,
                    Key = System.Windows.Input.Key.K,
                    Modifiers = System.Windows.Input.ModifierKeys.Windows | System.Windows.Input.ModifierKeys.Shift
                },
                new()
                {
                    Action = HotkeyAction.Cancel,
                    Key = System.Windows.Input.Key.Escape,
                    Modifiers = System.Windows.Input.ModifierKeys.None
                }
            }
        };
    }
}
