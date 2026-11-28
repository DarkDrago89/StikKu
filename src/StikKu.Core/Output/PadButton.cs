namespace StikKu.Core.Output;

/// <summary>
/// Tombol stik virtual. Namanya memakai istilah Xbox untuk kedua jenis keluaran;
/// untuk DualShock 4 diterjemahkan ke ✕/○/□/△, L1/R1, dan seterusnya.
/// </summary>
public enum PadButton
{
    A,
    B,
    X,
    Y,
    LeftShoulder,
    RightShoulder,
    Back,
    Start,
    Guide,
    LeftThumb,
    RightThumb,
    DPadUp,
    DPadDown,
    DPadLeft,
    DPadRight,
}

/// <summary>Trigger stik virtual (LT/RT).</summary>
public enum PadTrigger
{
    Left,
    Right,
}

/// <summary>Analog stik virtual.</summary>
public enum PadStick
{
    Left,
    Right,
}
