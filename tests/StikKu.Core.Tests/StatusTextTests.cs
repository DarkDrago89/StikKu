namespace StikKu.Core.Tests;

public class StatusTextTests
{
    private static SessionStatus S(
        OutputKind output = OutputKind.Xbox360,
        OutputKind? plugged = null,
        bool passthrough = false,
        bool unavailable = false,
        bool enabled = true) =>
        new("Palworld", output, plugged, passthrough, false, unavailable, enabled);

    [Fact]
    public void Disabled() => Assert.Equal("StikKu dinonaktifkan", StatusText.Describe(S(enabled: false)));

    [Fact]
    public void PluggedXbox() => Assert.Equal("Palworld · Stik X virtual aktif", StatusText.Describe(S(plugged: OutputKind.Xbox360)));

    [Fact]
    public void PluggedDs4() =>
        Assert.Equal("Palworld · Stik D virtual aktif", StatusText.Describe(S(OutputKind.DualShock4, plugged: OutputKind.DualShock4)));

    [Fact]
    public void Passthrough() =>
        Assert.Equal("Palworld · Lewati otomatis: game membaca stik asli", StatusText.Describe(S(passthrough: true)));

    [Fact]
    public void Unavailable() =>
        Assert.Equal("Palworld · ViGEmBus belum terpasang: Stik X/D tidak tersedia", StatusText.Describe(S(unavailable: true)));

    // Stik virtual yang dipertahankan saat alt-tab tidak membuat status terlihat seperti mode stik.
    [Fact]
    public void KeyboardProfileWithKeptPad() =>
        Assert.Equal("Palworld · Keyboard + Mouse aktif", StatusText.Describe(S(OutputKind.KeyboardMouse, plugged: OutputKind.Xbox360)));

    [Fact]
    public void Off() =>
        Assert.Equal("Palworld · Mati: StikKu tidak mengirim apa pun", StatusText.Describe(S(OutputKind.Off)));
}
