using System.Text.Json;
using System.Text.Json.Serialization;

namespace StikKu.Core.Profiles;

/// <summary>
/// Format file profil (JSON). Dirancang tahan terhadap file yang diedit tangan:
/// properti "type" boleh di mana saja, huruf besar/kecil diabaikan, dan bagian
/// opsional yang hilang diisi nilai bawaan.
/// </summary>
public static class ProfileJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        AllowOutOfOrderMetadataProperties = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(Profile p) => JsonSerializer.Serialize(p, Options);

    /// <summary>Membaca profil; semua bentuk kegagalan dilaporkan sebagai <see cref="JsonException"/>.</summary>
    public static Profile Deserialize(string json)
    {
        Profile? p;
        try
        {
            p = JsonSerializer.Deserialize<Profile>(json, Options);
        }
        catch (JsonException)
        {
            throw;
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            // Mis. "type" yang tidak dikenal membuat STJ mencoba membuat kelas abstrak.
            throw new JsonException(ex.Message, ex);
        }

        if (p is null)
            throw new JsonException("File profil kosong.");
        if (string.IsNullOrWhiteSpace(p.Name))
            throw new JsonException("Profil tidak punya nama.");

        // Bagian opsional yang hilang (bernilai null) diganti nilai bawaan.
        var sticks = p.Sticks is null
            ? StickPair.Default
            : new StickPair(p.Sticks.Left ?? StickSettings.Default, p.Sticks.Right ?? StickSettings.Default);
        return p with
        {
            Apps = p.Apps ?? [],
            Sticks = sticks,
            Bindings = (p.Bindings ?? []).Where(b => b?.To is not null).ToList(),
        };
    }
}
