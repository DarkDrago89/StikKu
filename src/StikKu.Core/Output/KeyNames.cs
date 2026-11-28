using System.Globalization;

namespace StikKu.Core.Output;

/// <summary>
/// Nama tombol keyboard yang dipakai di file profil (mis. "Space", "Alt+Tab")
/// beserta scancode-nya. Nama tidak peka huruf besar/kecil.
/// </summary>
public static class KeyNames
{
    // Nama kanonik → scancode. Urutan ini juga menentukan nama yang dipakai NameOf.
    private static readonly (string Name, ushort Scan, bool Ext)[] Table =
    [
        ("Escape", 0x01, false), ("1", 0x02, false), ("2", 0x03, false), ("3", 0x04, false),
        ("4", 0x05, false), ("5", 0x06, false), ("6", 0x07, false), ("7", 0x08, false),
        ("8", 0x09, false), ("9", 0x0A, false), ("0", 0x0B, false), ("Minus", 0x0C, false),
        ("Equals", 0x0D, false), ("Backspace", 0x0E, false), ("Tab", 0x0F, false),
        ("Q", 0x10, false), ("W", 0x11, false), ("E", 0x12, false), ("R", 0x13, false),
        ("T", 0x14, false), ("Y", 0x15, false), ("U", 0x16, false), ("I", 0x17, false),
        ("O", 0x18, false), ("P", 0x19, false), ("LeftBracket", 0x1A, false),
        ("RightBracket", 0x1B, false), ("Enter", 0x1C, false), ("Ctrl", 0x1D, false),
        ("A", 0x1E, false), ("S", 0x1F, false), ("D", 0x20, false), ("F", 0x21, false),
        ("G", 0x22, false), ("H", 0x23, false), ("J", 0x24, false), ("K", 0x25, false),
        ("L", 0x26, false), ("Semicolon", 0x27, false), ("Apostrophe", 0x28, false),
        ("Grave", 0x29, false), ("Shift", 0x2A, false), ("Backslash", 0x2B, false),
        ("Z", 0x2C, false), ("X", 0x2D, false), ("C", 0x2E, false), ("V", 0x2F, false),
        ("B", 0x30, false), ("N", 0x31, false), ("M", 0x32, false), ("Comma", 0x33, false),
        ("Period", 0x34, false), ("Slash", 0x35, false), ("RightShift", 0x36, false),
        ("Alt", 0x38, false), ("Space", 0x39, false), ("CapsLock", 0x3A, false),
        ("F1", 0x3B, false), ("F2", 0x3C, false), ("F3", 0x3D, false), ("F4", 0x3E, false),
        ("F5", 0x3F, false), ("F6", 0x40, false), ("F7", 0x41, false), ("F8", 0x42, false),
        ("F9", 0x43, false), ("F10", 0x44, false), ("F11", 0x57, false), ("F12", 0x58, false),
        ("Numpad7", 0x47, false), ("Numpad8", 0x48, false), ("Numpad9", 0x49, false),
        ("Numpad4", 0x4B, false), ("Numpad5", 0x4C, false), ("Numpad6", 0x4D, false),
        ("Numpad1", 0x4F, false), ("Numpad2", 0x50, false), ("Numpad3", 0x51, false),
        ("Numpad0", 0x52, false),
        // Tombol extended (awalan E0).
        ("RightCtrl", 0x1D, true), ("RightAlt", 0x38, true), ("PrintScreen", 0x37, true),
        ("Home", 0x47, true), ("Up", 0x48, true), ("PageUp", 0x49, true), ("Left", 0x4B, true),
        ("Right", 0x4D, true), ("End", 0x4F, true), ("Down", 0x50, true), ("PageDown", 0x51, true),
        ("Insert", 0x52, true), ("Delete", 0x53, true), ("Win", 0x5B, true), ("RightWin", 0x5C, true),
    ];

    // Nama lain yang juga diterima saat parsing.
    private static readonly (string Alias, string Canonical)[] Aliases =
    [
        ("Esc", "Escape"), ("LeftShift", "Shift"), ("LeftCtrl", "Ctrl"),
        ("LeftAlt", "Alt"), ("LeftWin", "Win"),
    ];

    private static readonly Dictionary<string, Key> ByName = BuildByName();
    private static readonly Dictionary<Key, string> ByKey =
        Table.ToDictionary(t => new Key(t.Scan, t.Ext), t => t.Name);

    private static Dictionary<string, Key> BuildByName()
    {
        var map = Table.ToDictionary(t => t.Name, t => new Key(t.Scan, t.Ext), StringComparer.OrdinalIgnoreCase);
        foreach (var (alias, canonical) in Aliases)
            map[alias] = map[canonical];
        return map;
    }

    public static bool TryParse(string name, out Key key)
    {
        name = name.Trim();
        if (ByName.TryGetValue(name, out key))
            return true;
        return TryParseScanName(name, out key);
    }

    /// <summary>Nama kanonik; tombol di luar tabel ditulis "Scan{hex}" (+ "E" bila extended).</summary>
    public static string NameOf(Key key) =>
        ByKey.TryGetValue(key, out var name) ? name : $"Scan{key.ScanCode:X2}{(key.Extended ? "E" : "")}";

    public static bool TryParseChord(string chord, out IReadOnlyList<Key> keys)
    {
        keys = [];
        if (string.IsNullOrWhiteSpace(chord))
            return false;

        var result = new List<Key>();
        foreach (var part in chord.Split('+'))
        {
            if (string.IsNullOrWhiteSpace(part) || !TryParse(part, out var key))
                return false;
            result.Add(key);
        }
        keys = result;
        return true;
    }

    public static string FormatChord(IReadOnlyList<Key> keys) => string.Join("+", keys.Select(NameOf));

    // "Scan53" → 0x53 biasa, "Scan5DE" → 0x5D extended.
    private static bool TryParseScanName(string name, out Key key)
    {
        key = default;
        if (!name.StartsWith("Scan", StringComparison.OrdinalIgnoreCase) || name.Length < 6)
            return false;

        var hex = name[4..6];
        var suffix = name[6..];
        bool extended;
        if (suffix.Length == 0) extended = false;
        else if (suffix.Equals("E", StringComparison.OrdinalIgnoreCase)) extended = true;
        else return false;

        if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var scan))
            return false;
        key = new Key(scan, extended);
        return true;
    }
}
