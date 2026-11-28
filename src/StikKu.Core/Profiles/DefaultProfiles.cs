using StikKu.Core.Input;
using StikKu.Core.Output;

namespace StikKu.Core.Profiles;

/// <summary>Profil dan preset bawaan, sesuai spec §8.</summary>
public static class DefaultProfiles
{
    public const string OffName = "Mati";

    /// <summary>Setiap kontrol fisik ke kontrol stik virtual yang sama posisinya (19 binding).</summary>
    public static IReadOnlyList<Binding> IdentityPadBindings() =>
    [
        new(Source.South, new PadButtonTarget(PadButton.A)),
        new(Source.East, new PadButtonTarget(PadButton.B)),
        new(Source.West, new PadButtonTarget(PadButton.X)),
        new(Source.North, new PadButtonTarget(PadButton.Y)),
        new(Source.Back, new PadButtonTarget(PadButton.Back)),
        new(Source.Guide, new PadButtonTarget(PadButton.Guide)),
        new(Source.Start, new PadButtonTarget(PadButton.Start)),
        new(Source.LeftStickClick, new PadButtonTarget(PadButton.LeftThumb)),
        new(Source.RightStickClick, new PadButtonTarget(PadButton.RightThumb)),
        new(Source.LeftShoulder, new PadButtonTarget(PadButton.LeftShoulder)),
        new(Source.RightShoulder, new PadButtonTarget(PadButton.RightShoulder)),
        new(Source.DPadUp, new PadButtonTarget(PadButton.DPadUp)),
        new(Source.DPadDown, new PadButtonTarget(PadButton.DPadDown)),
        new(Source.DPadLeft, new PadButtonTarget(PadButton.DPadLeft)),
        new(Source.DPadRight, new PadButtonTarget(PadButton.DPadRight)),
        new(Source.LeftTrigger, new PadTriggerTarget(PadTrigger.Left)),
        new(Source.RightTrigger, new PadTriggerTarget(PadTrigger.Right)),
        new(Source.LeftStick, new PadStickTarget(PadStick.Left)),
        new(Source.RightStick, new PadStickTarget(PadStick.Right)),
    ];

    /// <summary>Preset awal profil Keyboard + Mouse baru, bergaya game PC (16 binding).</summary>
    public static IReadOnlyList<Binding> GamePresetBindings() =>
    [
        new(Source.LeftStick, new StickKeysTarget("W", "S", "A", "D")),
        new(Source.RightStick, new MouseMoveTarget()),
        new(Source.South, new KeyTarget("Space")),
        new(Source.West, new KeyTarget("E")),
        new(Source.North, new KeyTarget("R")),
        new(Source.LeftShoulder, new KeyTarget("Q")),
        new(Source.RightShoulder, new KeyTarget("F")),
        new(Source.LeftTrigger, new MouseButtonTarget(MouseButton.Right)),
        new(Source.RightTrigger, new MouseButtonTarget(MouseButton.Left)),
        new(Source.LeftStickClick, new KeyTarget("Shift")),
        new(Source.DPadUp, new KeyTarget("1")),
        new(Source.DPadRight, new KeyTarget("2")),
        new(Source.DPadDown, new KeyTarget("3")),
        new(Source.DPadLeft, new KeyTarget("4")),
        new(Source.Start, new KeyTarget("Escape")),
        new(Source.Back, new KeyTarget("Tab")),
    ];

    /// <summary>Preset untuk desktop: analog jadi mouse dan scroll (10 binding).</summary>
    public static IReadOnlyList<Binding> DesktopBindings() =>
    [
        new(Source.LeftStick, new MouseMoveTarget(1200f)),
        new(Source.RightStick, new ScrollTarget()),
        new(Source.South, new MouseButtonTarget(MouseButton.Left)),
        new(Source.East, new MouseButtonTarget(MouseButton.Right)),
        new(Source.DPadUp, new KeyTarget("Up")),
        new(Source.DPadDown, new KeyTarget("Down")),
        new(Source.DPadLeft, new KeyTarget("Left")),
        new(Source.DPadRight, new KeyTarget("Right")),
        new(Source.Start, new KeyTarget("Enter")),
        new(Source.Back, new KeyTarget("Escape")),
    ];

    public static Profile Palworld() => new(
        "Palworld", ["Palworld-WinGDK-Shipping.exe"], OutputKind.Xbox360, true, StickPair.Default, IdentityPadBindings());

    public static Profile Desktop() => new(
        "Desktop", ["explorer.exe"], OutputKind.KeyboardMouse, true, StickPair.Default, DesktopBindings());

    public static Profile Off() => new(OffName, [], OutputKind.Off, true, StickPair.Default, []);

    public static IReadOnlyList<Profile> All() => [Palworld(), Desktop(), Off()];

    /// <summary>Profil baru dengan preset yang cocok untuk keluarannya.</summary>
    public static Profile NewProfile(string name, OutputKind output) => new(
        name,
        [],
        output,
        true,
        StickPair.Default,
        output switch
        {
            OutputKind.Xbox360 or OutputKind.DualShock4 => IdentityPadBindings(),
            OutputKind.KeyboardMouse => GamePresetBindings(),
            _ => [],
        });
}
