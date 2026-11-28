namespace StikKu.Core.Tests;

public class KeyNamesTests
{
    [Theory]
    [InlineData("W", 0x11, false)]
    [InlineData("Space", 0x39, false)]
    [InlineData("Up", 0x48, true)]
    [InlineData("Shift", 0x2A, false)]
    [InlineData("LeftShift", 0x2A, false)]
    [InlineData("F12", 0x58, false)]
    [InlineData("Escape", 0x01, false)]
    [InlineData("Esc", 0x01, false)]
    [InlineData("Enter", 0x1C, false)]
    [InlineData("Tab", 0x0F, false)]
    [InlineData("E", 0x12, false)]
    [InlineData("1", 0x02, false)]
    [InlineData("RightCtrl", 0x1D, true)]
    [InlineData("Win", 0x5B, true)]
    [InlineData("space", 0x39, false)]
    public void TryParse_KnownKeys(string name, int scan, bool ext)
    {
        Assert.True(KeyNames.TryParse(name, out var k));
        Assert.Equal(new Key((ushort)scan, ext), k);
    }

    [Fact]
    public void TryParse_Unknown_ReturnsFalse() => Assert.False(KeyNames.TryParse("Foo", out _));

    [Fact]
    public void TryParseChord_AltTab()
    {
        Assert.True(KeyNames.TryParseChord("Alt+Tab", out var keys));
        Assert.Equal(new[] { new Key(0x38, false), new Key(0x0F, false) }, keys);
    }

    [Theory]
    [InlineData("Ctrl+")]
    [InlineData("")]
    [InlineData("Ctrl+Foo")]
    public void TryParseChord_Invalid(string chord) => Assert.False(KeyNames.TryParseChord(chord, out _));

    [Fact]
    public void FormatChord_UsesCanonicalNames()
    {
        KeyNames.TryParseChord("LeftAlt+tab", out var keys);
        Assert.Equal("Alt+Tab", KeyNames.FormatChord(keys));
    }

    [Fact]
    public void KeyOutsideTable_RoundTripsAsScanName()
    {
        var numpadDecimal = new Key(0x53, false); // tidak ada di tabel nama
        Assert.Equal("Scan53", KeyNames.NameOf(numpadDecimal));
        Assert.True(KeyNames.TryParse("Scan53", out var k));
        Assert.Equal(numpadDecimal, k);
        Assert.True(KeyNames.TryParse("Scan5DE", out var ext));
        Assert.Equal(new Key(0x5D, true), ext);
    }

    [Fact]
    public void IsModifier()
    {
        Assert.True(K("RightAlt").IsModifier);
        Assert.False(K("W").IsModifier);
    }
}
