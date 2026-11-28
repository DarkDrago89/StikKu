using System.Text.Json;

namespace StikKu.Core.Profiles;

/// <summary>Hasil memuat semua profil; file yang gagal dibaca tercatat di Errors.</summary>
public sealed record ProfileLoadResult(IReadOnlyList<Profile> Profiles, IReadOnlyList<string> Errors);

/// <summary>
/// Menyimpan profil sebagai file JSON di {root}\profiles dan pengaturan di {root}\settings.json.
/// File yang rusak tidak menghentikan app: dilewati dan dilaporkan.
/// </summary>
public sealed class ProfileStore
{
    private readonly string _root;

    public ProfileStore(string rootDirectory) => _root = rootDirectory;

    private string ProfilesDir => Path.Combine(_root, "profiles");
    private string SettingsFile => Path.Combine(_root, "settings.json");

    public ProfileLoadResult LoadAll()
    {
        Directory.CreateDirectory(ProfilesDir);
        var files = Directory.GetFiles(ProfilesDir, "*.json");
        if (files.Length == 0)
        {
            // Pertama kali dijalankan: isi dengan profil bawaan.
            foreach (var p in DefaultProfiles.All())
                Save(p);
            files = Directory.GetFiles(ProfilesDir, "*.json");
        }

        var profiles = new List<Profile>();
        var errors = new List<string>();
        foreach (var file in files)
        {
            try
            {
                profiles.Add(ProfileJson.Deserialize(File.ReadAllText(file)));
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                errors.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }

        profiles.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
        return new ProfileLoadResult(profiles, errors);
    }

    public void Save(Profile p) =>
        WriteAtomic(Path.Combine(ProfilesDir, FileNameFor(p.Name) + ".json"), ProfileJson.Serialize(p));

    public void Delete(string profileName)
    {
        var path = Path.Combine(ProfilesDir, FileNameFor(profileName) + ".json");
        if (File.Exists(path))
            File.Delete(path);
    }

    public AppSettings LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsFile))
                return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile), ProfileJson.Options)
                ?? new AppSettings();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new AppSettings();
        }
    }

    public void SaveSettings(AppSettings s) =>
        WriteAtomic(SettingsFile, JsonSerializer.Serialize(s, ProfileJson.Options));

    /// <summary>Nama profil → nama file yang sah (karakter terlarang diganti '_').</summary>
    public static string FileNameFor(string profileName)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(profileName.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
    }

    // Tulis ke file sementara lalu ganti nama, supaya file lama tidak rusak kalau app mati di tengah jalan.
    private static void WriteAtomic(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, content);
        File.Move(temp, path, overwrite: true);
    }
}
