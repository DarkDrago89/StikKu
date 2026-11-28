namespace StikKu.Core.Profiles;

/// <summary>Bentuk yang dipakai stik untuk aplikasi yang sedang aktif.</summary>
public enum OutputKind
{
    /// <summary>Stik X: Xbox 360 virtual (XInput).</summary>
    Xbox360,

    /// <summary>Stik D: DualShock 4 virtual (terbaca sebagai DirectInput).</summary>
    DualShock4,

    /// <summary>Pengganti keyboard dan mouse.</summary>
    KeyboardMouse,

    /// <summary>StikKu tidak mengirim apa pun; game membaca stik fisik langsung.</summary>
    Off,
}
