namespace StikKu.Core.Profiles;

/// <summary>
/// Satu profil: untuk aplikasi mana (Apps berisi nama .exe), stik menjadi apa (Output),
/// dan pemetaannya. Daftar di dalam record dibandingkan per referensi oleh record,
/// jadi bandingkan isinya dengan SequenceEqual bila perlu.
/// </summary>
public sealed record Profile(
    string Name,
    IReadOnlyList<string> Apps,
    OutputKind Output,
    bool AutoPassthrough,
    StickPair Sticks,
    IReadOnlyList<Binding> Bindings);
