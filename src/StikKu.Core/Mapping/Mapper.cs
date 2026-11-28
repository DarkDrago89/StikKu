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
    /// <summary>Batas dt per tick: setelah loop tersendat (sleep/resume), mouse tidak boleh meloncat.</summary>
    private const float MaxDt = 0.05f;

    private readonly CompiledProfile _profile;
    private readonly bool _padOutput;

    // Sisa pecahan piksel/scroll dibawa ke tick berikutnya supaya gerakan pelan tetap terjadi.
    private float _mouseAccX, _mouseAccY, _wheelAccV, _wheelAccH;

    public Mapper(CompiledProfile profile)
    {
        _profile = profile;
        _padOutput = profile.Profile.Output is OutputKind.Xbox360 or OutputKind.DualShock4;
    }

    public OutputFrame Tick(GamepadState state, float dtSeconds)
    {
        if (_profile.Profile.Output == OutputKind.Off)
            return OutputFrame.Empty;

        float dt = Math.Clamp(dtSeconds, 0f, MaxDt);
        float moveX = 0f, moveY = 0f, wheelV = 0f, wheelH = 0f;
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
                    switch (b.To)
                    {
                        case PadStickTarget ps:
                            // Beberapa sumber ke satu analog virtual: yang simpangannya terbesar menang.
                            ref var target = ref (ps.Stick == PadStick.Left ? ref padLs : ref padRs);
                            if (vector.LengthSquared() > target.LengthSquared())
                                target = vector;
                            break;
                        case StickKeysTarget sk:
                            var dirs = StickDirections.From(vector, sk.Threshold, sk.Diagonals);
                            if (dirs.Up) keys.UnionWith(b.DirectionKeys[0]);
                            if (dirs.Down) keys.UnionWith(b.DirectionKeys[1]);
                            if (dirs.Left) keys.UnionWith(b.DirectionKeys[2]);
                            if (dirs.Right) keys.UnionWith(b.DirectionKeys[3]);
                            break;
                        case MouseMoveTarget mm:
                            // Layar: Y ke bawah; Core: Y ke atas.
                            moveX += vector.X * mm.Speed * dt;
                            moveY -= vector.Y * mm.Speed * dt;
                            break;
                        case ScrollTarget st:
                            // 120 = satu notch roda mouse (WHEEL_DELTA).
                            wheelV += vector.Y * st.Speed * 120f * dt;
                            wheelH += vector.X * st.Speed * 120f * dt;
                            break;
                    }
                    break;
            }
        }

        PadState? pad = _padOutput ? new PadState(padButtons, padLs, padRs, padLt, padRt) : null;
        return new OutputFrame(
            pad, keys, mouseButtons,
            TakeWhole(ref _mouseAccX, moveX), TakeWhole(ref _mouseAccY, moveY),
            TakeWhole(ref _wheelAccV, wheelV), TakeWhole(ref _wheelAccH, wheelH));
    }

    // Tambahkan ke akumulator, kirim bagian bulatnya (dipotong ke arah nol), simpan sisanya.
    private static int TakeWhole(ref float accumulator, float amount)
    {
        accumulator += amount;
        int whole = (int)accumulator;
        accumulator -= whole;
        return whole;
    }

    // Tombol aktif saat ditekan; trigger aktif saat nilainya mencapai ambang.
    private static bool IsActive(SourceKind kind, float value, float threshold) =>
        kind == SourceKind.Button ? value > 0f : value >= threshold;
}
