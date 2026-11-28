using StikKu.Core.Output;
using StikKu.Core.Profiles;

namespace StikKu.Core.Runtime;

/// <summary>
/// Stik virtual yang sudah "dicolokkan". Dispose = mencabutnya.
/// Implementasi aslinya memakai ViGEmBus (lihat StikKu.App).
/// </summary>
public interface IVirtualPad : IDisposable
{
    /// <summary>Xbox360 atau DualShock4.</summary>
    OutputKind Kind { get; }

    /// <summary>Slot XInput (0–3) untuk Stik X, bila sudah diketahui; null untuk Stik D.</summary>
    int? XInputSlot { get; }

    void Submit(PadState state);

    /// <summary>Game meminta getaran: motor besar dan motor kecil, masing-masing 0..1.</summary>
    event Action<float, float>? Rumble;
}

public interface IVirtualPadFactory
{
    /// <summary>False bila driver (ViGEmBus) tidak terpasang.</summary>
    bool IsAvailable { get; }

    IVirtualPad Create(OutputKind kind);
}
