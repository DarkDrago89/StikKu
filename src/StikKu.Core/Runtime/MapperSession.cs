using StikKu.Core.Input;
using StikKu.Core.Mapping;
using StikKu.Core.Output;
using StikKu.Core.Profiles;

namespace StikKu.Core.Runtime;

/// <summary>
/// Otak runtime StikKu: memegang profil aktif, memutuskan kapan stik virtual dicolok/dicabut,
/// dan mengirim perubahan keyboard/mouse. Hanya boleh dipakai dari satu thread (thread input).
/// </summary>
public sealed class MapperSession
{
    private readonly IVirtualPadFactory _pads;
    private readonly IInputInjector _injector;

    private Profile _profile = DefaultProfiles.Off();
    private Mapper _mapper;
    private int? _processId;
    private PadKind? _physical;
    private bool _enabled = true;

    private IVirtualPad? _pad;
    private int? _padOwner;
    private bool _padOwnerExited;
    private bool _padFailed;
    private PadState? _lastSubmitted;

    private IReadOnlyCollection<Key> _heldKeys = [];
    private IReadOnlyCollection<MouseButton> _heldMouse = [];

    public MapperSession(IVirtualPadFactory pads, IInputInjector injector)
    {
        _pads = pads;
        _injector = injector;
        _mapper = new Mapper(CompiledProfile.Compile(_profile));
        Status = Reconcile();
    }

    public SessionStatus Status { get; private set; }
    public IVirtualPad? PluggedPad => _pad;

    /// <summary>Proses yang membuat stik virtual tercolok; dipantau oleh loop untuk OnProcessExited.</summary>
    public int? PadOwnerProcessId => _pad is null ? null : _padOwner;

    public event Action<float, float>? RumbleRequested;

    public void SetProfile(Profile profile, int? processId)
    {
        ReleaseAll();
        _profile = profile;
        _processId = processId;
        _mapper = new Mapper(CompiledProfile.Compile(profile));
        _padFailed = false;
        Status = Reconcile();
    }

    public void SetPhysicalPad(PadKind? kind)
    {
        if (kind == _physical)
            return;
        ReleaseAll();
        _physical = kind;
        Status = Reconcile();
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled == _enabled)
            return;
        if (!enabled)
            ReleaseAll();
        _enabled = enabled;
        Status = Reconcile();
    }

    public void OnProcessExited(int processId)
    {
        if (_pad is null || _padOwner != processId)
            return;
        _padOwnerExited = true;
        Status = Reconcile();
    }

    public OutputFrame Tick(GamepadState state, float dtSeconds)
    {
        if (!_enabled)
            return OutputFrame.Empty;

        var frame = _mapper.Tick(state, dtSeconds);

        var (press, release) = OutputDiff.Keys(_heldKeys, frame.HeldKeys);
        foreach (var key in release) _injector.KeyUp(key);
        foreach (var key in press) _injector.KeyDown(key);
        _heldKeys = frame.HeldKeys;

        foreach (var b in _heldMouse.Where(b => !frame.HeldMouseButtons.Contains(b))) _injector.MouseButtonUp(b);
        foreach (var b in frame.HeldMouseButtons.Where(b => !_heldMouse.Contains(b))) _injector.MouseButtonDown(b);
        _heldMouse = frame.HeldMouseButtons;

        if (frame.MouseDx != 0 || frame.MouseDy != 0)
            _injector.MouseMove(frame.MouseDx, frame.MouseDy);
        if (frame.WheelV != 0 || frame.WheelH != 0)
            _injector.Wheel(frame.WheelV, frame.WheelH);

        // Stik virtual yang dipertahankan untuk profil non-pad dikirimi posisi netral.
        if (_pad is not null && !SubmitPad(frame.Pad ?? PadState.Neutral))
            Status = Reconcile();

        return frame;
    }

    /// <summary>Lepaskan semua tombol/mouse yang sedang ditahan dan kembalikan stik virtual ke netral.</summary>
    public void ReleaseAll()
    {
        var (_, releaseKeys) = OutputDiff.Keys(_heldKeys, []);
        foreach (var key in releaseKeys) _injector.KeyUp(key);
        foreach (var b in _heldMouse) _injector.MouseButtonUp(b);
        _heldKeys = [];
        _heldMouse = [];
        if (_pad is not null)
            SubmitPad(PadState.Neutral);
    }

    public void Shutdown()
    {
        ReleaseAll();
        Unplug();
        _enabled = false;
        Status = BuildStatus(passthrough: false, wantsPad: false);
    }

    // Menyesuaikan stik virtual dengan keadaan sekarang, lalu mengembalikan status baru.
    private SessionStatus Reconcile()
    {
        bool padOutput = _profile.Output is OutputKind.Xbox360 or OutputKind.DualShock4;
        bool passthrough = PassthroughRule.ShouldPassthrough(_profile, _physical);
        bool wantsPad = _enabled && padOutput && !passthrough;
        // Tanpa stik fisik tidak ada yang perlu dikirim. Mencolok stik virtual baru saat itu hanya membuatnya
        // berkedip di game (stik X-mode yang tercabut sebentar) dan bisa membuat stik fisik dikira stik virtual.
        bool mayPlug = _pad is not null || _physical is not null;

        if (wantsPad && mayPlug && _pads.IsAvailable && !_padFailed)
        {
            if (_pad is not null && _pad.Kind != _profile.Output)
                Unplug();
            if (_pad is null)
                Plug(_profile.Output);
            if (_pad is not null)
            {
                _padOwner = _processId;
                _padOwnerExited = false;
            }
        }
        else if (_pad is not null)
        {
            // Profil non-pad (alt-tab ke desktop): pertahankan stik virtual selama pemiliknya masih jalan,
            // supaya game tidak melihat stik dicabut. Selain itu, cabut.
            bool keep = _enabled
                && (_profile.Output is OutputKind.KeyboardMouse or OutputKind.Off)
                && !_padOwnerExited;
            if (keep)
                SubmitPad(PadState.Neutral);
            else
                Unplug();
        }

        return BuildStatus(passthrough, wantsPad);
    }

    private SessionStatus BuildStatus(bool passthrough, bool wantsPad) => new(
        _profile.Name,
        _profile.Output,
        _pad?.Kind,
        passthrough,
        DoubleInputRisk: _pad is not null && _physical is { } kind && PassthroughRule.IsSameKind(_pad.Kind, kind),
        VirtualPadUnavailable: wantsPad && _pad is null && (_physical is not null || _padFailed),
        Enabled: _enabled);

    private void Plug(OutputKind kind)
    {
        try
        {
            _pad = _pads.Create(kind);
        }
        catch (Exception)
        {
            // Driver menolak (mis. slot penuh): tandai gagal sampai profil berganti, jangan coba terus-menerus.
            _pad = null;
            _padFailed = true;
            return;
        }
        _pad.Rumble += OnPadRumble;
        _lastSubmitted = null;
    }

    private void Unplug()
    {
        if (_pad is null)
            return;
        var pad = _pad;
        _pad = null;
        _padOwner = null;
        _padOwnerExited = false;
        _lastSubmitted = null;
        pad.Rumble -= OnPadRumble;
        try
        {
            pad.Dispose();
        }
        catch (Exception)
        {
            // Driver sudah tidak bisa diajak bicara; stiknya tetap dianggap tercabut.
        }
    }

    /// <summary>False bila driver menolak laporan: stik dicabut dan ditandai gagal sampai profil berganti.</summary>
    private bool SubmitPad(PadState state)
    {
        if (_pad is null || _lastSubmitted == state)
            return true;
        try
        {
            _pad.Submit(state);
            _lastSubmitted = state;
            return true;
        }
        catch (Exception)
        {
            Unplug();
            _padFailed = true;
            return false;
        }
    }

    private void OnPadRumble(float large, float small) => RumbleRequested?.Invoke(large, small);
}
