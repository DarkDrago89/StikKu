using System.IO;
using System.Numerics;
using SDL;
using StikKu.Core.Input;
using StikKu.Core.Profiles;
using static SDL.SDL3;

namespace StikKu.App.Platform;

/// <summary>Stik fisik yang terlihat oleh StikKu.</summary>
public sealed record PadInfo(uint InstanceId, string Name, PadKind Kind, ushort VendorId, ushort ProductId);

/// <summary>
/// Membaca stik fisik lewat SDL3 dalam layout terpadu ala Xbox, apa pun modenya (D/X/Switch Pro).
/// Semua method harus dipanggil dari satu thread yang sama (thread input), termasuk Init.
/// </summary>
public sealed unsafe class SdlGamepadSource : IDisposable
{
    private const long OwnVirtualWindowMs = 3000;
    private const float ActivityThreshold = 0.5f;

    private readonly Dictionary<uint, Device> _devices = [];
    private uint? _activeId;
    private uint? _selectedId;
    private Expectation? _expectOwn;
    private bool _initialized;

    public IReadOnlyList<PadInfo> Pads =>
        _devices.Values.Where(d => !d.IsOwnVirtual).Select(d => d.Info).ToList();

    public PadInfo? ActivePad =>
        _activeId is { } id && _devices.TryGetValue(id, out var d) && !d.IsOwnVirtual ? d.Info : null;

    public bool Init()
    {
        // Jendela StikKu hampir selalu tidak aktif saat bermain, jadi input di latar wajib diizinkan.
        SDL_SetHint(SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1");
        if (!SDL_Init(SDL_InitFlags.SDL_INIT_GAMEPAD))
        {
            Log.Error($"SDL_Init gagal: {SDL_GetError()}");
            return false;
        }
        _initialized = true;

        if (File.Exists(AppPaths.MappingsFile))
            SDL_AddGamepadMappingsFromFile(AppPaths.MappingsFile);
        return true;
    }

    /// <summary>Memproses event SDL (stik dicolok/dicabut) dan memperbarui stik aktif.</summary>
    public void Pump()
    {
        if (!_initialized)
            return;

        SDL_Event e;
        while (SDL_PollEvent(&e))
        {
            switch ((SDL_EventType)e.type)
            {
                case SDL_EventType.SDL_EVENT_GAMEPAD_ADDED:
                    OnAdded(e.gdevice.which);
                    break;
                case SDL_EventType.SDL_EVENT_GAMEPAD_REMOVED:
                    OnRemoved(e.gdevice.which);
                    break;
            }
        }
        UpdateActive();
    }

    /// <summary>null = otomatis (stik yang terakhir dipakai).</summary>
    public void SelectPad(uint? instanceId) => _selectedId = instanceId;

    public GamepadState ReadActive() =>
        _activeId is { } id && _devices.TryGetValue(id, out var d) && !d.IsOwnVirtual
            ? ReadState(d.Handle)
            : GamepadState.Neutral;

    /// <summary>Getaran untuk stik aktif; nilai 0..1. (0, 0) menghentikan getaran.</summary>
    public void Rumble(float large, float small)
    {
        if (_activeId is not { } id || !_devices.TryGetValue(id, out var d))
            return;
        var low = (ushort)(Math.Clamp(large, 0f, 1f) * ushort.MaxValue);
        var high = (ushort)(Math.Clamp(small, 0f, 1f) * ushort.MaxValue);
        SDL_RumbleGamepad(d.Handle, low, high, 2000);
    }

    /// <summary>
    /// Stik virtual StikKu baru saja dicolokkan: perangkat yang cocok dan muncul dalam 3 detik
    /// ditandai milik sendiri dan tidak pernah dibaca sebagai input.
    /// </summary>
    /// <param name="xinputSlot">Hanya dicatat di log; SDL tidak memakai nomor slot XInput.</param>
    public void ExpectOwnVirtual(OutputKind kind, int? xinputSlot)
    {
        Log.Info($"Menunggu stik virtual StikKu ({kind}, slot XInput {xinputSlot?.ToString() ?? "belum diketahui"}).");
        _expectOwn = new Expectation(kind, Environment.TickCount64 + OwnVirtualWindowMs);

        // Perangkatnya bisa saja sudah muncul sebelum ekspektasi ini dicatat.
        var recent = Environment.TickCount64 - OwnVirtualWindowMs;
        foreach (var d in _devices.Values.Where(d => !d.IsOwnVirtual && d.AddedAt >= recent))
        {
            if (TryClaimOwn(d))
                break;
        }
    }

    public void Dispose()
    {
        foreach (var d in _devices.Values)
            SDL_CloseGamepad(d.Handle);
        _devices.Clear();
        if (_initialized)
        {
            SDL_Quit();
            _initialized = false;
        }
    }

    private void OnAdded(SDL_JoystickID which)
    {
        var handle = SDL_OpenGamepad(which);
        if (handle == null)
        {
            Log.Warn($"Stik tidak bisa dibuka: {SDL_GetError()}");
            return;
        }

        var type = SDL_GetGamepadType(handle);
        var kind = type is SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOX360 or SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOXONE
            ? PadKind.XInput
            : PadKind.DirectInput;
        var info = new PadInfo(
            (uint)which,
            SDL_GetGamepadName(handle) ?? "Stik tanpa nama",
            kind,
            SDL_GetGamepadVendor(handle),
            SDL_GetGamepadProduct(handle));

        var device = new Device(handle, info, Environment.TickCount64);
        _devices[info.InstanceId] = device;
        bool own = TryClaimOwn(device);
        if (!own)
            Log.Info($"Stik terhubung: {info.Name} ({info.VendorId:X4}:{info.ProductId:X4}, {kind})");
    }

    private void OnRemoved(SDL_JoystickID which)
    {
        var id = (uint)which;
        if (!_devices.Remove(id, out var d))
            return;
        SDL_CloseGamepad(d.Handle);
        if (_activeId == id)
            _activeId = null;
        if (!d.IsOwnVirtual)
            Log.Info($"Stik dicabut: {d.Info.Name}");
    }

    private bool TryClaimOwn(Device d)
    {
        if (_expectOwn is not { } exp || Environment.TickCount64 > exp.Deadline)
            return false;

        // Dikenali dari VID/PID + jendela waktu. Player index SDL TIDAK sama dengan slot XInput
        // (SDL menomori stik sendiri), jadi slot tidak dipakai untuk mencocokkan.
        bool match = exp.Kind switch
        {
            OutputKind.Xbox360 => d.Info.VendorId == 0x045E && d.Info.ProductId == 0x028E,
            OutputKind.DualShock4 => d.Info.VendorId == 0x054C && d.Info.ProductId == 0x05C4,
            _ => false,
        };
        if (!match)
            return false;

        d.IsOwnVirtual = true;
        _expectOwn = null;
        if (_activeId == d.Info.InstanceId)
            _activeId = null;
        Log.Info($"Stik virtual StikKu dikenali ({d.Info.Name}); tidak dibaca sebagai input.");
        return true;
    }

    private void UpdateActive()
    {
        if (_selectedId is { } selected && _devices.TryGetValue(selected, out var sel) && !sel.IsOwnVirtual)
        {
            _activeId = selected;
            return;
        }

        // Otomatis: stik lain yang sedang dipakai mengambil alih.
        foreach (var (id, d) in _devices)
        {
            if (d.IsOwnVirtual || id == _activeId)
                continue;
            if (IsInUse(ReadState(d.Handle)))
            {
                _activeId = id;
                break;
            }
        }

        if (_activeId is { } current && (!_devices.TryGetValue(current, out var cur) || cur.IsOwnVirtual))
            _activeId = null;
        _activeId ??= _devices.Where(kv => !kv.Value.IsOwnVirtual).Select(kv => (uint?)kv.Key).FirstOrDefault();
    }

    private static bool IsInUse(GamepadState s) =>
        s.Buttons != 0
        || s.LeftStick.Length() > ActivityThreshold
        || s.RightStick.Length() > ActivityThreshold
        || s.LeftTrigger > ActivityThreshold
        || s.RightTrigger > ActivityThreshold;

    private static GamepadState ReadState(SDL_Gamepad* h)
    {
        ushort buttons = 0;
        for (int b = 0; b <= (int)Source.Misc1; b++)
        {
            if (SDL_GetGamepadButton(h, (SDL_GamepadButton)b))
                buttons |= (ushort)(1 << b);
        }

        // SDL: Y positif = bawah. Core: Y positif = atas → dibalik.
        return new GamepadState(
            buttons,
            new Vector2(Stick(h, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX), -Stick(h, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY)),
            new Vector2(Stick(h, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX), -Stick(h, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY)),
            Trigger(h, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER),
            Trigger(h, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER));
    }

    private static float Stick(SDL_Gamepad* h, SDL_GamepadAxis axis) =>
        Math.Clamp(SDL_GetGamepadAxis(h, axis) / 32767f, -1f, 1f);

    private static float Trigger(SDL_Gamepad* h, SDL_GamepadAxis axis) =>
        Math.Clamp(SDL_GetGamepadAxis(h, axis) / 32767f, 0f, 1f);

    private sealed class Device(SDL_Gamepad* handle, PadInfo info, long addedAt)
    {
        public SDL_Gamepad* Handle { get; } = handle;
        public PadInfo Info { get; } = info;
        public long AddedAt { get; } = addedAt;
        public bool IsOwnVirtual { get; set; }
    }

    private readonly record struct Expectation(OutputKind Kind, long Deadline);
}
