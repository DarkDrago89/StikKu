using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.DualShock4;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using Nefarius.ViGEm.Client.Targets.Xbox360.Exceptions;
using StikKu.Core.Output;
using StikKu.Core.Profiles;
using StikKu.Core.Runtime;

namespace StikKu.App.Platform;

/// <summary>
/// Membuat stik virtual lewat driver ViGEmBus. Kalau driver belum terpasang,
/// IsAvailable = false dan StikKu tetap jalan (mode Keyboard + Mouse tidak butuh driver).
/// </summary>
public sealed class ViGEmPadFactory : IVirtualPadFactory, IDisposable
{
    private ViGEmClient? _client;
    private bool _checked;

    public bool IsAvailable
    {
        get
        {
            EnsureClient();
            return _client is not null;
        }
    }

    /// <summary>Cek ulang driver (mis. setelah pemilik memasang ViGEmBus).</summary>
    public void Refresh()
    {
        if (_client is null)
            _checked = false;
        EnsureClient();
    }

    public IVirtualPad Create(OutputKind kind)
    {
        EnsureClient();
        var client = _client ?? throw new InvalidOperationException("ViGEmBus belum terpasang.");
        return kind switch
        {
            OutputKind.Xbox360 => new ViGEmXbox360Pad(client.CreateXbox360Controller()),
            OutputKind.DualShock4 => new ViGEmDualShock4Pad(client.CreateDualShock4Controller()),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Bukan jenis stik virtual."),
        };
    }

    public void Dispose()
    {
        _client?.Dispose();
        _client = null;
    }

    private void EnsureClient()
    {
        if (_checked)
            return;
        _checked = true;
        try
        {
            _client = new ViGEmClient();
        }
        catch (VigemBusNotFoundException)
        {
            _client = null;
        }
        catch (Exception ex) when (ex is VigemBusAccessFailedException or VigemBusVersionMismatchException)
        {
            Log.Warn($"ViGEmBus tidak bisa dipakai: {ex.Message}");
            _client = null;
        }
    }
}

/// <summary>Stik X: Xbox 360 virtual.</summary>
internal sealed class ViGEmXbox360Pad : IVirtualPad
{
    private static readonly (PadButton Pad, Xbox360Button X360)[] ButtonMap =
    [
        (PadButton.A, Xbox360Button.A), (PadButton.B, Xbox360Button.B),
        (PadButton.X, Xbox360Button.X), (PadButton.Y, Xbox360Button.Y),
        (PadButton.LeftShoulder, Xbox360Button.LeftShoulder), (PadButton.RightShoulder, Xbox360Button.RightShoulder),
        (PadButton.Back, Xbox360Button.Back), (PadButton.Start, Xbox360Button.Start),
        (PadButton.Guide, Xbox360Button.Guide),
        (PadButton.LeftThumb, Xbox360Button.LeftThumb), (PadButton.RightThumb, Xbox360Button.RightThumb),
        (PadButton.DPadUp, Xbox360Button.Up), (PadButton.DPadDown, Xbox360Button.Down),
        (PadButton.DPadLeft, Xbox360Button.Left), (PadButton.DPadRight, Xbox360Button.Right),
    ];

    private readonly IXbox360Controller _controller;

    public ViGEmXbox360Pad(IXbox360Controller controller)
    {
        _controller = controller;
        _controller.AutoSubmitReport = false;
        _controller.FeedbackReceived += OnFeedback;
        _controller.Connect();
    }

    public OutputKind Kind => OutputKind.Xbox360;

    public int? XInputSlot
    {
        get
        {
            try
            {
                return _controller.UserIndex;
            }
            catch (Exception ex) when (ex is Xbox360UserIndexNotReportedException or VigemTargetNotPluggedInException)
            {
                return null;
            }
        }
    }

    public event Action<float, float>? Rumble;

    public void Submit(PadState state)
    {
        foreach (var (pad, x360) in ButtonMap)
            _controller.SetButtonState(x360, state.IsDown(pad));
        _controller.SetAxisValue(Xbox360Axis.LeftThumbX, PadEncoding.ToThumb(state.LeftStick.X));
        _controller.SetAxisValue(Xbox360Axis.LeftThumbY, PadEncoding.ToThumb(state.LeftStick.Y));
        _controller.SetAxisValue(Xbox360Axis.RightThumbX, PadEncoding.ToThumb(state.RightStick.X));
        _controller.SetAxisValue(Xbox360Axis.RightThumbY, PadEncoding.ToThumb(state.RightStick.Y));
        _controller.SetSliderValue(Xbox360Slider.LeftTrigger, PadEncoding.ToTrigger(state.LeftTrigger));
        _controller.SetSliderValue(Xbox360Slider.RightTrigger, PadEncoding.ToTrigger(state.RightTrigger));
        _controller.SubmitReport();
    }

    public void Dispose()
    {
        _controller.FeedbackReceived -= OnFeedback;
        try
        {
            _controller.Disconnect();
        }
        catch (Exception ex)
        {
            // Sudah tercabut, atau bus ViGEm hilang: stik tetap dianggap tercabut.
            if (ex is not VigemTargetNotPluggedInException)
                Log.Warn($"Mencabut stik virtual gagal: {ex.Message}");
        }
    }

    private void OnFeedback(object sender, Xbox360FeedbackReceivedEventArgs e) =>
        Rumble?.Invoke(e.LargeMotor / 255f, e.SmallMotor / 255f);
}

/// <summary>Stik D: DualShock 4 virtual (terbaca sebagai perangkat DirectInput).</summary>
internal sealed class ViGEmDualShock4Pad : IVirtualPad
{
    private static readonly (PadButton Pad, DualShock4Button Ds4)[] ButtonMap =
    [
        (PadButton.A, DualShock4Button.Cross), (PadButton.B, DualShock4Button.Circle),
        (PadButton.X, DualShock4Button.Square), (PadButton.Y, DualShock4Button.Triangle),
        (PadButton.LeftShoulder, DualShock4Button.ShoulderLeft), (PadButton.RightShoulder, DualShock4Button.ShoulderRight),
        (PadButton.Back, DualShock4Button.Share), (PadButton.Start, DualShock4Button.Options),
        (PadButton.LeftThumb, DualShock4Button.ThumbLeft), (PadButton.RightThumb, DualShock4Button.ThumbRight),
    ];

    private readonly IDualShock4Controller _controller;
    private readonly CancellationTokenSource _stop = new();
    private readonly Thread _feedbackThread;

    public ViGEmDualShock4Pad(IDualShock4Controller controller)
    {
        _controller = controller;
        _controller.AutoSubmitReport = false;
        _controller.Connect();
        // Event FeedbackReceived DS4 sudah obsolete; laporan keluaran mentah dibaca di thread sendiri.
        _feedbackThread = new Thread(ReadFeedback) { IsBackground = true, Name = "StikKu DS4 feedback" };
        _feedbackThread.Start();
    }

    public OutputKind Kind => OutputKind.DualShock4;
    public int? XInputSlot => null;

    public event Action<float, float>? Rumble;

    private void ReadFeedback()
    {
        byte lastLarge = 0, lastSmall = 0;
        while (!_stop.IsCancellationRequested)
        {
            byte[] report;
            try
            {
                report = _controller.AwaitRawOutputReport(250, out bool timedOut).ToArray();
                if (timedOut)
                    continue;
            }
            catch (Exception ex)
            {
                if (!_stop.IsCancellationRequested)
                    Log.Warn($"Getaran stik D berhenti: {ex.Message}");
                return;
            }

            // Laporan keluaran DS4 (report 0x05): [4] motor kecil, [5] motor besar.
            // Bila byte report ID tidak ikut, semua indeks bergeser satu.
            int offset = report.Length > 0 && report[0] == 0x05 ? 0 : -1;
            if (report.Length < 6 + offset)
                continue;
            byte small = report[4 + offset], large = report[5 + offset];
            if (large == lastLarge && small == lastSmall)
                continue;
            lastLarge = large;
            lastSmall = small;
            Rumble?.Invoke(large / 255f, small / 255f);
        }
    }

    public void Submit(PadState state)
    {
        foreach (var (pad, ds4) in ButtonMap)
            _controller.SetButtonState(ds4, state.IsDown(pad));
        _controller.SetButtonState(DualShock4SpecialButton.Ps, state.IsDown(PadButton.Guide));
        _controller.SetDPadDirection(ToViGEm(PadEncoding.ToDs4DPad(
            state.IsDown(PadButton.DPadUp), state.IsDown(PadButton.DPadDown),
            state.IsDown(PadButton.DPadLeft), state.IsDown(PadButton.DPadRight))));

        _controller.SetAxisValue(DualShock4Axis.LeftThumbX, PadEncoding.ToDs4AxisX(state.LeftStick.X));
        _controller.SetAxisValue(DualShock4Axis.LeftThumbY, PadEncoding.ToDs4AxisY(state.LeftStick.Y));
        _controller.SetAxisValue(DualShock4Axis.RightThumbX, PadEncoding.ToDs4AxisX(state.RightStick.X));
        _controller.SetAxisValue(DualShock4Axis.RightThumbY, PadEncoding.ToDs4AxisY(state.RightStick.Y));

        // DS4 punya trigger analog dan sekaligus tombol digital L2/R2.
        _controller.SetSliderValue(DualShock4Slider.LeftTrigger, PadEncoding.ToTrigger(state.LeftTrigger));
        _controller.SetSliderValue(DualShock4Slider.RightTrigger, PadEncoding.ToTrigger(state.RightTrigger));
        _controller.SetButtonState(DualShock4Button.TriggerLeft, state.LeftTrigger > 0f);
        _controller.SetButtonState(DualShock4Button.TriggerRight, state.RightTrigger > 0f);
        _controller.SubmitReport();
    }

    public void Dispose()
    {
        _stop.Cancel();
        try
        {
            _controller.Disconnect();
        }
        catch (Exception ex)
        {
            // Sudah tercabut, atau bus ViGEm hilang: stik tetap dianggap tercabut.
            if (ex is not VigemTargetNotPluggedInException)
                Log.Warn($"Mencabut stik virtual gagal: {ex.Message}");
        }
        _feedbackThread.Join(TimeSpan.FromMilliseconds(500));
        _stop.Dispose();
    }

    private static DualShock4DPadDirection ToViGEm(Ds4DPad d) => d switch
    {
        Ds4DPad.North => DualShock4DPadDirection.North,
        Ds4DPad.NorthEast => DualShock4DPadDirection.Northeast,
        Ds4DPad.East => DualShock4DPadDirection.East,
        Ds4DPad.SouthEast => DualShock4DPadDirection.Southeast,
        Ds4DPad.South => DualShock4DPadDirection.South,
        Ds4DPad.SouthWest => DualShock4DPadDirection.Southwest,
        Ds4DPad.West => DualShock4DPadDirection.West,
        Ds4DPad.NorthWest => DualShock4DPadDirection.Northwest,
        _ => DualShock4DPadDirection.None,
    };
}
