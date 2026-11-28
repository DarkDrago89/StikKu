namespace StikKu.Core.Tests;

public class MapperSessionTests
{
    private static (MapperSession Session, FakePadFactory Pads, FakeInjector Injector) New()
    {
        var pads = new FakePadFactory();
        var injector = new FakeInjector();
        return (new MapperSession(pads, injector), pads, injector);
    }

    private static Profile SpaceOnSouth() => KM(new Binding(Source.South, new KeyTarget("Space")));

    [Fact]
    public void PadProfile_DirectInputPad_PlugsXbox360()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 100);
        Assert.Single(pads.Created);
        Assert.Equal(OutputKind.Xbox360, s.Status.PluggedPad);
    }

    [Fact]
    public void PadProfile_XInputPad_Passthrough()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.XInput);
        s.SetProfile(DefaultProfiles.Palworld(), 100);
        Assert.Empty(pads.Created);
        Assert.True(s.Status.Passthrough);
    }

    [Fact]
    public void CustomizedProfile_XInputPad_PlugsAndWarns()
    {
        var (s, pads, _) = New();
        var p = DefaultProfiles.Palworld();
        s.SetPhysicalPad(PadKind.XInput);
        s.SetProfile(p with { Bindings = p.Bindings.Where(b => b.From != Source.Guide).ToList() }, 1);
        Assert.Single(pads.Created);
        Assert.True(s.Status.DoubleInputRisk);
    }

    [Fact]
    public void KeyboardProfile_KeepsPadWhileOwnerAlive()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 100);
        s.SetProfile(DefaultProfiles.Desktop(), 200);
        var pad = pads.Created[0];
        Assert.False(pad.Disposed);
        s.Tick(GamepadState.Neutral, 0.001f);
        Assert.Equal(PadState.Neutral, pad.Submits[^1]);
        s.OnProcessExited(100);
        Assert.True(pad.Disposed);
    }

    [Fact]
    public void OtherPadKind_ReplacesPad()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        s.SetProfile(DefaultProfiles.NewProfile("D", OutputKind.DualShock4) with { AutoPassthrough = false }, 1);
        Assert.True(pads.Created[0].Disposed);
        Assert.Equal(OutputKind.DualShock4, pads.Created[1].Kind);
    }

    [Fact]
    public void SetProfile_ReleasesHeldKeys()
    {
        var (s, _, inj) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(SpaceOnSouth(), 1);
        s.Tick(Press(Source.South), 0.001f);
        s.SetProfile(DefaultProfiles.Off(), 1);
        Assert.Equal(new[] { "down:Space", "up:Space" }, inj.Calls);
    }

    [Fact]
    public void Disable_ReleasesKeys_AndIgnoresInput()
    {
        var (s, _, inj) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(SpaceOnSouth(), 1);
        s.Tick(Press(Source.South), 0.001f);
        s.SetEnabled(false);
        s.Tick(Press(Source.South), 0.001f);
        Assert.Equal(new[] { "down:Space", "up:Space" }, inj.Calls);
    }

    [Fact]
    public void Disable_UnplugsPad()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        s.SetEnabled(false);
        Assert.True(pads.Created[0].Disposed);
    }

    [Fact]
    public void PhysicalPadRemoved_ReleasesHeldKeys()
    {
        var (s, _, inj) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(SpaceOnSouth(), 1);
        s.Tick(Press(Source.South), 0.001f);
        s.SetPhysicalPad(null);
        Assert.Equal("up:Space", inj.Calls[^1]);
    }

    [Fact]
    public void PhysicalPadKindChanges_ReevaluatesPassthrough()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        s.SetPhysicalPad(PadKind.XInput);
        Assert.True(pads.Created[0].Disposed);
        Assert.True(s.Status.Passthrough);
    }

    [Fact]
    public void Chord_PressAndReleaseOrder()
    {
        var (s, _, inj) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(KM(new Binding(Source.South, new KeyTarget("Alt+Tab"))), 1);
        s.Tick(Press(Source.South), 0.001f);
        s.Tick(GamepadState.Neutral, 0.001f);
        Assert.Equal(new[] { "down:Alt", "down:Tab", "up:Tab", "up:Alt" }, inj.Calls);
    }

    [Fact]
    public void ViGEmMissing_FlagsUnavailable()
    {
        var (s, pads, _) = New();
        pads.IsAvailable = false;
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        Assert.Empty(pads.Created);
        Assert.True(s.Status.VirtualPadUnavailable);
    }

    // Driver yang menolak membuat stik virtual tidak boleh membuat sesi rusak.
    [Fact]
    public void CreateFails_FlagsUnavailable()
    {
        var (s, pads, _) = New();
        pads.ThrowOnCreate = true;
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        Assert.Null(s.Status.PluggedPad);
        Assert.True(s.Status.VirtualPadUnavailable);
    }

    [Fact]
    public void PadRumble_IsForwarded()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        (float, float)? got = null;
        s.RumbleRequested += (large, small) => got = (large, small);
        pads.Created[0].RaiseRumble(1f, 0.5f);
        Assert.Equal((1f, 0.5f), got);
    }

    [Fact]
    public void PadSubmit_OnlyOnChange()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        s.Tick(Press(Source.South), 0.001f);
        s.Tick(Press(Source.South), 0.001f);
        Assert.Single(pads.Created[0].Submits, st => st.IsDown(PadButton.A));
    }

    // Stik X-mode tercabut saat lewati otomatis: jangan colokkan stik virtual ke game (berkedip + salah kenali).
    [Fact]
    public void PhysicalPadRemoved_UnderPassthrough_DoesNotPlug()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.XInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        s.SetPhysicalPad(null);
        Assert.Empty(pads.Created);
        Assert.False(s.Status.VirtualPadUnavailable);
    }

    // Saat start, profil bisa aktif sebelum stik fisik terbaca: tunggu stiknya dulu.
    [Fact]
    public void NoPhysicalPad_PlugsOnlyWhenPadAppears()
    {
        var (s, pads, _) = New();
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        Assert.Empty(pads.Created);
        s.SetPhysicalPad(PadKind.DirectInput);
        Assert.Single(pads.Created);
    }

    // Stik virtual yang sudah tercolok tetap dipertahankan saat stik fisik putus sebentar.
    [Fact]
    public void PhysicalPadRemoved_KeepsExistingPad()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        s.SetPhysicalPad(null);
        Assert.False(pads.Created[0].Disposed);
        Assert.Equal(OutputKind.Xbox360, s.Status.PluggedPad);
    }

    // Bus ViGEm hilang saat main: jangan lempar exception setiap tick, lepaskan stiknya dan tandai.
    [Fact]
    public void PadSubmitThrows_DropsPadAndFlagsUnavailable()
    {
        var (s, pads, _) = New();
        pads.PadsThrowOnSubmit = true;
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        s.Tick(Press(Source.South), 0.001f);
        s.Tick(Press(Source.South), 0.001f);
        Assert.Single(pads.Created);
        Assert.Null(s.PluggedPad);
        Assert.True(s.Status.VirtualPadUnavailable);
    }

    [Fact]
    public void PadDisposeThrows_StillDropsPad()
    {
        var (s, pads, _) = New();
        s.SetPhysicalPad(PadKind.DirectInput);
        s.SetProfile(DefaultProfiles.Palworld(), 1);
        pads.Created[0].ThrowOnDispose = true;
        s.SetEnabled(false);
        Assert.Null(s.PluggedPad);
        Assert.Null(s.PadOwnerProcessId);
    }
}
