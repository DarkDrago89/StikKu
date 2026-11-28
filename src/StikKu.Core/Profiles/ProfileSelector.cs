namespace StikKu.Core.Profiles;

/// <summary>Memilih profil untuk aplikasi yang sedang aktif.</summary>
public static class ProfileSelector
{
    /// <summary>
    /// Profil pertama yang Apps-nya memuat <paramref name="exeName"/> (tanpa peduli huruf besar/kecil).
    /// Kalau tidak ada yang cocok, atau exeName kosong, pakai profil bernama <paramref name="fallbackName"/>;
    /// kalau profil cadangan itu pun tidak ada, pakai <see cref="DefaultProfiles.Off"/>.
    /// </summary>
    public static Profile Select(IReadOnlyList<Profile> profiles, string? exeName, string fallbackName)
    {
        if (!string.IsNullOrWhiteSpace(exeName))
        {
            var match = profiles.FirstOrDefault(p =>
                p.Apps.Any(app => string.Equals(app, exeName, StringComparison.OrdinalIgnoreCase)));
            if (match is not null)
                return match;
        }

        return profiles.FirstOrDefault(p => string.Equals(p.Name, fallbackName, StringComparison.OrdinalIgnoreCase))
            ?? DefaultProfiles.Off();
    }
}
