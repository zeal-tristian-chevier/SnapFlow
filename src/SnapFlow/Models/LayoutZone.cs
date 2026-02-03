namespace SnapFlow.Models;

/// <summary>
/// Represents a single zone within a layout where a window can be placed.
/// Coordinates are expressed as percentages (0.0 to 1.0) of the screen dimensions.
/// </summary>
public class LayoutZone
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Left position as percentage of screen width (0.0 to 1.0)
    /// </summary>
    public double X { get; set; }

    /// <summary>
    /// Top position as percentage of screen height (0.0 to 1.0)
    /// </summary>
    public double Y { get; set; }

    /// <summary>
    /// Width as percentage of screen width (0.0 to 1.0)
    /// </summary>
    public double Width { get; set; }

    /// <summary>
    /// Height as percentage of screen height (0.0 to 1.0)
    /// </summary>
    public double Height { get; set; }

    /// <summary>
    /// Display order for keyboard navigation
    /// </summary>
    public int Order { get; set; }

    public LayoutZone() { }

    public LayoutZone(double x, double y, double width, double height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Creates a deep copy of this zone
    /// </summary>
    public LayoutZone Clone()
    {
        return new LayoutZone
        {
            Id = Guid.NewGuid().ToString(),
            Name = Name,
            X = X,
            Y = Y,
            Width = Width,
            Height = Height,
            Order = Order
        };
    }
}
