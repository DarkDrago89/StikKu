namespace StikKu.Core.Tests;

public class SdlMappingBuilderTests
{
    [Fact]
    public void Build_Format()
    {
        var map = new Dictionary<MappingSlot, RawElement>
        {
            [MappingSlot.A] = new RawButton(1),
            [MappingSlot.DpUp] = new RawHat(0, 1),
            [MappingSlot.LeftY] = new RawAxis(1, true),
        };
        Assert.Equal("0300abcd,Pad Murah,a:b1,dpup:h0.1,lefty:a1~,platform:Windows,",
            SdlMappingBuilder.Build("0300abcd", "Pad Murah", map));
    }

    [Fact]
    public void Build_SanitizesComma() =>
        Assert.Equal("g,Pad A B,platform:Windows,", SdlMappingBuilder.Build("g", "Pad A,B", new Dictionary<MappingSlot, RawElement>()));

    [Fact]
    public void Build_HalfAxisForButton() =>
        Assert.Equal("g,P,dpup:-a1,platform:Windows,",
            SdlMappingBuilder.Build("g", "P", new Dictionary<MappingSlot, RawElement> { [MappingSlot.DpUp] = new RawHalfAxis(1, false) }));

    private static RawJoystickState Idle() => new([false, false, false], [0, 0, -32768], [0]);

    [Fact]
    public void Detect_Button() =>
        Assert.Equal(new RawButton(2), SdlMappingBuilder.Detect(MappingSlot.A, Idle(), Idle() with { Buttons = [false, false, true] }));

    [Fact]
    public void Detect_Hat() =>
        Assert.Equal(new RawHat(0, 4), SdlMappingBuilder.Detect(MappingSlot.DpDown, Idle(), Idle() with { Hats = [4] }));

    [Fact]
    public void Detect_StickPushedPositive() =>
        Assert.Equal(new RawAxis(0, false), SdlMappingBuilder.Detect(MappingSlot.LeftX, Idle(), Idle() with { Axes = [30000, 0, -32768] }));

    [Fact]
    public void Detect_StickPushedNegative_IsInverted() =>
        Assert.Equal(new RawAxis(1, true), SdlMappingBuilder.Detect(MappingSlot.LeftY, Idle(), Idle() with { Axes = [0, -30000, -32768] }));

    // Trigger analog yang diam di -32768 lalu ditekan penuh.
    [Fact]
    public void Detect_TriggerFromRest() =>
        Assert.Equal(new RawAxis(2, false), SdlMappingBuilder.Detect(MappingSlot.LeftTrigger, Idle(), Idle() with { Axes = [0, 0, 32767] }));

    // D-pad yang dilaporkan sebagai sumbu: hanya setengah sumbu yang dipakai.
    [Fact]
    public void Detect_HalfAxisForButtonSlot() =>
        Assert.Equal(new RawHalfAxis(1, false), SdlMappingBuilder.Detect(MappingSlot.DpUp, Idle(), Idle() with { Axes = [0, -32768, -32768] }));

    [Fact]
    public void Detect_SmallWobble_Ignored() =>
        Assert.Null(SdlMappingBuilder.Detect(MappingSlot.LeftX, Idle(), Idle() with { Axes = [4000, 0, -32768] }));
}
