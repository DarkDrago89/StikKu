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

    // Profil bawaan "Mati" adalah cadangan untuk semua aplikasi tanpa profil: keluarannya dikunci.
    [Fact]
    public void BuiltInOff_OutputLocked() => Assert.False(ProfileEdits.CanChangeOutput(DefaultProfiles.Off()));

    [Fact]
    public void SetBinding_ReplacesExisting()
    {
        var p = ProfileEdits.SetBinding(DefaultProfiles.Palworld(), Source.South, new KeyTarget("E"));
        Assert.Contains(new Binding(Source.South, new KeyTarget("E")), p.Bindings);
        Assert.DoesNotContain(new Binding(Source.South, new PadButtonTarget(PadButton.A)), p.Bindings);
        Assert.Equal(19, p.Bindings.Count);
    }

    [Fact]
    public void SetBinding_NullRemoves() =>
        Assert.Equal(18, ProfileEdits.SetBinding(DefaultProfiles.Palworld(), Source.Guide, null).Bindings.Count);

    [Fact]
    public void SetBinding_AddsForUnboundSource() =>
        Assert.Contains(new Binding(Source.Misc1, new KeyTarget("F12")),
            ProfileEdits.SetBinding(DefaultProfiles.Palworld(), Source.Misc1, new KeyTarget("F12")).Bindings);

    [Fact]
    public void IsBuiltInOff_OnlyMati()
    {
        Assert.True(ProfileEdits.IsBuiltInOff(DefaultProfiles.Off()));
        Assert.False(ProfileEdits.IsBuiltInOff(DefaultProfiles.Desktop()));
    }

    [Fact]
    public void GameProfile_OutputChangeable() => Assert.True(ProfileEdits.CanChangeOutput(DefaultProfiles.Palworld()));

    // Profil "Mati" yang terlanjur diubah (build lama / diedit tangan) dikembalikan saat dimuat.
    [Fact]
    public void Normalize_BuiltInOffWithOutput_ResetsToOff() =>
        Assert.Equal(OutputKind.Off, ProfileEdits.Normalize(DefaultProfiles.Off() with { Output = OutputKind.Xbox360 }).Output);

    [Fact]
    public void Normalize_OtherProfile_Unchanged()
    {
        var p = DefaultProfiles.Desktop();
        Assert.Same(p, ProfileEdits.Normalize(p));
    }

    [Fact]
    public void EmptyToKeyboard_UsesGamePreset() =>
        Assert.Equal(DefaultProfiles.GamePresetBindings(),
            ProfileEdits.ChangeOutput(DefaultProfiles.Off(), OutputKind.KeyboardMouse).Bindings);
}
