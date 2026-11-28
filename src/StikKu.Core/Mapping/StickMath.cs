using StikKu.Core.Profiles;

namespace StikKu.Core.Mapping;

/// <summary>
/// Matematika analog: deadzone, kurva respons, dan pembalik sumbu.
/// Masukan dan keluaran memakai konvensi Core: −1..1, Y positif = atas.
/// </summary>
public static class StickMath
{
    /// <summary>
    /// Deadzone radial: simpangan sampai <paramref name="inner"/> dianggap diam,
    /// simpangan di atas <paramref name="outer"/> dianggap penuh (magnitudo 1),
    /// dan arah dorongan tidak boleh berubah.
    /// </summary>
    public static Vector2 ApplyRadialDeadzone(Vector2 raw, float inner, float outer)
    {
        var magnitude = raw.Length();
        if (magnitude <= inner || magnitude <= 0f)
            return Vector2.Zero;

        // Petakan rentang [inner, outer] ke [0, 1] supaya tidak ada lompatan
        // dari 0 ke `inner` tepat di batas deadzone; di atas `outer` = penuh.
        var range = MathF.Max(outer - inner, 1e-6f);
        var scaled = MathF.Min((magnitude - inner) / range, 1f);
        return raw / magnitude * scaled;
    }

    /// <summary>Kurva respons: magnitudo dipangkatkan <paramref name="exponent"/>, arah tetap.</summary>
    public static Vector2 ApplyCurve(Vector2 v, float exponent)
    {
        var magnitude = v.Length();
        if (magnitude <= 0f)
            return Vector2.Zero;

        var curved = MathF.Pow(MathF.Min(magnitude, 1f), exponent);
        return v / magnitude * curved;
    }

    /// <summary>Urutan pemrosesan satu analog: deadzone → kurva → balik X → balik Y.</summary>
    public static Vector2 Process(Vector2 raw, StickSettings s)
    {
        var v = ApplyCurve(ApplyRadialDeadzone(raw, s.InnerDeadzone, s.OuterDeadzone), s.Curve);
        if (s.InvertX) v.X = -v.X;
        if (s.InvertY) v.Y = -v.Y;
        return v;
    }
}
