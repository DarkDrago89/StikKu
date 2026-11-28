namespace StikKu.Core.Tests;

public class ProfileSelectorTests
{
    private static readonly IReadOnlyList<Profile> Ps = DefaultProfiles.All();

    [Fact]
    public void MatchesExe_CaseInsensitive() =>
        Assert.Equal("Palworld", ProfileSelector.Select(Ps, "palworld-wingdk-shipping.EXE", "Mati").Name);

    [Fact]
    public void NoMatch_UsesFallback() =>
        Assert.Equal("Mati", ProfileSelector.Select(Ps, "notepad.exe", "Mati").Name);

    [Fact]
    public void NullExe_UsesFallback() =>
        Assert.Equal("Desktop", ProfileSelector.Select(Ps, null, "Desktop").Name);

    [Fact]
    public void MissingFallback_UsesBuiltInOff() =>
        Assert.Equal(OutputKind.Off, ProfileSelector.Select([DefaultProfiles.Palworld()], "x.exe", "Hilang").Output);

    [Fact]
    public void DuplicateClaim_FirstWins()
    {
        var a = DefaultProfiles.Desktop() with { Name = "A", Apps = ["game.exe"] };
        var b = a with { Name = "B" };
        Assert.Equal("A", ProfileSelector.Select([a, b], "game.exe", "Mati").Name);
    }
}
