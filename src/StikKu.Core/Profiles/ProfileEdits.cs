namespace StikKu.Core.Profiles;

/// <summary>Perubahan profil dari UI yang punya aturan sendiri.</summary>
public static class ProfileEdits
{
    /// <summary>
    /// Profil bawaan "Mati" dipakai untuk semua aplikasi tanpa profil, jadi keluarannya tidak boleh
    /// diubah dari editor; mengubahnya akan memengaruhi setiap aplikasi tanpa disadari.
    /// </summary>
    public static bool CanChangeOutput(Profile p) => !IsBuiltInOff(p);

    /// <summary>Profil bawaan "Mati": jaring pengaman yang tidak bisa diubah keluarannya, diganti nama, atau dihapus.</summary>
    public static bool IsBuiltInOff(Profile p) =>
        string.Equals(p.Name, DefaultProfiles.OffName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Satu target per sumber: binding lama untuk sumber itu diganti; null = hapus.</summary>
    public static Profile SetBinding(Profile p, Input.Source source, BindingTarget? target)
    {
        var bindings = p.Bindings.Where(b => b.From != source).ToList();
        if (target is not null)
            bindings.Add(new Binding(source, target));
        return p with { Bindings = bindings };
    }

    /// <summary>Profil "Mati" yang keluarannya bukan Off dikembalikan ke Off; profil lain tidak diubah.</summary>
    public static Profile Normalize(Profile p) =>
        !CanChangeOutput(p) && p.Output != OutputKind.Off ? p with { Output = OutputKind.Off } : p;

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
