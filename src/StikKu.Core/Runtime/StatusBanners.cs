using StikKu.Core.Profiles;

namespace StikKu.Core.Runtime;

/// <summary>Peringatan kuning di jendela utama: hal yang membuat stik tidak bekerja seperti diharapkan.</summary>
public static class StatusBanners
{
    public static IReadOnlyList<string> Compute(
        SessionStatus s, bool foregroundElevated, bool selfElevated, bool profileUsesKeyboardMouse)
    {
        var messages = new List<string>();
        if (s.DoubleInputRisk)
            messages.Add("Game mungkin menerima input dobel dari stik asli dan stik virtual. Sembunyikan stik asli dengan HidHide.");
        if (s.VirtualPadUnavailable)
            messages.Add("Stik X/D virtual tidak bisa dibuat atau terputus. Pastikan ViGEmBus terpasang, lalu tekan Cek lagi.");
        if (foregroundElevated && !selfElevated && profileUsesKeyboardMouse)
            messages.Add("Aplikasi ini berjalan sebagai Administrator. Keyboard/mouse tiruan tidak akan sampai, kecuali StikKu juga dijalankan sebagai Administrator.");
        return messages;
    }

    /// <summary>
    /// Peringatan untuk file profil yang dilewati saat dimuat dan pemetaan profil aktif yang dibuang
    /// (biasanya karena file diedit tangan).
    /// </summary>
    public static IReadOnlyList<string> ProfileProblems(
        IReadOnlyList<string> loadErrors, string activeProfileName, IReadOnlyList<string> activeWarnings)
    {
        var messages = loadErrors.Select(e => $"File profil dilewati karena tidak bisa dibaca: {e}").ToList();
        if (activeWarnings.Count > 0)
        {
            string more = activeWarnings.Count > 1 ? "; …" : "";
            messages.Add($"Profil {activeProfileName}: {activeWarnings.Count} pemetaan dilewati ({activeWarnings[0]}{more}). Periksa dengan tombol Ubah.");
        }
        return messages;
    }

    /// <summary>True bila profil mengirim keyboard/mouse (keluaran KeyboardMouse atau ada target key/mouse).</summary>
    public static bool UsesKeyboardMouse(Profile p) =>
        p.Output == OutputKind.KeyboardMouse
        || p.Bindings.Any(b => b.To is KeyTarget or MouseButtonTarget or StickKeysTarget or MouseMoveTarget or ScrollTarget);
}
