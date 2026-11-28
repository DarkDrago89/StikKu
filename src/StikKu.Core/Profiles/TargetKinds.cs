using StikKu.Core.Input;
using StikKu.Core.Output;

namespace StikKu.Core.Profiles;

/// <summary>Jenis tujuan pemetaan yang bisa dipilih di editor.</summary>
public enum TargetKind
{
    None,
    PadButton,
    PadTrigger,
    PadStick,
    Key,
    MouseButton,
    StickKeys,
    MouseMove,
    Scroll,
}

public static class TargetKinds
{
    /// <summary>Jenis yang sah untuk satu jenis sumber; target pad hanya untuk profil Stik X/D.</summary>
    public static IReadOnlyList<TargetKind> For(SourceKind source, OutputKind output)
    {
        bool pad = output is OutputKind.Xbox360 or OutputKind.DualShock4;
        var kinds = new List<TargetKind> { TargetKind.None };
        switch (source)
        {
            case SourceKind.Button:
                if (pad) kinds.AddRange([TargetKind.PadButton, TargetKind.PadTrigger]);
                kinds.AddRange([TargetKind.Key, TargetKind.MouseButton]);
                break;
            case SourceKind.Trigger:
                if (pad) kinds.AddRange([TargetKind.PadTrigger, TargetKind.PadButton]);
                kinds.AddRange([TargetKind.Key, TargetKind.MouseButton]);
                break;
            case SourceKind.Stick:
                if (pad) kinds.Add(TargetKind.PadStick);
                kinds.AddRange([TargetKind.StickKeys, TargetKind.MouseMove, TargetKind.Scroll]);
                break;
        }
        return kinds;
    }

    public static TargetKind KindOf(BindingTarget? t) => t switch
    {
        null => TargetKind.None,
        PadButtonTarget => TargetKind.PadButton,
        PadTriggerTarget => TargetKind.PadTrigger,
        PadStickTarget => TargetKind.PadStick,
        KeyTarget => TargetKind.Key,
        MouseButtonTarget => TargetKind.MouseButton,
        StickKeysTarget => TargetKind.StickKeys,
        MouseMoveTarget => TargetKind.MouseMove,
        ScrollTarget => TargetKind.Scroll,
        _ => TargetKind.None,
    };

    /// <summary>Nilai awal saat jenis dipilih di editor.</summary>
    public static BindingTarget DefaultTarget(TargetKind kind) => kind switch
    {
        TargetKind.PadButton => new PadButtonTarget(PadButton.A),
        TargetKind.PadTrigger => new PadTriggerTarget(PadTrigger.Left),
        TargetKind.PadStick => new PadStickTarget(PadStick.Left),
        TargetKind.Key => new KeyTarget("Space"),
        TargetKind.MouseButton => new MouseButtonTarget(MouseButton.Left),
        TargetKind.StickKeys => new StickKeysTarget("W", "S", "A", "D"),
        TargetKind.MouseMove => new MouseMoveTarget(),
        TargetKind.Scroll => new ScrollTarget(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Tidak ada target bawaan untuk None."),
    };

    public static string Label(TargetKind kind) => kind switch
    {
        TargetKind.None => "(tidak ada)",
        TargetKind.PadButton => "Tombol stik virtual",
        TargetKind.PadTrigger => "Trigger stik virtual",
        TargetKind.PadStick => "Analog stik virtual",
        TargetKind.Key => "Tombol keyboard",
        TargetKind.MouseButton => "Tombol mouse",
        TargetKind.StickKeys => "Tombol arah (mis. WASD)",
        TargetKind.MouseMove => "Gerak mouse",
        TargetKind.Scroll => "Scroll",
        _ => kind.ToString(),
    };
}
