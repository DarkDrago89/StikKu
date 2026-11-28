namespace StikKu.Core.Tests;

public sealed class ProfileStoreTests : IDisposable
{
    // Setiap tes memakai folder sementara sendiri supaya tidak saling mengganggu.
    private readonly string Root = Path.Combine(Path.GetTempPath(), "stikku-tests", Guid.NewGuid().ToString("N"));
    private readonly ProfileStore Store;

    public ProfileStoreTests() => Store = new ProfileStore(Root);

    public void Dispose()
    {
        if (Directory.Exists(Root))
            Directory.Delete(Root, recursive: true);
    }

    [Fact]
    public void LoadAll_FirstRun_WritesDefaults()
    {
        Assert.Equal(new[] { "Desktop", "Mati", "Palworld" }, Store.LoadAll().Profiles.Select(p => p.Name));
        Assert.Equal(3, Directory.GetFiles(Path.Combine(Root, "profiles"), "*.json").Length);
    }

    [Fact]
    public void Save_ThenLoad_RoundTrips()
    {
        Store.LoadAll();
        Store.Save(DefaultProfiles.NewProfile("Notepad", OutputKind.KeyboardMouse) with { Apps = ["notepad.exe"] });
        Assert.Contains(Store.LoadAll().Profiles, p => p.Name == "Notepad" && p.Apps.SequenceEqual(["notepad.exe"]));
    }

    [Fact]
    public void LoadAll_SkipsCorruptFile()
    {
        Store.LoadAll();
        File.WriteAllText(Path.Combine(Root, "profiles", "rusak.json"), "{bukan json");
        var r = Store.LoadAll();
        Assert.Equal(3, r.Profiles.Count);
        Assert.Contains(r.Errors, e => e.StartsWith("rusak.json"));
    }

    [Fact]
    public void Delete_RemovesFile()
    {
        Store.LoadAll();
        Store.Delete("Desktop");
        Assert.DoesNotContain(Store.LoadAll().Profiles, p => p.Name == "Desktop");
    }

    [Fact]
    public void FileNameFor_ReplacesInvalidChars() =>
        Assert.Equal("Game_ Part_2", ProfileStore.FileNameFor("Game: Part/2"));

    [Fact]
    public void Settings_MissingOrCorrupt_Defaults()
    {
        Assert.Equal(new AppSettings(), Store.LoadSettings());
        Directory.CreateDirectory(Root);
        File.WriteAllText(Path.Combine(Root, "settings.json"), "x");
        Assert.Equal(new AppSettings(), Store.LoadSettings());
    }
}
