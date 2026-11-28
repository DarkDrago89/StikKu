namespace StikKu.Core.Tests;

public class MapperTests
{
    [Fact]
    public void Identity_MapsButtonsSticksTriggers()
    {
        var pad = M(DefaultProfiles.Palworld())
            .Tick(Press(Source.South, Source.DPadUp) with { LeftStick = new(1f, 0f), RightTrigger = 0.4f }, 0.001f)
            .Pad!.Value;
        Assert.True(pad.IsDown(PadButton.A));
        Assert.True(pad.IsDown(PadButton.DPadUp));
        Assert.False(pad.IsDown(PadButton.B));
        AssertNear(new(1f, 0f), pad.LeftStick);
        Assert.Equal(0.4f, pad.RightTrigger, 3);
    }

    [Fact]
    public void Identity_SmallStickIsDeadzoned() =>
        AssertNear(Vector2.Zero, M(DefaultProfiles.Palworld())
            .Tick(GamepadState.Neutral with { LeftStick = new(0.05f, 0f) }, 0.001f).Pad!.Value.LeftStick);

    [Fact]
    public void Button_ToChord_HoldsAllKeys()
    {
        var f = M(KM(new Binding(Source.South, new KeyTarget("Alt+Tab")))).Tick(Press(Source.South), 0.001f);
        Assert.Equal(2, f.HeldKeys.Count);
        Assert.Null(f.Pad);
    }

    [Fact]
    public void Trigger_ToMouseButton_UsesThreshold()
    {
        var m = M(KM(new Binding(Source.RightTrigger, new MouseButtonTarget(MouseButton.Left))));
        Assert.Empty(m.Tick(GamepadState.Neutral with { RightTrigger = 0.49f }, 0.001f).HeldMouseButtons);
        Assert.Contains(MouseButton.Left, m.Tick(GamepadState.Neutral with { RightTrigger = 0.5f }, 0.001f).HeldMouseButtons);
    }

    [Fact]
    public void Button_ToPadTrigger_IsFullPress()
    {
        var p = DefaultProfiles.Palworld() with { Bindings = [new Binding(Source.Back, new PadTriggerTarget(PadTrigger.Left))] };
        Assert.Equal(1f, M(p).Tick(Press(Source.Back), 0.001f).Pad!.Value.LeftTrigger);
    }

    [Fact]
    public void TwoSourcesSameKey_HeldWhileEitherDown()
    {
        var m = M(KM(new Binding(Source.South, new KeyTarget("Space")), new Binding(Source.East, new KeyTarget("Space"))));
        Assert.Single(m.Tick(Press(Source.East), 0.001f).HeldKeys);
    }

    [Fact]
    public void TwoSticksToOnePadStick_LargerWins()
    {
        var p = DefaultProfiles.Palworld() with
        {
            Bindings = [new Binding(Source.LeftStick, new PadStickTarget(PadStick.Left)), new Binding(Source.RightStick, new PadStickTarget(PadStick.Left))],
        };
        AssertNear(new(0f, -1f), M(p).Tick(GamepadState.Neutral with { LeftStick = new(0.5f, 0f), RightStick = new(0f, -1f) }, 0.001f).Pad!.Value.LeftStick);
    }

    [Fact]
    public void Compile_DropsInvalidPairs() =>
        Assert.Equal(2, CompiledProfile.Compile(KM(
            new Binding(Source.LeftStick, new KeyTarget("W")),
            new Binding(Source.South, new PadButtonTarget(PadButton.A)))).Warnings.Count);

    [Fact]
    public void Compile_DropsUnparseableChord() =>
        Assert.Single(CompiledProfile.Compile(KM(new Binding(Source.South, new KeyTarget("Ctrl+Foo")))).Warnings);

    [Fact]
    public void OffProfile_ReturnsEmpty() =>
        Assert.Same(OutputFrame.Empty, M(DefaultProfiles.Off()).Tick(Press(Source.South), 0.001f));
}
