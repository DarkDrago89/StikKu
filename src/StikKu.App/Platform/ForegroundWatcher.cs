using static StikKu.App.Platform.NativeMethods;

namespace StikKu.App.Platform;

/// <summary>Aplikasi yang jendelanya sedang aktif.</summary>
public sealed record ForegroundApp(int ProcessId, string? ExeName, bool IsElevated);

/// <summary>
/// Memberi tahu setiap kali jendela aktif berganti. Harus dibuat di thread UI (butuh message loop).
/// Jendela StikKu sendiri diabaikan (WINEVENT_SKIPOWNPROCESS), jadi profil tidak berpindah saat kamu mengedit profil.
/// </summary>
public sealed class ForegroundWatcher : IDisposable
{
    // Delegasi WAJIB disimpan di field: kalau hanya lokal, GC bisa membuangnya
    // sementara Windows masih memanggilnya, dan app crash beberapa menit kemudian.
    private readonly WinEventDelegate _callback;
    private nint _hook;

    public ForegroundWatcher()
    {
        _callback = OnWinEvent;
        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, 0, _callback, 0, 0,
            WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
        if (_hook == 0)
            Log.Warn("SetWinEventHook gagal; profil tidak akan berpindah otomatis.");
        Current = Describe(GetForegroundWindow());
    }

    public event Action<ForegroundApp>? Changed;

    /// <summary>Aplikasi luar terakhir yang aktif (bukan StikKu sendiri).</summary>
    public ForegroundApp? Current { get; private set; }

    public void Dispose()
    {
        if (_hook == 0)
            return;
        UnhookWinEvent(_hook);
        _hook = 0;
    }

    private void OnWinEvent(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time)
    {
        try
        {
            var app = Describe(hwnd);
            if (app is null)
                return;
            Current = app;
            Changed?.Invoke(app);
        }
        catch (Exception ex)
        {
            Log.Error("Gagal membaca jendela aktif", ex);
        }
    }

    private static ForegroundApp? Describe(nint hwnd)
    {
        if (hwnd == 0)
            return null;
        GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == 0 || (int)pid == Environment.ProcessId)
            return null;
        return new ForegroundApp((int)pid, ProcessInfo.GetExeName((int)pid), ProcessInfo.IsElevated((int)pid));
    }
}
