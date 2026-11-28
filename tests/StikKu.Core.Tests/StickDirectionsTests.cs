namespace StikKu.Core.Tests;

public class StickDirectionsTests
{
    [Fact]
    public void EightWay_Diagonal() =>
        Assert.Equal(new Directions(true, false, false, true), StickDirections.From(new(0.7f, 0.7f), 0.5f, true));

    [Fact]
    public void FourWay_DominantAxisOnly() =>
        Assert.Equal(new Directions(false, false, false, true), StickDirections.From(new(0.7f, 0.6f), 0.5f, false));

    [Fact]
    public void BelowThreshold_None() =>
        Assert.Equal(default, StickDirections.From(new(0.3f, -0.4f), 0.5f, true));

    [Fact]
    public void Down_IsNegativeY() =>
        Assert.Equal(new Directions(false, true, false, false), StickDirections.From(new(0f, -0.9f), 0.5f, true));
}
