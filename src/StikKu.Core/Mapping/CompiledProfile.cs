using StikKu.Core.Input;
using StikKu.Core.Output;
using StikKu.Core.Profiles;

namespace StikKu.Core.Mapping;

/// <summary>
/// Profil yang sudah divalidasi dan siap dipakai di loop input:
/// chord sudah diparse, binding yang tidak sah sudah dibuang (alasannya ada di Warnings).
/// Objek ini tidak berubah setelah dibuat, jadi aman ditukar antar-thread.
/// </summary>
public sealed class CompiledProfile
{
    private CompiledProfile(Profile profile, IReadOnlyList<CompiledBinding> bindings, IReadOnlyList<string> warnings)
    {
        Profile = profile;
        Bindings = bindings;
        Warnings = warnings;
    }

    public Profile Profile { get; }
    public IReadOnlyList<string> Warnings { get; }
    internal IReadOnlyList<CompiledBinding> Bindings { get; }

    public static CompiledProfile Compile(Profile p)
    {
        var bindings = new List<CompiledBinding>();
        var warnings = new List<string>();
        bool padOutput = p.Output is OutputKind.Xbox360 or OutputKind.DualShock4;

        foreach (var b in p.Bindings)
        {
            var kind = b.From.Kind();
            string? problem = null;

            if (!IsValidPair(kind, b.To))
                problem = "tidak cocok untuk sumber ini";
            else if (IsPadTarget(b.To) && !padOutput)
                problem = "hanya untuk profil Stik X/D";

            IReadOnlyList<Key> keys = [];
            IReadOnlyList<Key>[] directionKeys = [];
            if (problem is null && b.To is KeyTarget kt && !KeyNames.TryParseChord(kt.Keys, out keys))
                problem = $"kombinasi tombol tidak dikenal: '{kt.Keys}'";
            if (problem is null && b.To is StickKeysTarget sk && !TryParseDirections(sk, out directionKeys))
                problem = "salah satu tombol arah tidak dikenal";

            if (problem is not null)
            {
                warnings.Add($"{b.From} → {TargetKindName(b.To)}: {problem}");
                continue;
            }
            bindings.Add(new CompiledBinding(b.From, kind, b.To, keys, directionKeys));
        }
        return new CompiledProfile(p, bindings, warnings);
    }

    private static bool IsValidPair(SourceKind kind, BindingTarget to) => kind switch
    {
        SourceKind.Button or SourceKind.Trigger =>
            to is PadButtonTarget or PadTriggerTarget or KeyTarget or MouseButtonTarget,
        SourceKind.Stick =>
            to is PadStickTarget or StickKeysTarget or MouseMoveTarget or ScrollTarget,
        _ => false,
    };

    private static bool IsPadTarget(BindingTarget to) =>
        to is PadButtonTarget or PadTriggerTarget or PadStickTarget;

    // Urutan: atas, bawah, kiri, kanan. String kosong = arah itu tidak dipakai.
    private static bool TryParseDirections(StickKeysTarget sk, out IReadOnlyList<Key>[] result)
    {
        result = new IReadOnlyList<Key>[4];
        string[] names = [sk.Up, sk.Down, sk.Left, sk.Right];
        for (int i = 0; i < names.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(names[i]))
                result[i] = [];
            else if (KeyNames.TryParseChord(names[i], out var keys))
                result[i] = keys;
            else
                return false;
        }
        return true;
    }

    private static string TargetKindName(BindingTarget to) => to switch
    {
        PadButtonTarget => "padButton",
        PadTriggerTarget => "padTrigger",
        PadStickTarget => "padStick",
        KeyTarget => "key",
        MouseButtonTarget => "mouseButton",
        StickKeysTarget => "stickKeys",
        MouseMoveTarget => "mouseMove",
        ScrollTarget => "scroll",
        _ => to.GetType().Name,
    };
}

/// <summary>Satu binding yang sudah divalidasi. DirectionKeys hanya terisi untuk StickKeysTarget.</summary>
internal sealed record CompiledBinding(
    Source From,
    SourceKind Kind,
    BindingTarget To,
    IReadOnlyList<Key> Keys,
    IReadOnlyList<Key>[] DirectionKeys);
