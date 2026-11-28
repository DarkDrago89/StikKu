namespace StikKu.Core.Tests;

/// <summary>Helper bersama untuk semua tes.</summary>
public static class TestUtil
{
    /// <summary>Membandingkan dua vektor dengan toleransi, karena float jarang sama persis.</summary>
    public static void AssertNear(Vector2 expected, Vector2 actual, float tol = 1e-4f)
    {
        Assert.InRange(actual.X, expected.X - tol, expected.X + tol);
        Assert.InRange(actual.Y, expected.Y - tol, expected.Y + tol);
    }

    /// <summary>Key dari namanya; melempar exception kalau namanya salah ketik.</summary>
    public static Key K(string name) =>
        KeyNames.TryParse(name, out var k) ? k : throw new ArgumentException($"Key tidak dikenal: {name}", nameof(name));

    /// <summary>Status stik dengan tombol-tombol tertentu ditekan, analog diam.</summary>
    public static GamepadState Press(params Source[] buttons) =>
        GamepadState.Neutral with { Buttons = (ushort)buttons.Aggregate(0, (acc, b) => acc | GamepadState.Bit(b)) };

    /// <summary>Profil Keyboard + Mouse bernama "T" dengan binding tertentu saja.</summary>
    public static Profile KM(params Binding[] bindings) =>
        DefaultProfiles.NewProfile("T", OutputKind.KeyboardMouse) with { Bindings = bindings };

    public static Mapper M(Profile p) => new(CompiledProfile.Compile(p));
}
