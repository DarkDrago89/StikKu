namespace StikKu.Core.Profiles;

/// <summary>Pengaturan app (settings.json).</summary>
public sealed record AppSettings(
    string FallbackProfile = DefaultProfiles.OffName,
    bool Enabled = true,
    bool StartWithWindows = false);
