namespace StikKu.Core.Runtime;

/// <summary>
/// Membatasi log kesalahan yang berulang: pesan yang sama dilaporkan paling sering sekali per interval,
/// beserta jumlah kejadian yang dilewati sejak laporan terakhir.
/// </summary>
public sealed class ErrorThrottle(TimeSpan interval)
{
    private readonly Dictionary<string, (TimeSpan LastReported, int Suppressed)> _seen = [];

    public bool ShouldReport(string key, TimeSpan now, out int suppressed)
    {
        if (_seen.TryGetValue(key, out var entry) && now - entry.LastReported < interval)
        {
            _seen[key] = entry with { Suppressed = entry.Suppressed + 1 };
            suppressed = 0;
            return false;
        }
        suppressed = entry.Suppressed;
        _seen[key] = (now, 0);
        return true;
    }
}
