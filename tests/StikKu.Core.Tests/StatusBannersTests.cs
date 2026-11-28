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
}
