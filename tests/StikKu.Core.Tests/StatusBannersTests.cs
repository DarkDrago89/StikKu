namespace StikKu.Core.Tests;

public class StatusBannersTests
{
    private static SessionStatus S(bool dbl = false, bool unavailable = false) =>
        new("Palworld", OutputKind.Xbox360, null, false, dbl, unavailable, true);

    [Fact]
    public void None_WhenAllGood() => Assert.Empty(StatusBanners.Compute(S(), false, false, false));

    [Fact]
    public void DoubleInput() =>
        Assert.Contains(StatusBanners.Compute(S(dbl: true), false, false, false), m => m.Contains("input dobel"));

    [Fact]
    public void ViGEmMissing() =>
        Assert.Contains(StatusBanners.Compute(S(unavailable: true), false, false, false), m => m.Contains("ViGEmBus"));

    [Fact]
    public void Elevated_OnlyWhenKeyboardMouseAndNotSelfElevated()
    {
        Assert.Contains(StatusBanners.Compute(S(), true, false, true), m => m.Contains("Administrator"));
        Assert.Empty(StatusBanners.Compute(S(), true, true, true));
        Assert.Empty(StatusBanners.Compute(S(), true, false, false));
    }

    [Fact]
    public void UsesKeyboardMouse()
    {
        Assert.True(StatusBanners.UsesKeyboardMouse(DefaultProfiles.Desktop()));
        Assert.False(StatusBanners.UsesKeyboardMouse(DefaultProfiles.Palworld()));
        // Profil pad dengan satu tombol keyboard tambahan juga terpengaruh.
        Assert.True(StatusBanners.UsesKeyboardMouse(ProfileEdits.SetBinding(DefaultProfiles.Palworld(), Source.Misc1, new KeyTarget("F12"))));
    }

    [Fact]
    public void ProfileProblems_NoneWhenClean() =>
        Assert.Empty(StatusBanners.ProfileProblems([], "Palworld", []));

    // File profil yang diedit tangan dan rusak tidak boleh hilang diam-diam dari daftar.
    [Fact]
    public void ProfileProblems_ReportsSkippedFile() =>
        Assert.Contains(StatusBanners.ProfileProblems(["Rusak.json: JSON tidak sah"], "Palworld", []),
            m => m.Contains("Rusak.json"));

    // Binding yang dibuang saat kompilasi (mis. chord "Ctrl+Foo") ditampilkan untuk profil aktif.
    [Fact]
    public void ProfileProblems_ReportsDroppedBindings()
    {
        var p = KM(new Binding(Source.South, new KeyTarget("Ctrl+Foo")), new Binding(Source.East, new KeyTarget("Bar")));
        var warnings = CompiledProfile.Compile(p).Warnings;
        var banner = Assert.Single(StatusBanners.ProfileProblems([], p.Name, warnings));
        Assert.Contains($"Profil {p.Name}: 2 pemetaan dilewati", banner);
        Assert.Contains("Ctrl+Foo", banner);
    }
}
