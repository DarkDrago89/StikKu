namespace StikKu.Core.Output;

/// <summary>
/// Status yang dikirim ke stik virtual. Konvensinya sama dengan GamepadState:
/// analog −1..1 dengan Y positif = atas, trigger 0..1.
/// </summary>
public readonly record struct PadState(
    ushort Buttons,
    Vector2 LeftStick,
    Vector2 RightStick,
    float LeftTrigger,
    float RightTrigger)
{
    /// <summary>Stik virtual diam: semua tombol lepas, analog di tengah.</summary>
    public static PadState Neutral => default;

    public static ushort Bit(PadButton b) => (ushort)(1 << (int)b);

    public bool IsDown(PadButton b) => (Buttons & Bit(b)) != 0;
}
