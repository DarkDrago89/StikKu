using StikKu.App.Platform;
using StikKu.Core.Profiles;

namespace StikKu.App.Engine;

/// <summary>
/// Penghubung antara profil (disk), jendela aktif, dan loop input. Dipakai dari thread UI saja;
/// semua perintah ke loop dikirim lewat InputLoop.Post.
/// </summary>
public sealed class StikKuController : IDisposable
{
    private readonly ProfileStore _store;
    private readonly ViGEmPadFactory _pads = new();
    private readonly InputLoop _loop;
    private readonly List<Profile> _profiles;
    private AppSettings _settings;

    public StikKuController(ProfileStore store)
    {
        _store = store;
        var load = store.LoadAll();
        foreach (var error in load.Errors)
            Log.Warn($"Profil dilewati: {error}");
        _profiles = load.Profiles.Select(p =>
        {
            var normalized = ProfileEdits.Normalize(p);
            if (!ReferenceEquals(normalized, p))
            {
                store.Save(normalized);
                Log.Info($"Profil '{p.Name}' dikembalikan ke keluaran Mati.");
            }
            return normalized;
        }).ToList();
        _settings = store.LoadSettings();
        _loop = new InputLoop(_pads, new SendInputInjector());
    }

    public IReadOnlyList<Profile> Profiles => _profiles;
    public AppSettings Settings => _settings;
    public string? ActiveProfileName { get; private set; }
    public int? ActiveProcessId { get; private set; }

    /// <summary>Aplikasi luar terakhir yang aktif.</summary>
    public ForegroundApp? Foreground { get; private set; }

    public LoopSnapshot Snapshot => _loop.Snapshot;

    /// <summary>Daftar atau isi profil berubah.</summary>
    public event Action? ProfilesChanged;

    /// <summary>Profil aktif atau status nyala/mati berubah.</summary>
    public event Action? ActiveProfileChanged;

    public void Start()
    {
        _loop.Start();
        var enabled = _settings.Enabled;
        _loop.Post((session, _) => session.SetEnabled(enabled));
    }

    public void OnForegroundChanged(ForegroundApp? app)
    {
        Foreground = app;
        Reselect(force: false);
    }

    /// <summary>Simpan perubahan satu profil dan terapkan langsung bila profil itu sedang aktif.</summary>
    public void SaveProfile(Profile updated)
    {
        _store.Save(updated);
        var index = _profiles.FindIndex(p => SameName(p.Name, updated.Name));
        if (index >= 0)
            _profiles[index] = updated;
        else
            _profiles.Add(updated);
        _profiles.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
        ProfilesChanged?.Invoke();
        Reselect(force: SameName(ActiveProfileName, updated.Name));
    }

    public void SetEnabled(bool enabled)
    {
        _settings = _settings with { Enabled = enabled };
        _store.SaveSettings(_settings);
        _loop.Post((session, _) => session.SetEnabled(enabled));
        Log.Info(enabled ? "StikKu diaktifkan." : "StikKu dinonaktifkan.");
        ActiveProfileChanged?.Invoke();
    }

    /// <summary>null = otomatis (stik yang terakhir dipakai).</summary>
    public void SelectPad(uint? instanceId) => _loop.Post((_, source) => source.SelectPad(instanceId));

    /// <summary>Lepaskan semua tombol yang ditahan (dipakai saat ada kesalahan).</summary>
    public void ReleaseAll() => _loop.Post((session, _) => session.ReleaseAll());

    public void Dispose()
    {
        _loop.Dispose();
        _pads.Dispose();
    }

    // Pilih profil untuk aplikasi luar terakhir; force = kirim ulang walau profilnya sama (isinya berubah).
    private void Reselect(bool force)
    {
        var profile = ProfileSelector.Select(_profiles, Foreground?.ExeName, _settings.FallbackProfile);
        var pid = Foreground?.ProcessId;
        if (!force && SameName(ActiveProfileName, profile.Name) && ActiveProcessId == pid)
            return;

        ActiveProfileName = profile.Name;
        ActiveProcessId = pid;
        _loop.Post((session, _) => session.SetProfile(profile, pid));
        Log.Info($"Profil aktif: {profile.Name}{(Foreground?.ExeName is { } exe ? $" ({exe})" : "")}");
        ActiveProfileChanged?.Invoke();
    }

    private static bool SameName(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
