using SnapFlow.Models;
using Xunit;

namespace SnapFlow.Tests.Models;

public class LayoutZoneTests
{
    [Fact]
    public void Constructor_WithParameters_SetsProperties()
    {
        var zone = new LayoutZone(0.25, 0.5, 0.5, 0.5);

        Assert.Equal(0.25, zone.X);
        Assert.Equal(0.5, zone.Y);
        Assert.Equal(0.5, zone.Width);
        Assert.Equal(0.5, zone.Height);
    }

    [Fact]
    public void Constructor_Default_GeneratesId()
    {
        var zone = new LayoutZone();

        Assert.False(string.IsNullOrEmpty(zone.Id));
    }

    [Fact]
    public void Clone_CreatesDeepCopy()
    {
        var original = new LayoutZone(0.25, 0.5, 0.5, 0.5)
        {
            Name = "Test Zone",
            Order = 5
        };

        var clone = original.Clone();

        Assert.NotEqual(original.Id, clone.Id);
        Assert.Equal(original.Name, clone.Name);
        Assert.Equal(original.X, clone.X);
        Assert.Equal(original.Y, clone.Y);
        Assert.Equal(original.Width, clone.Width);
        Assert.Equal(original.Height, clone.Height);
        Assert.Equal(original.Order, clone.Order);
    }
}
