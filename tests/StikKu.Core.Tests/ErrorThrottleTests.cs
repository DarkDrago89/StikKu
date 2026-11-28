namespace StikKu.Core.Tests;

public class ErrorThrottleTests
{
    private static readonly TimeSpan T0 = TimeSpan.FromSeconds(100);

    [Fact]
    public void FirstOccurrence_IsReported()
    {
        var t = new ErrorThrottle(TimeSpan.FromSeconds(10));
        Assert.True(t.ShouldReport("Submit gagal", T0, out int suppressed));
        Assert.Equal(0, suppressed);
    }

    // Kesalahan yang berulang setiap tick (~650/detik) tidak boleh menulis log setiap kali.
    [Fact]
    public void Repeats_WithinInterval_AreSuppressed_ThenCounted()
    {
        var t = new ErrorThrottle(TimeSpan.FromSeconds(10));
        t.ShouldReport("Submit gagal", T0, out _);
        Assert.False(t.ShouldReport("Submit gagal", T0 + TimeSpan.FromSeconds(1), out _));
        Assert.False(t.ShouldReport("Submit gagal", T0 + TimeSpan.FromSeconds(2), out _));
        Assert.True(t.ShouldReport("Submit gagal", T0 + TimeSpan.FromSeconds(11), out int suppressed));
        Assert.Equal(2, suppressed);
    }

    [Fact]
    public void DifferentMessage_IsReportedImmediately()
    {
        var t = new ErrorThrottle(TimeSpan.FromSeconds(10));
        t.ShouldReport("Submit gagal", T0, out _);
        Assert.True(t.ShouldReport("Hal lain", T0 + TimeSpan.FromSeconds(1), out _));
    }
}
