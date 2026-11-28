namespace StikKu.Core.Mapping;

/// <summary>Arah yang sedang "ditekan" oleh analog (untuk analog → tombol, mis. WASD).</summary>
public readonly record struct Directions(bool Up, bool Down, bool Left, bool Right);

public static class StickDirections
{
    /// <summary>
    /// 8 arah: tiap sumbu dibandingkan ambang sendiri-sendiri, jadi diagonal menekan dua tombol.
    /// 4 arah (diagonals = false): hanya sumbu yang paling jauh didorong, supaya W dan D tidak tertekan bersamaan.
    /// </summary>
    public static Directions From(Vector2 v, float threshold, bool diagonals)
    {
        if (!diagonals)
        {
            // Sumbu lain dinolkan; yang tersisa tetap harus melewati ambang.
            v = MathF.Abs(v.X) >= MathF.Abs(v.Y) ? new Vector2(v.X, 0f) : new Vector2(0f, v.Y);
        }

        return new Directions(
            Up: v.Y >= threshold,
            Down: v.Y <= -threshold,
            Left: v.X <= -threshold,
            Right: v.X >= threshold);
    }
}
