namespace StikKu.Core.Tests;

public class PassthroughRuleTests
{
    [Fact]
    public void XInputPad_DefaultPalworld_Passthrough() =>
        Assert.True(PassthroughRule.ShouldPassthrough(DefaultProfiles.Palworld(), PadKind.XInput));

    [Fact]
    public void DirectInputPad_Palworld_NoPassthrough() =>
        Assert.False(PassthroughRule.ShouldPassthrough(DefaultProfiles.Palworld(), PadKind.DirectInput));

    [Fact]
    public void Ds4Profile_DirectInputPad_Passthrough() =>
        Assert.True(PassthroughRule.ShouldPassthrough(DefaultProfiles.NewProfile("D", OutputKind.DualShock4), PadKind.DirectInput));

    [Fact]
    public void CustomDeadzone_NoPassthrough()
    {
        var p = DefaultProfiles.Palworld();
        Assert.False(PassthroughRule.ShouldPassthrough(
            p with { Sticks = p.Sticks with { Left = new StickSettings(InnerDeadzone: 0.2f) } }, PadKind.XInput));
    }

    [Fact]
    public void ExtraKeyBinding_StillPassthrough()
    {
        var p = DefaultProfiles.Palworld();
        Assert.True(PassthroughRule.ShouldPassthrough(
            p with { Bindings = [.. p.Bindings, new Binding(Source.Guide, new KeyTarget("F12"))] }, PadKind.XInput));
    }

    [Fact]
    public void RemovedPadBinding_NoPassthrough()
    {
        var p = DefaultProfiles.Palworld();
        Assert.False(PassthroughRule.ShouldPassthrough(
            p with { Bindings = p.Bindings.Where(b => b.From != Source.Guide).ToList() }, PadKind.XInput));
    }

    [Fact]
    public void AutoPassthroughOff_NoPassthrough() =>
        Assert.False(PassthroughRule.ShouldPassthrough(DefaultProfiles.Palworld() with { AutoPassthrough = false }, PadKind.XInput));

    [Fact]
    public void NoPhysicalPad_NoPassthrough() =>
        Assert.False(PassthroughRule.ShouldPassthrough(DefaultProfiles.Palworld(), null));
}
