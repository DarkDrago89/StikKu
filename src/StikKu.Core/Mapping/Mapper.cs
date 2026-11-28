using StikKu.Core.Input;
using StikKu.Core.Output;
using StikKu.Core.Profiles;

namespace StikKu.Core.Mapping;

/// <summary>
/// Mengubah status stik fisik menjadi keluaran, sesuai satu profil yang sudah di-compile.
/// Dipanggil sekali per tick di loop input.
/// </summary>
public sealed class Mapper
{
    private readonly CompiledProfile _profile;
    private readonly bool _padOutput;

    public Mapper(CompiledProfile profile)
    {
        _profile = profile;
        _padOutput = profile.Profile.Output is OutputKind.Xbox360 or OutputKind.DualShock4;
    }

    public OutputFrame Tick(GamepadState state, float dtSeconds)
    {
        if (_profile.Profile.Output == OutputKind.Off)
            return OutputFrame.Empty;

        var sticks = _profile.Profile.Sticks;
        var left = StickMath.Process(state.LeftStick, sticks.Left);
        var right = StickMath.Process(state.RightStick, sticks.Right);

        ushort padButtons = 0;
        float padLt = 0f, padRt = 0f;
        Vector2 padLs = Vector2.Zero, padRs = Vector2.Zero;
        var keys = new HashSet<Key>();
        var mouseButtons = new HashSet<MouseButton>();

        foreach (var b in _profile.Bindings)
        {
            switch (b.Kind)
            {
                case SourceKind.Button:
                case SourceKind.Trigger:
                    // Tombol bernilai 0 atau 1; trigger bernilai analog 0..1.
                    float value = b.Kind == SourceKind.Button
                        ? (state.IsDown(b.From) ? 1f : 0f)
                        : state.Trigger(b.From);
                    switch (b.To)
                    {
                        case PadButtonTarget pb when IsActive(b.Kind, value, pb.Threshold):
                            padButtons |= PadState.Bit(pb.Button);
                            break;
                        case PadTriggerTarget pt:
                            if (pt.Trigger == PadTrigger.Left) padLt = MathF.Max(padLt, value);
                            else padRt = MathF.Max(padRt, value);
                            break;
                        case KeyTarget kt when IsActive(b.Kind, value, kt.Threshold):
                            keys.UnionWith(b.Keys);
                            break;
                        case MouseButtonTarget mb when IsActive(b.Kind, value, mb.Threshold):
                            mouseButtons.Add(mb.Button);
                            break;
                    }
                    break;

                case SourceKind.Stick:
                    var vector = b.From == Source.LeftStick ? left : right;
                    if (b.To is PadStickTarget ps)
                    {
                        // Beberapa sumber ke satu analog virtual: yang simpangannya terbesar menang.
                        ref var target = ref (ps.Stick == PadStick.Left ? ref padLs : ref padRs);
                        if (vector.LengthSquared() > target.LengthSquared())
                            target = vector;
                    }
                    // StickKeys, MouseMove, dan Scroll diproses mulai Task 11.
                    break;
            }
        }

        PadState? pad = _padOutput ? new PadState(padButtons, padLs, padRs, padLt, padRt) : null;
        return new OutputFrame(pad, keys, mouseButtons, 0, 0, 0, 0);
    }

    // Tombol aktif saat ditekan; trigger aktif saat nilainya mencapai ambang.
    private static bool IsActive(SourceKind kind, float value, float threshold) =>
        kind == SourceKind.Button ? value > 0f : value >= threshold;
}
