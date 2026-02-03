using SnapFlow.Models;
using Xunit;

namespace SnapFlow.Tests.Models;

public class LayoutTests
{
    [Fact]
    public void GetDefaultLayouts_ReturnsExpectedCount()
    {
        var layouts = Layout.GetDefaultLayouts();

        Assert.Equal(6, layouts.Count);
    }

    [Fact]
    public void GetDefaultLayouts_AllHaveZones()
    {
        var layouts = Layout.GetDefaultLayouts();

        foreach (var layout in layouts)
        {
            Assert.NotEmpty(layout.Zones);
        }
    }

    [Fact]
    public void CreateHalfSplit_HasTwoZones()
    {
        var layout = Layout.CreateHalfSplit();

        Assert.Equal(2, layout.Zones.Count);
        Assert.Equal("Half Split", layout.Name);
        Assert.True(layout.IsBuiltIn);
    }

    [Fact]
    public void CreateHalfSplit_ZonesCoverFullScreen()
    {
        var layout = Layout.CreateHalfSplit();

        // Combined width should equal 1 (100%)
        var totalWidth = layout.Zones.Sum(z => z.Width);
        Assert.Equal(1.0, totalWidth, 2);
    }

    [Fact]
    public void CreateQuarters_HasFourZones()
    {
        var layout = Layout.CreateQuarters();

        Assert.Equal(4, layout.Zones.Count);
        Assert.Equal("Quarters", layout.Name);
    }

    [Fact]
    public void Clone_CreatesDeepCopy()
    {
        var original = Layout.CreateHalfSplit();
        var clone = original.Clone();

        Assert.NotEqual(original.Id, clone.Id);
        Assert.Equal(original.Name, clone.Name);
        Assert.Equal(original.Zones.Count, clone.Zones.Count);
        Assert.False(clone.IsBuiltIn);
    }

    [Fact]
    public void Clone_ZonesHaveNewIds()
    {
        var original = Layout.CreateHalfSplit();
        var clone = original.Clone();

        for (int i = 0; i < original.Zones.Count; i++)
        {
            Assert.NotEqual(original.Zones[i].Id, clone.Zones[i].Id);
        }
    }

    [Fact]
    public void ZoneCount_ReturnsCorrectCount()
    {
        var layout = Layout.CreateGrid6();

        Assert.Equal(6, layout.ZoneCount);
    }
}
