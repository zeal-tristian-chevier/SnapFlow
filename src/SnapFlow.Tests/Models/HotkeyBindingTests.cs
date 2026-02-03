using System.Windows.Input;
using SnapFlow.Models;
using Xunit;

namespace SnapFlow.Tests.Models;

public class HotkeyBindingTests
{
    [Fact]
    public void DisplayString_WithMultipleModifiers_FormatsCorrectly()
    {
        var binding = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Windows | ModifierKeys.Shift
        };

        var display = binding.DisplayString;

        Assert.Contains("Win", display);
        Assert.Contains("Shift", display);
        Assert.Contains("L", display);
    }

    [Fact]
    public void DisplayString_WithNoModifiers_ShowsKeyOnly()
    {
        var binding = new HotkeyBinding
        {
            Key = Key.F1,
            Modifiers = ModifierKeys.None
        };

        Assert.Equal("F1", binding.DisplayString);
    }

    [Fact]
    public void ConflictsWith_SameKeyAndModifiers_ReturnsTrue()
    {
        var binding1 = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Control | ModifierKeys.Shift
        };

        var binding2 = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Control | ModifierKeys.Shift
        };

        Assert.True(binding1.ConflictsWith(binding2));
    }

    [Fact]
    public void ConflictsWith_DifferentKey_ReturnsFalse()
    {
        var binding1 = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Control
        };

        var binding2 = new HotkeyBinding
        {
            Key = Key.K,
            Modifiers = ModifierKeys.Control
        };

        Assert.False(binding1.ConflictsWith(binding2));
    }

    [Fact]
    public void ConflictsWith_DifferentModifiers_ReturnsFalse()
    {
        var binding1 = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Control
        };

        var binding2 = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Alt
        };

        Assert.False(binding1.ConflictsWith(binding2));
    }

    [Fact]
    public void Matches_SameKeyAndModifiers_ReturnsTrue()
    {
        var binding = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Windows
        };

        Assert.True(binding.Matches(Key.L, ModifierKeys.Windows));
    }

    [Fact]
    public void Matches_DifferentKey_ReturnsFalse()
    {
        var binding = new HotkeyBinding
        {
            Key = Key.L,
            Modifiers = ModifierKeys.Windows
        };

        Assert.False(binding.Matches(Key.K, ModifierKeys.Windows));
    }
}
