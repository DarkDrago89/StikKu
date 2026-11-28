namespace StikKu.Core.Tests;

public class OutputDescriberTests
{
    [Fact]
    public void Off() =>
        Assert.Equal("Mati: StikKu tidak mengirim apa pun", OutputDescriber.Describe(OutputFrame.Empty, OutputKind.Off));

    [Fact]
    public void PadButtonsAndTrigger()
    {
        var pad = PadState.Neutral with
        {
            Buttons = (ushort)(PadState.Bit(PadButton.A) | PadState.Bit(PadButton.LeftShoulder)),
            LeftTrigger = 0.4f,
        };
        Assert.Equal("Stik X: A, LB · LT 40%", OutputDescriber.Describe(new OutputFrame(pad, [], [], 0, 0, 0, 0), OutputKind.Xbox360));
    }

    [Fact]
    public void PadIdle() =>
        Assert.Equal("Stik D: (diam)", OutputDescriber.Describe(new OutputFrame(PadState.Neutral, [], [], 0, 0, 0, 0), OutputKind.DualShock4));

    [Fact]
    public void KeysAndMouse() =>
        Assert.Equal("Keyboard: Space, Shift · Mouse: Klik kiri", OutputDescriber.Describe(
            new OutputFrame(null, [K("Space"), K("Shift")], [MouseButton.Left], 0, 0, 0, 0), OutputKind.KeyboardMouse));

    [Fact]
    public void MouseMovementAndScroll() =>
        Assert.Equal("Mouse: kursor bergerak, scroll", OutputDescriber.Describe(
            new OutputFrame(null, [], [], 3, 0, 120, 0), OutputKind.KeyboardMouse));

    [Fact]
    public void KeyboardIdle() =>
        Assert.Equal("Keyboard + Mouse: (diam)", OutputDescriber.Describe(OutputFrame.Empty, OutputKind.KeyboardMouse));
}
