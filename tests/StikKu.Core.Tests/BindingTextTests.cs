namespace StikKu.Core.Tests;

public class BindingTextTests
{
    [Theory]
    [InlineData(Source.South, "A (bawah)")]
    [InlineData(Source.LeftStickClick, "Klik analog kiri")]
    [InlineData(Source.RightStick, "Analog kanan")]
    public void SourceLabel(Source s, string text) => Assert.Equal(text, BindingText.SourceLabel(s));

    [Fact]
    public void Describe_None() => Assert.Equal("(tidak ada)", BindingText.Describe(null));

    [Fact]
    public void Describe_Chord() => Assert.Equal("Alt+Tab", BindingText.Describe(new KeyTarget("Alt+Tab")));

    [Fact]
    public void Describe_MouseLeft() => Assert.Equal("Klik kiri", BindingText.Describe(new MouseButtonTarget(MouseButton.Left)));

    [Fact]
    public void Describe_StickKeys() => Assert.Equal("W/S/A/D", BindingText.Describe(new StickKeysTarget("W", "S", "A", "D")));

    [Fact]
    public void Describe_PadButton() => Assert.Equal("A", BindingText.Describe(new PadButtonTarget(PadButton.A)));
}

public class TargetKindsTests
{
    [Fact]
    public void ButtonInKeyboardProfile() =>
        Assert.Equal(new[] { TargetKind.None, TargetKind.Key, TargetKind.MouseButton },
            TargetKinds.For(SourceKind.Button, OutputKind.KeyboardMouse));

    [Fact]
    public void ButtonInPadProfile() =>
        Assert.Equal(new[] { TargetKind.None, TargetKind.PadButton, TargetKind.PadTrigger, TargetKind.Key, TargetKind.MouseButton },
            TargetKinds.For(SourceKind.Button, OutputKind.Xbox360));

    [Fact]
    public void StickInKeyboardProfile() =>
        Assert.Equal(new[] { TargetKind.None, TargetKind.StickKeys, TargetKind.MouseMove, TargetKind.Scroll },
            TargetKinds.For(SourceKind.Stick, OutputKind.KeyboardMouse));

    [Fact]
    public void StickInPadProfile() =>
        Assert.Equal(new[] { TargetKind.None, TargetKind.PadStick, TargetKind.StickKeys, TargetKind.MouseMove, TargetKind.Scroll },
            TargetKinds.For(SourceKind.Stick, OutputKind.DualShock4));

    // Setiap jenis yang ditawarkan editor harus lolos validasi CompiledProfile (tidak menghasilkan warning).
    [Theory]
    [InlineData(Source.South, OutputKind.KeyboardMouse)]
    [InlineData(Source.RightTrigger, OutputKind.Xbox360)]
    [InlineData(Source.LeftStick, OutputKind.Xbox360)]
    public void OfferedKinds_CompileWithoutWarnings(Source source, OutputKind output)
    {
        var bindings = TargetKinds.For(source.Kind(), output)
            .Where(k => k != TargetKind.None)
            .Select(k => new Binding(source, TargetKinds.DefaultTarget(k)))
            .ToList();
        var profile = DefaultProfiles.NewProfile("T", output) with { Bindings = bindings };
        Assert.Empty(CompiledProfile.Compile(profile).Warnings);
    }
}
