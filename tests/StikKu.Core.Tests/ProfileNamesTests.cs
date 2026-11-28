namespace StikKu.Core.Tests;

public class ProfileNamesTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_Rejected(string name) =>
        Assert.Equal("Nama profil tidak boleh kosong.", ProfileNames.Validate(name, [], null));

    [Fact]
    public void TooLong_Rejected() =>
        Assert.Equal("Nama profil maksimal 40 karakter.", ProfileNames.Validate(new string('a', 41), [], null));

    [Fact]
    public void Duplicate_Rejected() =>
        Assert.Equal("Nama profil sudah dipakai.", ProfileNames.Validate("palworld", ["Palworld"], null));

    // Dua nama berbeda yang menjadi nama file sama akan saling menimpa di disk.
    [Fact]
    public void SameFileName_Rejected() =>
        Assert.Equal("Nama profil sudah dipakai.", ProfileNames.Validate("Game:1", ["Game/1"], null));

    [Fact]
    public void RenameToSelf_Allowed() => Assert.Null(ProfileNames.Validate("Palworld", ["Palworld"], "Palworld"));

    [Fact]
    public void NewUniqueName_Allowed() => Assert.Null(ProfileNames.Validate("Notepad", ["Palworld", "Mati"], null));

    [Fact]
    public void CopyName_First() => Assert.Equal("Palworld (salinan)", ProfileNames.UniqueCopyName("Palworld", ["Palworld"]));

    [Fact]
    public void CopyName_Numbered() =>
        Assert.Equal("Palworld (salinan 2)", ProfileNames.UniqueCopyName("Palworld", ["Palworld", "Palworld (salinan)"]));

    [Fact]
    public void CopyName_LongNameFitsLimit()
    {
        var name = new string('a', 40);
        var copy = ProfileNames.UniqueCopyName(name, [name]);
        Assert.EndsWith(" (salinan)", copy);
        Assert.True(copy.Length <= ProfileNames.MaxLength);
    }
}
