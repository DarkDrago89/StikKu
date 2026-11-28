namespace StikKu.Core.Tests;

public class PadEncodingTests
{
    [Theory]
    [InlineData(1f, 32767)]
    [InlineData(-1f, -32767)]
    [InlineData(0f, 0)]
    [InlineData(2f, 32767)]
    public void ToThumb(float v, short expected) => Assert.Equal(expected, PadEncoding.ToThumb(v));

    [Theory]
    [InlineData(1f, 255)]
    [InlineData(0.5f, 128)]
    [InlineData(-1f, 0)]
    public void ToTrigger(float v, byte expected) => Assert.Equal(expected, PadEncoding.ToTrigger(v));

    [Theory]
    [InlineData(-1f, 0)]
    [InlineData(0f, 128)]
    [InlineData(1f, 255)]
    public void ToDs4AxisX(float v, byte expected) => Assert.Equal(expected, PadEncoding.ToDs4AxisX(v));

    // Y atas positif → di DualShock 4, 0 = atas.
    [Theory]
    [InlineData(1f, 0)]
    [InlineData(-1f, 255)]
    public void ToDs4AxisY(float v, byte expected) => Assert.Equal(expected, PadEncoding.ToDs4AxisY(v));

    [Fact]
    public void ToDs4DPad_Diagonal() => Assert.Equal(Ds4DPad.NorthEast, PadEncoding.ToDs4DPad(true, false, false, true));

    [Fact]
    public void ToDs4DPad_OppositesCancel() => Assert.Equal(Ds4DPad.None, PadEncoding.ToDs4DPad(true, true, false, false));

    [Fact]
    public void ToDs4DPad_West() => Assert.Equal(Ds4DPad.West, PadEncoding.ToDs4DPad(false, false, true, false));
}
