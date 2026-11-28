namespace StikKu.Core.Tests;

public class ProfileEditsTests
{
    [Fact]
    public void PadToKeyboard_UsesGamePreset() =>
        Assert.Equal(DefaultProfiles.GamePresetBindings(),
            ProfileEdits.ChangeOutput(DefaultProfiles.Palworld(), OutputKind.KeyboardMouse).Bindings);

    [Fact]
    public void XToD_KeepsBindings()
    {
        var p = DefaultProfiles.Palworld();
        var changed = ProfileEdits.ChangeOutput(p, OutputKind.DualShock4);
        Assert.Equal(OutputKind.DualShock4, changed.Output);
        Assert.Equal(p.Bindings, changed.Bindings);
    }

    [Fact]
    public void KeyboardToPad_UsesIdentity() =>
        Assert.Equal(DefaultProfiles.IdentityPadBindings(),
            ProfileEdits.ChangeOutput(DefaultProfiles.Desktop(), OutputKind.Xbox360).Bindings);

    [Fact]
    public void KeyboardToOff_KeepsBindings()
    {
        var p = DefaultProfiles.Desktop();
        Assert.Equal(p.Bindings, ProfileEdits.ChangeOutput(p, OutputKind.Off).Bindings);
    }

    [Fact]
    public void EmptyToKeyboard_UsesGamePreset() =>
        Assert.Equal(DefaultProfiles.GamePresetBindings(),
            ProfileEdits.ChangeOutput(DefaultProfiles.Off(), OutputKind.KeyboardMouse).Bindings);
}
