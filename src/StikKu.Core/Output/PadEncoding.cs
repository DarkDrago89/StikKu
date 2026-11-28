namespace StikKu.Core.Output;

/// <summary>Arah D-pad DualShock 4 (satu nilai, bukan empat tombol terpisah).</summary>
public enum Ds4DPad
{
    None,
    North,
    NorthEast,
    East,
    SouthEast,
    South,
    SouthWest,
    West,
    NorthWest,
}

/// <summary>
/// Mengubah nilai Core (float) ke format laporan stik virtual.
/// Semua fungsi meng-clamp masukan dan membulatkan menjauhi nol.
/// </summary>
public static class PadEncoding
{
    /// <summary>Analog Xbox 360: −32767..32767, Y positif = atas (sama dengan Core).</summary>
    public static short ToThumb(float v) =>
        (short)MathF.Round(Math.Clamp(v, -1f, 1f) * 32767f, MidpointRounding.AwayFromZero);

    /// <summary>Trigger: 0..255.</summary>
    public static byte ToTrigger(float v) =>
        (byte)MathF.Round(Math.Clamp(v, 0f, 1f) * 255f, MidpointRounding.AwayFromZero);

    /// <summary>Sumbu X DualShock 4: 0 = kiri, 128 = tengah, 255 = kanan.</summary>
    public static byte ToDs4AxisX(float x) =>
        (byte)MathF.Round((Math.Clamp(x, -1f, 1f) + 1f) * 127.5f, MidpointRounding.AwayFromZero);

    /// <summary>Sumbu Y DualShock 4: 0 = atas, 255 = bawah (kebalikan dari Core).</summary>
    public static byte ToDs4AxisY(float y) =>
        (byte)MathF.Round((1f - Math.Clamp(y, -1f, 1f)) * 127.5f, MidpointRounding.AwayFromZero);

    public static Ds4DPad ToDs4DPad(bool up, bool down, bool left, bool right)
    {
        // Arah yang berlawanan saling meniadakan, seperti D-pad fisik yang ditekan dua sisi.
        int y = (up ? 1 : 0) - (down ? 1 : 0);
        int x = (right ? 1 : 0) - (left ? 1 : 0);
        return (x, y) switch
        {
            (0, 1) => Ds4DPad.North,
            (1, 1) => Ds4DPad.NorthEast,
            (1, 0) => Ds4DPad.East,
            (1, -1) => Ds4DPad.SouthEast,
            (0, -1) => Ds4DPad.South,
            (-1, -1) => Ds4DPad.SouthWest,
            (-1, 0) => Ds4DPad.West,
            (-1, 1) => Ds4DPad.NorthWest,
            _ => Ds4DPad.None,
        };
    }
}
