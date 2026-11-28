using StikKu.Core.Profiles;

namespace StikKu.Core.Runtime;

/// <summary>Ringkasan keadaan sesi untuk UI dan tray.</summary>
/// <param name="PluggedPad">Jenis stik virtual yang sedang tercolok, atau null.</param>
/// <param name="Passthrough">Lewati otomatis aktif: game membaca stik asli.</param>
/// <param name="DoubleInputRisk">Stik virtual tercolok dan stik fisik sejenis: game bisa melihat dua stik.</param>
/// <param name="VirtualPadUnavailable">Profil butuh stik virtual tetapi driver tidak tersedia atau menolak.</param>
public sealed record SessionStatus(
    string ProfileName,
    OutputKind Output,
    OutputKind? PluggedPad,
    bool Passthrough,
    bool DoubleInputRisk,
    bool VirtualPadUnavailable,
    bool Enabled);
