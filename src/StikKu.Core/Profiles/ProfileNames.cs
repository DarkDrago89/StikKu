namespace StikKu.Core.Profiles;

/// <summary>Aturan nama profil (dipakai saat membuat dan mengganti nama).</summary>
public static class ProfileNames
{
    public const int MaxLength = 40;

    /// <summary>
    /// null bila nama sah; selain itu pesan kesalahan untuk ditampilkan.
    /// <paramref name="currentName"/> = nama profil yang sedang diganti namanya (boleh tetap sama).
    /// </summary>
    public static string? Validate(string name, IEnumerable<string> existingNames, string? currentName)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
            return "Nama profil tidak boleh kosong.";
        if (trimmed.Length > MaxLength)
            return $"Nama profil maksimal {MaxLength} karakter.";

        // Bandingkan juga nama file-nya: "Game:1" dan "Game/1" sama-sama menjadi "Game_1.json".
        var file = ProfileStore.FileNameFor(trimmed);
        foreach (var existing in existingNames)
        {
            if (currentName is not null && string.Equals(existing, currentName, StringComparison.OrdinalIgnoreCase))
                continue;
            if (string.Equals(existing, trimmed, StringComparison.OrdinalIgnoreCase)
                || string.Equals(ProfileStore.FileNameFor(existing), file, StringComparison.OrdinalIgnoreCase))
                return "Nama profil sudah dipakai.";
        }
        return null;
    }

    /// <summary>Nama untuk duplikat: "X (salinan)", "X (salinan 2)", … dipotong supaya tetap ≤ 40 karakter.</summary>
    public static string UniqueCopyName(string sourceName, IEnumerable<string> existingNames)
    {
        var existing = existingNames.ToList();
        for (int n = 1; ; n++)
        {
            var suffix = n == 1 ? " (salinan)" : $" (salinan {n})";
            var head = sourceName.Trim();
            if (head.Length + suffix.Length > MaxLength)
                head = head[..(MaxLength - suffix.Length)].TrimEnd();
            var candidate = head + suffix;
            if (Validate(candidate, existing, null) is null)
                return candidate;
        }
    }
}
