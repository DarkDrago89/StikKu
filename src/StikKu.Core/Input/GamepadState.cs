namespace StikKu.Core.Input;

/// <summary>
/// Potret status stik fisik pada satu saat.
/// Analog bernilai −1..1 dengan Y positif = atas; trigger bernilai 0..1.
/// </summary>
public readonly record struct GamepadState(
    ushort Buttons,
    Vector2 LeftStick,
    Vector2 RightStick,
    float LeftTrigger,
    float RightTrigger)
{
    /// <summary>Stik diam: tidak ada tombol ditekan, analog di tengah.</summary>
    public static GamepadState Neutral => default;

    /// <summary>Bit untuk satu tombol di dalam <see cref="Buttons"/>.</summary>
    public static ushort Bit(Source button)
    {
        if (button.Kind() != SourceKind.Button)
            throw new ArgumentOutOfRangeException(nameof(button), button, "Bukan sumber tombol.");
        return (ushort)(1 << (int)button);
    }

    public bool IsDown(Source button) => (Buttons & Bit(button)) != 0;

    public float Trigger(Source trigger) => trigger switch
    {
        Source.LeftTrigger => LeftTrigger,
        Source.RightTrigger => RightTrigger,
        _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "Bukan sumber trigger."),
    };

    public Vector2 Stick(Source stick) => stick switch
    {
        Source.LeftStick => LeftStick,
        Source.RightStick => RightStick,
        _ => throw new ArgumentOutOfRangeException(nameof(stick), stick, "Bukan sumber analog."),
    };
}
