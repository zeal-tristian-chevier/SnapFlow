namespace SnapFlow.Models;

/// <summary>
/// Represents a complete window layout configuration containing multiple zones.
/// </summary>
public class Layout
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<LayoutZone> Zones { get; set; } = new();
    public bool IsBuiltIn { get; set; }
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Creates a deep copy of this layout
    /// </summary>
    public Layout Clone()
    {
        return new Layout
        {
            Id = Guid.NewGuid().ToString(),
            Name = Name,
            Description = Description,
            Zones = Zones.Select(z => z.Clone()).ToList(),
            IsBuiltIn = false,
            IsEnabled = IsEnabled,
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Gets the number of zones in this layout
    /// </summary>
    public int ZoneCount => Zones.Count;

    /// <summary>
    /// Factory method to create a half-split layout (50/50 horizontal)
    /// </summary>
    public static Layout CreateHalfSplit()
    {
        return new Layout
        {
            Id = "builtin-half-split",
            Name = "Half Split",
            Description = "Two zones, 50/50 horizontal split",
            IsBuiltIn = true,
            Zones = new List<LayoutZone>
            {
                new(0, 0, 0.5, 1) { Name = "Left", Order = 0 },
                new(0.5, 0, 0.5, 1) { Name = "Right", Order = 1 }
            }
        };
    }

    /// <summary>
    /// Factory method to create a thirds layout (33/33/33 horizontal)
    /// </summary>
    public static Layout CreateThirdSplit()
    {
        return new Layout
        {
            Id = "builtin-third-split",
            Name = "Third Split",
            Description = "Three zones, 33/33/33 horizontal split",
            IsBuiltIn = true,
            Zones = new List<LayoutZone>
            {
                new(0, 0, 1.0/3, 1) { Name = "Left", Order = 0 },
                new(1.0/3, 0, 1.0/3, 1) { Name = "Center", Order = 1 },
                new(2.0/3, 0, 1.0/3, 1) { Name = "Right", Order = 2 }
            }
        };
    }

    /// <summary>
    /// Factory method to create a quarters layout (2x2 grid)
    /// </summary>
    public static Layout CreateQuarters()
    {
        return new Layout
        {
            Id = "builtin-quarters",
            Name = "Quarters",
            Description = "Four zones in a 2x2 grid",
            IsBuiltIn = true,
            Zones = new List<LayoutZone>
            {
                new(0, 0, 0.5, 0.5) { Name = "Top Left", Order = 0 },
                new(0.5, 0, 0.5, 0.5) { Name = "Top Right", Order = 1 },
                new(0, 0.5, 0.5, 0.5) { Name = "Bottom Left", Order = 2 },
                new(0.5, 0.5, 0.5, 0.5) { Name = "Bottom Right", Order = 3 }
            }
        };
    }

    /// <summary>
    /// Factory method to create a main + side layout (70/30 split)
    /// </summary>
    public static Layout CreateMainPlusSide()
    {
        return new Layout
        {
            Id = "builtin-main-side",
            Name = "Main + Side",
            Description = "70/30 split with main content on left",
            IsBuiltIn = true,
            Zones = new List<LayoutZone>
            {
                new(0, 0, 0.7, 1) { Name = "Main", Order = 0 },
                new(0.7, 0, 0.3, 1) { Name = "Side", Order = 1 }
            }
        };
    }

    /// <summary>
    /// Factory method to create a main + stack layout (large left, 2 stacked right)
    /// </summary>
    public static Layout CreateMainPlusStack()
    {
        return new Layout
        {
            Id = "builtin-main-stack",
            Name = "Main + Stack",
            Description = "Large main area with two stacked panels on right",
            IsBuiltIn = true,
            Zones = new List<LayoutZone>
            {
                new(0, 0, 0.6, 1) { Name = "Main", Order = 0 },
                new(0.6, 0, 0.4, 0.5) { Name = "Top Right", Order = 1 },
                new(0.6, 0.5, 0.4, 0.5) { Name = "Bottom Right", Order = 2 }
            }
        };
    }

    /// <summary>
    /// Factory method to create a 3x2 grid layout
    /// </summary>
    public static Layout CreateGrid6()
    {
        return new Layout
        {
            Id = "builtin-grid-6",
            Name = "Grid 6",
            Description = "Six zones in a 3x2 grid",
            IsBuiltIn = true,
            Zones = new List<LayoutZone>
            {
                new(0, 0, 1.0/3, 0.5) { Name = "Top Left", Order = 0 },
                new(1.0/3, 0, 1.0/3, 0.5) { Name = "Top Center", Order = 1 },
                new(2.0/3, 0, 1.0/3, 0.5) { Name = "Top Right", Order = 2 },
                new(0, 0.5, 1.0/3, 0.5) { Name = "Bottom Left", Order = 3 },
                new(1.0/3, 0.5, 1.0/3, 0.5) { Name = "Bottom Center", Order = 4 },
                new(2.0/3, 0.5, 1.0/3, 0.5) { Name = "Bottom Right", Order = 5 }
            }
        };
    }

    /// <summary>
    /// Gets all built-in default layouts
    /// </summary>
    public static List<Layout> GetDefaultLayouts()
    {
        return new List<Layout>
        {
            CreateHalfSplit(),
            CreateThirdSplit(),
            CreateQuarters(),
            CreateMainPlusSide(),
            CreateMainPlusStack(),
            CreateGrid6()
        };
    }
}
