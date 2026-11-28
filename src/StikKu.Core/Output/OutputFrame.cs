namespace StikKu.Core.Output;

/// <summary>
/// Hasil pemetaan satu tick: apa yang seharusnya sedang terjadi saat ini.
/// HeldKeys dan HeldMouseButtons adalah keadaan "sedang ditahan", bukan event;
/// MouseDx/Dy dan Wheel adalah gerakan selama tick ini (sudah dibulatkan ke integer).
/// </summary>
public sealed record OutputFrame(
    PadState? Pad,
    IReadOnlyCollection<Key> HeldKeys,
    IReadOnlyCollection<MouseButton> HeldMouseButtons,
    int MouseDx,
    int MouseDy,
    int WheelV,
    int WheelH)
{
    /// <summary>Tidak ada keluaran apa pun (profil Mati).</summary>
    public static OutputFrame Empty { get; } = new(null, [], [], 0, 0, 0, 0);
}
