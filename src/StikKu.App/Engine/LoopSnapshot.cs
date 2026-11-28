using StikKu.App.Platform;
using StikKu.Core.Input;
using StikKu.Core.Mapping;
using StikKu.Core.Output;
using StikKu.Core.Profiles;
using StikKu.Core.Runtime;

namespace StikKu.App.Engine;

/// <summary>Potret keadaan loop input untuk UI (diperbarui maksimal 60×/detik).</summary>
/// <param name="Unmapped">Joystick yang belum dikenali SDL.</param>
/// <param name="Raw">Data mentah joystick yang sedang direkam wizard Kenali Stik.</param>
public sealed record LoopSnapshot(
    IReadOnlyList<PadInfo> Pads,
    PadInfo? ActivePad,
    GamepadState Input,
    OutputFrame Output,
    SessionStatus Status,
    IReadOnlyList<UnmappedJoystick> Unmapped,
    RawJoystickState? Raw)
{
    public static LoopSnapshot Empty { get; } = new(
        [],
        null,
        GamepadState.Neutral,
        OutputFrame.Empty,
        new SessionStatus(DefaultProfiles.OffName, OutputKind.Off, null, false, false, false, true),
        [],
        null);
}
