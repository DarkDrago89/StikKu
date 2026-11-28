namespace StikKu.Core.Profiles;

/// <summary>Perubahan profil dari UI yang punya aturan sendiri.</summary>
public static class ProfileEdits
{
    /// <summary>
    /// Ganti keluaran profil. Pemetaan ikut disesuaikan bila tidak lagi berlaku:
    /// ke Stik X/D tanpa target pad → identity; ke Keyboard + Mouse dengan target pad
    /// (atau tanpa pemetaan) → preset gaya game. Selain itu pemetaan dipertahankan.
    /// </summary>
    public static Profile ChangeOutput(Profile p, OutputKind output)
    {
        bool hasPadTargets = p.Bindings.Any(b => b.To is PadButtonTarget or PadTriggerTarget or PadStickTarget);
        var bindings = output switch
        {
            OutputKind.Xbox360 or OutputKind.DualShock4 when !hasPadTargets => DefaultProfiles.IdentityPadBindings(),
            OutputKind.KeyboardMouse when hasPadTargets || p.Bindings.Count == 0 => DefaultProfiles.GamePresetBindings(),
            _ => p.Bindings,
        };
        return p with { Output = output, Bindings = bindings };
    }
}
