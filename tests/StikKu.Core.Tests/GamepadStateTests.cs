namespace StikKu.Core.Tests;

public class GamepadStateTests
{
    [Fact]
    public void IsDown_ReadsBit()
    {
        var s = GamepadState.Neutral with { Buttons = (ushort)(GamepadState.Bit(Source.South) | GamepadState.Bit(Source.DPadUp)) };
        Assert.True(s.IsDown(Source.South));
        Assert.True(s.IsDown(Source.DPadUp));
        Assert.False(s.IsDown(Source.East));
    }

    [Theory]
    [InlineData(Source.South, SourceKind.Button)]
    [InlineData(Source.Misc1, SourceKind.Button)]
    [InlineData(Source.LeftTrigger, SourceKind.Trigger)]
    [InlineData(Source.RightStick, SourceKind.Stick)]
    public void Kind_ClassifiesSources(Source s, SourceKind k) => Assert.Equal(k, s.Kind());
}
