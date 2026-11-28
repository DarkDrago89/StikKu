using StikKu.Core.Input;

namespace StikKu.Core.Profiles;

/// <summary>
/// Aturan "lewati otomatis": kalau stik fisik sudah bertipe sama dengan keluaran profil
/// dan pemetaan pad-nya masih bawaan, game bisa membaca stik asli — stik virtual
/// hanya akan membuat input dobel, jadi tidak dibuat.
/// </summary>
public static class PassthroughRule
{
    public static bool IsSameKind(OutputKind output, PadKind physical) =>
        (output, physical) is (OutputKind.Xbox360, PadKind.XInput) or (OutputKind.DualShock4, PadKind.DirectInput);

    /// <summary>
    /// Binding bertarget pad sama persis dengan identity dan analog memakai pengaturan bawaan.
    /// Binding keyboard/mouse tambahan tidak dihitung.
    /// </summary>
    public static bool IsDefaultPadMapping(Profile p)
    {
        if (p.Sticks != StickPair.Default)
            return false;

        var padBindings = p.Bindings
            .Where(b => b.To is PadButtonTarget or PadTriggerTarget or PadStickTarget)
            .ToHashSet();
        return padBindings.SetEquals(DefaultProfiles.IdentityPadBindings());
    }

    public static bool ShouldPassthrough(Profile p, PadKind? physical) =>
        p.AutoPassthrough
        && physical is { } kind
        && IsSameKind(p.Output, kind)
        && IsDefaultPadMapping(p);
}
