using SelectionExplainer.Services;
using Xunit;

namespace SelectionExplainer.Tests;

public sealed class HotkeyDefinitionTests
{
    [Fact]
    public void Parse_ReadsCtrlAltQ()
    {
        var hotkey = HotkeyDefinition.Parse("Ctrl+Alt+Q");
        Assert.Equal("Ctrl+Alt+Q", hotkey.Text);
        Assert.Equal((uint)0x51, hotkey.VirtualKey);
        Assert.Equal((uint)0x4003, hotkey.Modifiers);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Q")]
    public void Parse_RejectsIncompleteOrModifierLessGestures(string value)
    {
        Assert.Throws<FormatException>(() => HotkeyDefinition.Parse(value));
    }
}
