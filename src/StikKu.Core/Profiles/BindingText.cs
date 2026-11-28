using StikKu.Core.Input;
using StikKu.Core.Output;

namespace StikKu.Core.Profiles;

/// <summary>Teks bahasa Indonesia untuk tabel pemetaan.</summary>
public static class BindingText
{
    public static string SourceLabel(Source s) => s switch
    {
        Source.South => "A (bawah)",
        Source.East => "B (kanan)",
        Source.West => "X (kiri)",
        Source.North => "Y (atas)",
        Source.LeftShoulder => "LB",
        Source.RightShoulder => "RB",
        Source.LeftTrigger => "LT",
        Source.RightTrigger => "RT",
        Source.Back => "Back",
        Source.Start => "Start",
        Source.Guide => "Guide",
        Source.LeftStickClick => "Klik analog kiri",
        Source.RightStickClick => "Klik analog kanan",
        Source.DPadUp => "D-pad atas",
        Source.DPadDown => "D-pad bawah",
        Source.DPadLeft => "D-pad kiri",
        Source.DPadRight => "D-pad kanan",
        Source.Misc1 => "Misc (Share/Capture)",
        Source.LeftStick => "Analog kiri",
        Source.RightStick => "Analog kanan",
        _ => s.ToString(),
    };

    public static string Describe(BindingTarget? t) => t switch
    {
        null => "(tidak ada)",
        PadButtonTarget pb => PadButtonLabel(pb.Button),
        PadTriggerTarget pt => pt.Trigger == PadTrigger.Left ? "LT" : "RT",
        PadStickTarget ps => ps.Stick == PadStick.Left ? "Analog kiri" : "Analog kanan",
        KeyTarget k => k.Keys,
        MouseButtonTarget mb => OutputDescriber.MouseButtonLabel(mb.Button),
        StickKeysTarget sk => $"{sk.Up}/{sk.Down}/{sk.Left}/{sk.Right}",
        MouseMoveTarget => "Gerak mouse",
        ScrollTarget => "Scroll",
        _ => t.GetType().Name,
    };

    public static string PadButtonLabel(PadButton b) => b switch
    {
        PadButton.LeftShoulder => "LB",
        PadButton.RightShoulder => "RB",
        PadButton.LeftThumb => "Klik analog kiri (LS)",
        PadButton.RightThumb => "Klik analog kanan (RS)",
        PadButton.DPadUp => "D-pad atas",
        PadButton.DPadDown => "D-pad bawah",
        PadButton.DPadLeft => "D-pad kiri",
        PadButton.DPadRight => "D-pad kanan",
        _ => b.ToString(),
    };
}
