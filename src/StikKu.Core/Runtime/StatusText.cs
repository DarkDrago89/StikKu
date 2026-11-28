using StikKu.Core.Profiles;

namespace StikKu.Core.Runtime;

/// <summary>Satu kalimat status sesi untuk jendela utama, mis. "Palworld · Stik X virtual aktif".</summary>
public static class StatusText
{
    public static string Describe(SessionStatus s)
    {
        if (!s.Enabled)
            return "StikKu dinonaktifkan";

        var text = s switch
        {
            { VirtualPadUnavailable: true } => "ViGEmBus belum terpasang: Stik X/D tidak tersedia",
            { Passthrough: true } => "Lewati otomatis: game membaca stik asli",
            // Stik virtual yang dipertahankan saat alt-tab tidak mengubah mode profil.
            { Output: OutputKind.KeyboardMouse } => "Keyboard + Mouse aktif",
            { Output: OutputKind.Off } => "Mati: StikKu tidak mengirim apa pun",
            { PluggedPad: OutputKind.Xbox360 } => "Stik X virtual aktif",
            { PluggedPad: OutputKind.DualShock4 } => "Stik D virtual aktif",
            _ => "Menyiapkan stik virtual…",
        };
        return $"{s.ProfileName} · {text}";
    }
}
