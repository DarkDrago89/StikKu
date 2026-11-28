using System.Collections.Concurrent;
using System.Diagnostics;
using SDL;
using StikKu.App.Platform;
using StikKu.Core.Input;
using StikKu.Core.Output;
using StikKu.Core.Runtime;

namespace StikKu.App.Engine;

/// <summary>
/// Thread input khusus (~1 kHz): membaca stik lewat SDL, menjalankan MapperSession,
/// dan menerbitkan snapshot untuk UI. Thread lain hanya boleh berinteraksi lewat Post().
/// </summary>
public sealed class InputLoop : IDisposable
{
    private const ulong TickNanoseconds = 1_000_000; // 1 ms
    private const double SnapshotInterval = 1.0 / 60;
    private const double OwnerCheckInterval = 1.0;

    private readonly ConcurrentQueue<Action<MapperSession, SdlGamepadSource>> _commands = new();
    private readonly ConcurrentQueue<(float Large, float Small)> _rumbles = new();
    private readonly MapperSession _session;
    private readonly SdlGamepadSource _source = new();
    private readonly Thread _thread;
    private readonly ErrorThrottle _errorLog = new(TimeSpan.FromSeconds(10));
    private volatile bool _stop;
    private LoopSnapshot _snapshot = LoopSnapshot.Empty;

    public InputLoop(IVirtualPadFactory pads, IInputInjector injector)
    {
        _session = new MapperSession(pads, injector);
        // Getaran bisa datang dari thread ViGEm; diantre dan diteruskan ke stik fisik di thread input.
        _session.RumbleRequested += (large, small) => _rumbles.Enqueue((large, small));
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "StikKu input",
            Priority = ThreadPriority.AboveNormal,
        };
    }

    public LoopSnapshot Snapshot => Volatile.Read(ref _snapshot);

    /// <summary>Kesalahan di loop (dipanggil dari thread input).</summary>
    public event Action<string>? Error;

    public void Start() => _thread.Start();

    /// <summary>Menjalankan perintah di thread input pada putaran berikutnya.</summary>
    public void Post(Action<MapperSession, SdlGamepadSource> command) => _commands.Enqueue(command);

    public void Dispose()
    {
        _stop = true;
        if (_thread.IsAlive && !_thread.Join(TimeSpan.FromSeconds(2)))
            Log.Warn("Thread input tidak berhenti dalam 2 detik.");
    }

    private void Run()
    {
        if (!_source.Init())
            Error?.Invoke("SDL gagal dimulai; stik tidak bisa dibaca.");

        var clock = Stopwatch.StartNew();
        double last = 0, lastSnapshot = double.MinValue, lastOwnerCheck = 0;
        PadKind? lastKind = null;
        IVirtualPad? lastPad = null;
        var input = GamepadState.Neutral;
        var output = OutputFrame.Empty;

        while (!_stop)
        {
            try
            {
                while (_commands.TryDequeue(out var command))
                    command(_session, _source);

                _source.Pump();
                while (_rumbles.TryDequeue(out var rumble))
                    _source.Rumble(rumble.Large, rumble.Small);
                var kind = _source.ActivePad?.Kind;
                if (kind != lastKind)
                {
                    _session.SetPhysicalPad(kind);
                    lastKind = kind;
                }

                double now = clock.Elapsed.TotalSeconds;
                float dt = (float)(now - last);
                last = now;
                input = _source.ReadActive();
                output = _session.Tick(input, dt);

                if (!ReferenceEquals(_session.PluggedPad, lastPad))
                {
                    lastPad = _session.PluggedPad;
                    if (lastPad is not null)
                        _source.ExpectOwnVirtual(lastPad.Kind, lastPad.XInputSlot);
                }

                if (now - lastOwnerCheck >= OwnerCheckInterval)
                {
                    lastOwnerCheck = now;
                    if (_session.PadOwnerProcessId is { } pid && !ProcessInfo.IsAlive(pid))
                        _session.OnProcessExited(pid);
                }

                if (now - lastSnapshot >= SnapshotInterval)
                {
                    lastSnapshot = now;
                    Publish(input, output);
                }
            }
            catch (Exception ex)
            {
                // Satu putaran yang gagal tidak boleh meninggalkan tombol tertahan. Kesalahan yang berulang
                // setiap putaran ditulis paling sering sekali per 10 detik supaya log tidak membengkak.
                bool report = _errorLog.ShouldReport(ex.GetType().FullName + ex.Message, clock.Elapsed, out int skipped);
                if (report)
                    Log.Error(skipped > 0 ? $"Kesalahan di loop input (berulang {skipped}x sejak laporan terakhir)" : "Kesalahan di loop input", ex);
                try
                {
                    _session.ReleaseAll();
                }
                catch (Exception inner)
                {
                    if (report)
                        Log.Error("ReleaseAll gagal", inner);
                }
                if (report)
                    Error?.Invoke(ex.Message);
            }

            SDL3.SDL_DelayPrecise(TickNanoseconds);
        }

        try
        {
            _session.Shutdown();
        }
        catch (Exception ex)
        {
            Log.Error("Shutdown sesi gagal", ex);
        }
        _source.Dispose();
        Publish(GamepadState.Neutral, OutputFrame.Empty);
    }

    private void Publish(GamepadState input, OutputFrame output) =>
        Volatile.Write(ref _snapshot, new LoopSnapshot(
            _source.Pads, _source.ActivePad, input, output, _session.Status,
            _source.Unmapped, _source.RawCaptureId is { } id ? _source.ReadRaw(id) : null));
}
