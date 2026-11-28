namespace StikKu.Core.Tests;

public class OutputDiffTests
{
    [Fact]
    public void Press_ModifiersFirst()
    {
        var (press, release) = OutputDiff.Keys([], [K("Tab"), K("Alt")]);
        Assert.Equal(new[] { K("Alt"), K("Tab") }, press);
        Assert.Empty(release);
    }

    [Fact]
    public void Release_ModifiersLast()
    {
        var (press, release) = OutputDiff.Keys([K("Alt"), K("Tab")], []);
        Assert.Equal(new[] { K("Tab"), K("Alt") }, release);
        Assert.Empty(press);
    }

    [Fact]
    public void Unchanged_NoEvents()
    {
        var (press, release) = OutputDiff.Keys([K("W")], [K("W")]);
        Assert.Empty(press);
        Assert.Empty(release);
    }
}
