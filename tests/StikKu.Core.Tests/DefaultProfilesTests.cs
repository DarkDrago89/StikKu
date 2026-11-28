namespace StikKu.Core.Tests;

public class DefaultProfilesTests
{
    [Fact]
    public void All_NamesInOrder() =>
        Assert.Equal(new[] { "Palworld", "Desktop", "Mati" }, DefaultProfiles.All().Select(p => p.Name));

    [Fact]
    public void Palworld_MatchesSpec()
    {
        var p = DefaultProfiles.Palworld();
        Assert.Equal(OutputKind.Xbox360, p.Output);
        Assert.Equal(new[] { "Palworld-WinGDK-Shipping.exe" }, p.Apps);
        Assert.True(p.AutoPassthrough);
        Assert.Equal(DefaultProfiles.IdentityPadBindings(), p.Bindings);
    }

    [Fact]
    public void Identity_Has19AndNoMisc1()
    {
        var b = DefaultProfiles.IdentityPadBindings();
        Assert.Equal(19, b.Count);
        Assert.Contains(new Binding(Source.South, new PadButtonTarget(PadButton.A)), b);
        Assert.Contains(new Binding(Source.LeftTrigger, new PadTriggerTarget(PadTrigger.Left)), b);
        Assert.Contains(new Binding(Source.RightStick, new PadStickTarget(PadStick.Right)), b);
        Assert.DoesNotContain(b, x => x.From == Source.Misc1);
    }

    [Fact]
    public void GamePreset_MatchesSpec()
    {
        var b = DefaultProfiles.GamePresetBindings();
        Assert.Equal(16, b.Count);
        Assert.Contains(new Binding(Source.LeftStick, new StickKeysTarget("W", "S", "A", "D")), b);
        Assert.Contains(new Binding(Source.West, new KeyTarget("E")), b);
        Assert.Contains(new Binding(Source.RightTrigger, new MouseButtonTarget(MouseButton.Left)), b);
        Assert.Contains(new Binding(Source.DPadRight, new KeyTarget("2")), b);
        Assert.Contains(new Binding(Source.Back, new KeyTarget("Tab")), b);
    }

    [Fact]
    public void Desktop_MatchesSpec()
    {
        var p = DefaultProfiles.Desktop();
        Assert.Equal(OutputKind.KeyboardMouse, p.Output);
        Assert.Equal(new[] { "explorer.exe" }, p.Apps);
        Assert.Equal(10, p.Bindings.Count);
        Assert.Contains(new Binding(Source.RightStick, new ScrollTarget()), p.Bindings);
        Assert.Contains(new Binding(Source.Start, new KeyTarget("Enter")), p.Bindings);
    }

    [Fact]
    public void Off_IsEmpty()
    {
        var p = DefaultProfiles.Off();
        Assert.Equal("Mati", p.Name);
        Assert.Equal(OutputKind.Off, p.Output);
        Assert.Empty(p.Bindings);
    }

    [Theory]
    [InlineData(OutputKind.DualShock4, 19)]
    [InlineData(OutputKind.KeyboardMouse, 16)]
    [InlineData(OutputKind.Off, 0)]
    public void NewProfile_PresetByOutput(OutputKind o, int count) =>
        Assert.Equal(count, DefaultProfiles.NewProfile("Baru", o).Bindings.Count);
}
