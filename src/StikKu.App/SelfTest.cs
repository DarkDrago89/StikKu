using System.IO;
using System.Runtime.InteropServices;
using SDL;
using StikKu.App.Platform;
using StikKu.Core.Input;
using StikKu.Core.Mapping;
using StikKu.Core.Output;
using StikKu.Core.Profiles;
using StikKu.Core.Runtime;
using static StikKu.App.Platform.NativeMethods;

namespace StikKu.App;

/// <summary>
/// `StikKu.exe --selftest`: memeriksa bagian yang hanya bisa diuji di Windows sungguhan,
/// tanpa stik fisik. Stik fisik digantikan stik virtual buatan SDL (VID 2563, seperti stik ShanWan).
/// Hasilnya ditulis ke logs\selftest.txt; exit code 0 bila tidak ada FAIL.
/// </summary>
public static class SelfTest
{
    private const ushort TestVendor = 0x2563;
    private const ushort TestProduct = 0x0575;

    public static int Run()
    {
        var report = new SelfTestReport();

        report.Check("input-struct-size", () =>
        {
            var size = Marshal.SizeOf<INPUT>();
            return size == 40 ? Result.Ok("40 byte") : Result.Fail($"{size} byte, seharusnya 40");
        });

        report.Check("mouse-injection", () =>
        {
            // Geser kursor 20 px (menjauhi tepi layar) lalu kembalikan.
            var injector = new SendInputInjector();
            GetCursorPos(out var before);
            int step = before.X < 100 ? 20 : -20;
            injector.MouseMove(step, 0);
            Thread.Sleep(50);
            GetCursorPos(out var after);
            injector.MouseMove(-step, 0);
            bool moved = step > 0 ? after.X > before.X : after.X < before.X;
            return moved
                ? Result.Ok($"kursor bergeser {after.X - before.X} px")
                : Result.Fail($"kursor tidak bergeser ({before.X} → {after.X})");
        });

        using var factory = new ViGEmPadFactory();
        report.Check("vigembus", () => factory.IsAvailable
            ? Result.Ok("driver terpasang")
            : Result.Skip("ViGEmBus belum terpasang"));

        using var source = new SdlGamepadSource();
        bool sdlReady = false;
        report.Check("sdl-init", () =>
        {
            sdlReady = source.Init();
            return sdlReady ? Result.Ok("SDL3 siap") : Result.Fail(SDL3.SDL_GetError() ?? "SDL_Init gagal");
        });

        nint testJoystick = 0;
        report.Check("sdl-virtual-pad", () =>
        {
            if (!sdlReady)
                return Result.Skip("SDL tidak siap");
            testJoystick = AttachTestPad();
            if (testJoystick == 0)
                return Result.Fail($"stik virtual SDL gagal dibuat: {SDL3.SDL_GetError()}");

            SetTestButton(testJoystick, (int)Source.South, true);
            SetTestAxis(testJoystick, 1, short.MinValue); // analog kiri didorong ke atas (SDL: negatif = atas)

            bool ready = PumpUntil(source, () =>
                source.ActivePad?.VendorId == TestVendor && source.ReadActive().IsDown(Source.South));
            if (!ready)
                return Result.Fail("stik virtual tidak terbaca sebagai stik aktif");
            if (source.ActivePad!.Kind != PadKind.DirectInput)
                return Result.Fail($"jenis stik {source.ActivePad.Kind}, seharusnya DirectInput");
            var y = source.ReadActive().LeftStick.Y;
            if (y < 0.9f)
                return Result.Fail($"sumbu Y tidak dibalik ke konvensi Core: {y}");
            return Result.Ok(source.ActivePad.Name);
        });

        MapperSession? session = null;
        HashSet<uint> xboxPadsBefore = [];
        report.Check("x360-end-to-end", () =>
        {
            if (testJoystick == 0)
                return Result.Skip("stik virtual SDL tidak ada");
            if (!factory.IsAvailable)
                return Result.Skip("ViGEmBus belum terpasang");

            xboxPadsBefore = source.Pads.Where(IsXbox360Id).Select(p => p.InstanceId).ToHashSet();
            session = new MapperSession(factory, new NullInjector());
            session.SetPhysicalPad(PadKind.DirectInput);
            session.SetProfile(DefaultProfiles.Palworld(), Environment.ProcessId);
            var pad = session.PluggedPad;
            if (pad is null)
                return Result.Fail("stik X virtual tidak tercolok");
            source.ExpectOwnVirtual(pad.Kind, pad.XInputSlot);

            int? seenSlot = null;
            bool pressed = PumpUntil(source, () =>
            {
                session.Tick(source.ReadActive(), 0.001f);
                if (pad.XInputSlot is not { } slot)
                    return false;
                seenSlot = slot;
                return XInputGetState((uint)slot, out var st) == 0 && (st.Gamepad.wButtons & XINPUT_GAMEPAD_A) != 0;
            });
            return pressed
                ? Result.Ok($"XInput slot {seenSlot} melihat tombol A")
                : Result.Fail("XInput tidak melihat tombol A dari stik virtual");
        });

        report.Check("own-virtual-ignored", () =>
        {
            if (session is null)
                return Result.Skip("butuh x360-end-to-end");
            PumpUntil(source, () => false, timeoutMs: 1000);
            if (source.ActivePad?.VendorId != TestVendor)
                return Result.Fail($"stik aktif berpindah ke {source.ActivePad?.Name ?? "(tidak ada)"}");
            if (source.Pads.Any(p => IsXbox360Id(p) && !xboxPadsBefore.Contains(p.InstanceId)))
                return Result.Fail("stik virtual StikKu masuk ke daftar stik fisik");
            return Result.Ok();
        });

        report.Check("x360-rumble", () =>
        {
            if (session?.PluggedPad is not { XInputSlot: { } slot })
                return Result.Skip("butuh x360-end-to-end");
            (float Large, float Small)? got = null;
            session.RumbleRequested += (large, small) => got = (large, small);
            // Seperti game: minta getaran lewat XInput ke stik virtual.
            var vibration = new XINPUT_VIBRATION { wLeftMotorSpeed = 65535, wRightMotorSpeed = 32768 };
            XInputSetState((uint)slot, ref vibration);
            PumpUntil(source, () => got is { Large: > 0.9f, Small: > 0.4f and < 0.6f });
            var stop = new XINPUT_VIBRATION();
            XInputSetState((uint)slot, ref stop);
            return got is { Large: > 0.9f, Small: > 0.4f and < 0.6f } g
                ? Result.Ok($"getaran diterima ({g.Large:0.00}, {g.Small:0.00})")
                : Result.Fail(got is { } x ? $"nilai getaran salah ({x.Large:0.00}, {x.Small:0.00})" : "permintaan getaran tidak sampai");
        });

        session?.Shutdown();

        report.Check("ds4-own-virtual-ignored", () =>
        {
            if (!sdlReady)
                return Result.Skip("SDL tidak siap");
            if (!factory.IsAvailable)
                return Result.Skip("ViGEmBus belum terpasang");
            var ds4Before = source.Pads.Where(IsDs4Id).Select(p => p.InstanceId).ToHashSet();
            using var ds4 = factory.Create(OutputKind.DualShock4);
            source.ExpectOwnVirtual(OutputKind.DualShock4, null);
            PumpUntil(source, () => false, timeoutMs: 1500);
            return source.Pads.Any(p => IsDs4Id(p) && !ds4Before.Contains(p.InstanceId))
                ? Result.Fail("stik D virtual StikKu masuk ke daftar stik fisik")
                : Result.Ok();
        });

        report.Check("recognize-unmapped", () =>
        {
            if (!sdlReady)
                return Result.Skip("SDL tidak siap");
            // Flight stick tanpa mapping: SDL tidak menganggapnya gamepad, seperti stik generik yang belum dikenal.
            var joy = AttachVirtual((ushort)SDL_JoystickType.SDL_JOYSTICK_TYPE_FLIGHT_STICK, 0x1234, 0x5678, 4, 2, 0, 0,
                "StikKu SelfTest Joystick\0"u8);
            if (joy == 0)
                return Result.Fail($"joystick virtual gagal dibuat: {SDL3.SDL_GetError()}");
            try
            {
                if (!PumpUntil(source, () => source.Unmapped.Any(u => u.Name == "StikKu SelfTest Joystick")))
                    return Result.Fail("joystick tanpa mapping tidak masuk daftar 'belum dikenali'");
                var unmapped = source.Unmapped.First(u => u.Name == "StikKu SelfTest Joystick");
                var baseline = source.ReadRaw(unmapped.InstanceId)!;

                SetTestButton(joy, 2, true);
                PumpUntil(source, () => source.ReadRaw(unmapped.InstanceId)?.Buttons[2] == true);
                var element = SdlMappingBuilder.Detect(MappingSlot.A, baseline, source.ReadRaw(unmapped.InstanceId)!);
                if (element != new RawButton(2))
                    return Result.Fail($"tombol terdeteksi salah: {element}");

                var mapping = SdlMappingBuilder.Build(unmapped.Guid, unmapped.Name,
                    new Dictionary<MappingSlot, RawElement> { [MappingSlot.A] = element });
                if (!source.AddMapping(mapping))
                    return Result.Fail($"mapping ditolak SDL: {SDL3.SDL_GetError()}");
                if (!PumpUntil(source, () => source.Pads.Any(p => p.InstanceId == unmapped.InstanceId)))
                    return Result.Fail("setelah mapping ditambahkan, joystick tidak menjadi gamepad");

                source.SelectPad(unmapped.InstanceId);
                PumpUntil(source, () => source.ReadActive().IsDown(Source.South));
                return source.ReadActive().IsDown(Source.South)
                    ? Result.Ok("tombol 2 terekam sebagai A")
                    : Result.Fail("gamepad baru tidak membaca tombol A");
            }
            finally
            {
                source.SelectPad(null);
                DetachTestPad(joy);
            }
        });

        if (testJoystick != 0)
            DetachTestPad(testJoystick);

        report.Save(AppPaths.SelfTestReport);
        return report.HasFailures ? 1 : 0;
    }

    private static bool IsXbox360Id(PadInfo p) => p.VendorId == 0x045E && p.ProductId == 0x028E;
    private static bool IsDs4Id(PadInfo p) => p.VendorId == 0x054C && p.ProductId == 0x05C4;

    /// <summary>Pump SDL berulang sampai kondisi terpenuhi atau waktu habis.</summary>
    private static bool PumpUntil(SdlGamepadSource source, Func<bool> condition, int timeoutMs = 1500)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (Environment.TickCount64 < deadline)
        {
            source.Pump();
            if (condition())
                return true;
            SDL3.SDL_DelayPrecise(5_000_000);
        }
        return false;
    }

    // ---------- Stik virtual SDL sebagai pengganti stik fisik ----------

    private static nint AttachTestPad() =>
        AttachVirtual((ushort)SDL_JoystickType.SDL_JOYSTICK_TYPE_GAMEPAD, TestVendor, TestProduct, 15, 6, 0x7FFF, 0x3F,
            "StikKu SelfTest Pad\0"u8);

    private static unsafe nint AttachVirtual(
        ushort type, ushort vendor, ushort product, ushort nbuttons, ushort naxes, uint buttonMask, uint axisMask,
        ReadOnlySpan<byte> name)
    {
        fixed (byte* namePtr = name)
        {
            var desc = new SDL_VirtualJoystickDesc
            {
                version = (uint)sizeof(SDL_VirtualJoystickDesc),
                type = type,
                vendor_id = vendor,
                product_id = product,
                naxes = naxes,
                nbuttons = nbuttons,
                axis_mask = axisMask,
                button_mask = buttonMask,
                name = namePtr,
            };
            var id = SDL3.SDL_AttachVirtualJoystick(&desc);
            if (id == 0)
                return 0;
            return (nint)SDL3.SDL_OpenJoystick(id);
        }
    }

    private static unsafe void SetTestButton(nint joystick, int button, bool down) =>
        SDL3.SDL_SetJoystickVirtualButton((SDL_Joystick*)joystick, button, down);

    private static unsafe void SetTestAxis(nint joystick, int axis, short value) =>
        SDL3.SDL_SetJoystickVirtualAxis((SDL_Joystick*)joystick, axis, value);

    private static unsafe void DetachTestPad(nint joystick)
    {
        var j = (SDL_Joystick*)joystick;
        var id = SDL3.SDL_GetJoystickID(j);
        SDL3.SDL_CloseJoystick(j);
        SDL3.SDL_DetachVirtualJoystick(id);
    }

    /// <summary>Injector yang tidak melakukan apa-apa: self-test tidak boleh mengetik/menggerakkan mouse.</summary>
    private sealed class NullInjector : IInputInjector
    {
        public void KeyDown(Key key) { }
        public void KeyUp(Key key) { }
        public void MouseButtonDown(MouseButton button) { }
        public void MouseButtonUp(MouseButton button) { }
        public void MouseMove(int dx, int dy) { }
        public void Wheel(int vertical, int horizontal) { }
    }

    // ---------- Laporan ----------

    internal enum Outcome { Ok, Fail, Skip }

    internal readonly record struct Result(Outcome Outcome, string Detail)
    {
        public static Result Ok(string detail = "") => new(Outcome.Ok, detail);
        public static Result Fail(string detail) => new(Outcome.Fail, detail);
        public static Result Skip(string detail) => new(Outcome.Skip, detail);
    }

    internal sealed class SelfTestReport
    {
        private readonly List<string> _lines = [];

        public bool HasFailures { get; private set; }

        /// <summary>Menjalankan satu pemeriksaan; exception dihitung sebagai FAIL.</summary>
        public void Check(string name, Func<Result> check)
        {
            Result result;
            try
            {
                result = check();
            }
            catch (Exception ex)
            {
                result = Result.Fail($"{ex.GetType().Name}: {ex.Message}");
            }

            if (result.Outcome == Outcome.Fail)
                HasFailures = true;
            var label = result.Outcome.ToString().ToUpperInvariant();
            _lines.Add(result.Detail.Length > 0 ? $"{label} {name}: {result.Detail}" : $"{label} {name}");
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllLines(path, _lines);
        }
    }
}
