namespace StikKu.Core.Input;

/// <summary>
/// Semua kontrol fisik stik dalam layout terpadu ala Xbox.
/// Nilai 0–15 sengaja sama dengan <c>SDL_GamepadButton</c> supaya konversi dari SDL cukup dengan cast.
/// </summary>
public enum Source
{
    South = 0,
    East,
    West,
    North,
    Back,
    Guide,
    Start,
    LeftStickClick,
    RightStickClick,
    LeftShoulder,
    RightShoulder,
    DPadUp,
    DPadDown,
    DPadLeft,
    DPadRight,
    Misc1,
    LeftTrigger = 16,
    RightTrigger = 17,
    LeftStick = 18,
    RightStick = 19,
}

/// <summary>Jenis sumber: tombol (digital), trigger (analog 0..1), atau analog dua sumbu.</summary>
public enum SourceKind
{
    Button,
    Trigger,
    Stick,
}

public static class SourceExtensions
{
    public static SourceKind Kind(this Source s) => s switch
    {
        >= Source.South and <= Source.Misc1 => SourceKind.Button,
        Source.LeftTrigger or Source.RightTrigger => SourceKind.Trigger,
        Source.LeftStick or Source.RightStick => SourceKind.Stick,
        _ => throw new ArgumentOutOfRangeException(nameof(s), s, "Sumber tidak dikenal."),
    };
}
