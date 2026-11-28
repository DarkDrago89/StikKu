using StikKu.App.Platform;
using StikKu.Core.Input;
using StikKu.Core.Output;
using StikKu.Core.Profiles;
using StikKu.Core.Runtime;

namespace StikKu.App.Engine;

/// <summary>Potret keadaan loop input untuk UI (diperbarui maksimal 60×/detik).</summary>
public sealed record LoopSnapshot(
    IReadOnlyList<PadInfo> Pads,
    PadInfo? ActivePad,
    GamepadState Input,
    OutputFrame Output,
    SessionStatus Status)
{
    public static LoopSnapshot Empty { get; } = new(
        [],
        null,
        GamepadState.Neutral,
        OutputFrame.Empty,
        new SessionStatus(DefaultProfiles.OffName, OutputKind.Off, null, false, false, false, true));
}
