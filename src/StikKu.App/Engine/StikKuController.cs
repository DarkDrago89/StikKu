using System.IO;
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
        LoadErrors = load.Errors;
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

    /// <summary>File profil yang dilewati saat start karena tidak bisa dibaca.</summary>
    public IReadOnlyList<string> LoadErrors { get; }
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
        SortProfiles();
        ProfilesChanged?.Invoke();
        Reselect(force: SameName(ActiveProfileName, updated.Name));
    }

    public IEnumerable<string> Names => _profiles.Select(p => p.Name);

    /// <summary>Buat profil baru dengan preset sesuai keluarannya. null = berhasil, selain itu pesan kesalahan.</summary>
    public string? CreateProfile(string name, OutputKind output)
    {
        var error = ProfileNames.Validate(name, Names, null);
        if (error is not null)
            return error;
        SaveProfile(DefaultProfiles.NewProfile(name.Trim(), output));
        return null;
    }

    public string? RenameProfile(string oldName, string newName)
    {
        if (Find(oldName) is not { } profile)
            return "Profil tidak ditemukan.";
        if (ProfileEdits.IsBuiltInOff(profile))
            return "Profil Mati tidak bisa diganti nama.";
        var error = ProfileNames.Validate(newName, Names, oldName);
        if (error is not null)
            return error;

        var renamed = profile with { Name = newName.Trim() };
        _store.Save(renamed);
        // Kalau hanya huruf besar/kecil yang berubah, file lama = file baru dan tidak boleh dihapus.
        if (!string.Equals(ProfileStore.FileNameFor(oldName), ProfileStore.FileNameFor(renamed.Name), StringComparison.OrdinalIgnoreCase))
            _store.Delete(oldName);
        _profiles[_profiles.IndexOf(profile)] = renamed;
        SortProfiles();

        if (SameName(_settings.FallbackProfile, oldName))
        {
            _settings = _settings with { FallbackProfile = renamed.Name };
            _store.SaveSettings(_settings);
        }
        bool wasActive = SameName(ActiveProfileName, oldName);
        if (wasActive)
            ActiveProfileName = renamed.Name;
        Log.Info($"Profil '{oldName}' diganti nama menjadi '{renamed.Name}'.");
        ProfilesChanged?.Invoke();
        Reselect(force: wasActive);
        return null;
    }

    /// <summary>Duplikat tanpa daftar aplikasi, supaya tidak ada dua profil yang mengklaim .exe yang sama.</summary>
    public string? DuplicateProfile(string name)
    {
        if (Find(name) is not { } source)
            return null;
        var copy = source with { Name = ProfileNames.UniqueCopyName(source.Name, Names), Apps = [] };
        SaveProfile(copy);
        return copy.Name;
    }

    public string? DeleteProfile(string name)
    {
        if (Find(name) is not { } profile)
            return "Profil tidak ditemukan.";
        if (ProfileEdits.IsBuiltInOff(profile))
            return "Profil Mati tidak bisa dihapus.";
        if (SameName(_settings.FallbackProfile, name))
            return "Profil cadangan tidak bisa dihapus. Jadikan profil lain sebagai cadangan dulu.";

        _store.Delete(name);
        _profiles.Remove(profile);
        Log.Info($"Profil '{name}' dihapus.");
        ProfilesChanged?.Invoke();
        Reselect(force: false);
        return null;
    }

    /// <summary>Profil yang dipakai untuk aplikasi tanpa profil sendiri.</summary>
    public void SetFallback(string name)
    {
        _settings = _settings with { FallbackProfile = name };
        _store.SaveSettings(_settings);
        Log.Info($"Profil cadangan: {name}");
        ProfilesChanged?.Invoke();
        Reselect(force: false);
    }

    /// <summary>Wizard Kenali Stik: minta loop menyertakan data mentah joystick ini di snapshot (null = berhenti).</summary>
    public void SetRawCapture(uint? instanceId) => _loop.Post((_, source) => source.RawCaptureId = instanceId);

    /// <summary>Simpan mapping hasil Kenali Stik ke mappings.txt dan langsung pakai.</summary>
    public void AddGamepadMapping(string mapping)
    {
        Directory.CreateDirectory(AppPaths.Root);
        File.AppendAllText(AppPaths.MappingsFile, mapping + Environment.NewLine);
        _loop.Post((_, source) =>
        {
            if (!source.AddMapping(mapping))
                Log.Warn($"Mapping ditolak SDL: {mapping}");
        });
        Log.Info($"Mapping stik ditambahkan: {mapping}");
    }

    /// <summary>Cek ulang ViGEmBus (mis. setelah dipasang) lalu terapkan ulang profil aktif.</summary>
    public void RefreshDrivers()
    {
        _loop.Post((_, _) => _pads.Refresh());
        Reselect(force: true); // dijalankan loop setelah Refresh, sesuai urutan antrean
    }

    public void SetStartWithWindows(bool enabled)
    {
        AutoStart.Set(enabled);
        _settings = _settings with { StartWithWindows = enabled };
        _store.SaveSettings(_settings);
        Log.Info(enabled ? "Jalankan saat Windows mulai: aktif." : "Jalankan saat Windows mulai: mati.");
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

    private Profile? Find(string name) => _profiles.FirstOrDefault(p => SameName(p.Name, name));

    private void SortProfiles() => _profiles.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));

    private static bool SameName(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
