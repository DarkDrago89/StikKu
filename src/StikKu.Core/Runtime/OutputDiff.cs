using StikKu.Core.Output;

namespace StikKu.Core.Runtime;

/// <summary>
/// Menghitung tombol yang perlu ditekan dan dilepas di antara dua keadaan.
/// Modifier ditekan duluan dan dilepas terakhir, supaya kombinasi seperti Alt+Tab terbaca benar.
/// </summary>
public static class OutputDiff
{
    public static (IReadOnlyList<Key> Press, IReadOnlyList<Key> Release) Keys(
        IReadOnlyCollection<Key> before,
        IReadOnlyCollection<Key> after)
    {
        var press = after.Where(k => !before.Contains(k)).OrderBy(k => k.IsModifier ? 0 : 1).ToList();
        var release = before.Where(k => !after.Contains(k)).OrderBy(k => k.IsModifier ? 1 : 0).ToList();
        return (press, release);
    }
}
