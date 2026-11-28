using StikKu.Core.Profiles;

namespace StikKu.Core.Output;

/// <summary>Teks ringkas untuk "Tes langsung": apa yang sedang dikirim StikKu.</summary>
public static class OutputDescriber
{
    private static readonly (PadButton Button, string Label)[] PadLabels =
    [
        (PadButton.A, "A"), (PadButton.B, "B"), (PadButton.X, "X"), (PadButton.Y, "Y"),
        (PadButton.LeftShoulder, "LB"), (PadButton.RightShoulder, "RB"),
        (PadButton.Back, "Back"), (PadButton.Start, "Start"), (PadButton.Guide, "Guide"),
        (PadButton.LeftThumb, "LS"), (PadButton.RightThumb, "RS"),
        (PadButton.DPadUp, "D-pad atas"), (PadButton.DPadDown, "D-pad bawah"),
        (PadButton.DPadLeft, "D-pad kiri"), (PadButton.DPadRight, "D-pad kanan"),
    ];

    public static string Describe(OutputFrame frame, OutputKind output) => output switch
    {
        OutputKind.Off => "Mati: StikKu tidak mengirim apa pun",
        OutputKind.Xbox360 => DescribePad("Stik X", frame.Pad ?? PadState.Neutral),
        OutputKind.DualShock4 => DescribePad("Stik D", frame.Pad ?? PadState.Neutral),
        _ => DescribeKeyboardMouse(frame),
    };

    public static string MouseButtonLabel(MouseButton b) => b switch
    {
        MouseButton.Left => "Klik kiri",
        MouseButton.Right => "Klik kanan",
        MouseButton.Middle => "Klik tengah",
        MouseButton.X1 => "Tombol samping 1",
        MouseButton.X2 => "Tombol samping 2",
        _ => b.ToString(),
    };

    private static string DescribePad(string prefix, PadState pad)
    {
        var parts = new List<string>();
        var buttons = PadLabels.Where(x => pad.IsDown(x.Button)).Select(x => x.Label).ToList();
        if (buttons.Count > 0)
            parts.Add(string.Join(", ", buttons));
        if (pad.LeftTrigger > 0.05f)
            parts.Add($"LT {Percent(pad.LeftTrigger)}%");
        if (pad.RightTrigger > 0.05f)
            parts.Add($"RT {Percent(pad.RightTrigger)}%");
        return $"{prefix}: {(parts.Count > 0 ? string.Join(" · ", parts) : "(diam)")}";
    }

    private static string DescribeKeyboardMouse(OutputFrame f)
    {
        var parts = new List<string>();
        if (f.HeldKeys.Count > 0)
            parts.Add("Keyboard: " + string.Join(", ", f.HeldKeys.Select(KeyNames.NameOf)));

        var mouse = f.HeldMouseButtons.Select(MouseButtonLabel).ToList();
        if (f.MouseDx != 0 || f.MouseDy != 0)
            mouse.Add("kursor bergerak");
        if (f.WheelV != 0 || f.WheelH != 0)
            mouse.Add("scroll");
        if (mouse.Count > 0)
            parts.Add("Mouse: " + string.Join(", ", mouse));

        return parts.Count > 0 ? string.Join(" · ", parts) : "Keyboard + Mouse: (diam)";
    }

    private static int Percent(float v) => (int)MathF.Round(v * 100f, MidpointRounding.AwayFromZero);
}
