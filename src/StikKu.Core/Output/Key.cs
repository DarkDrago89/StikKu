namespace StikKu.Core.Output;

/// <summary>
/// Satu tombol keyboard sebagai scancode Set 1 (yang dibaca game), bukan virtual-key.
/// <paramref name="Extended"/> = tombol dengan awalan E0, misalnya panah dan Ctrl kanan.
/// </summary>
public readonly record struct Key(ushort ScanCode, bool Extended)
{
    /// <summary>Shift, Ctrl, Alt, dan Win (kiri maupun kanan).</summary>
    public bool IsModifier => ScanCode switch
    {
        0x2A or 0x36 => !Extended, // Shift kiri/kanan
        0x1D or 0x38 => true,      // Ctrl/Alt: kiri biasa, kanan extended
        0x5B or 0x5C => Extended,  // Win kiri/kanan
        _ => false,
    };
}
