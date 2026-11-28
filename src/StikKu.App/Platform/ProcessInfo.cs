using System.ComponentModel;
using System.Diagnostics;

namespace StikKu.App.Platform;

/// <summary>Informasi proses Windows yang dibutuhkan StikKu.</summary>
public static class ProcessInfo
{
    /// <summary>True selama proses masih berjalan. Proses yang tidak boleh dibaca dianggap masih jalan.</summary>
    public static bool IsAlive(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            return !p.HasExited;
        }
        catch (ArgumentException)
        {
            return false; // tidak ada proses dengan PID itu
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (Win32Exception)
        {
            return true; // akses ditolak: proses ada tetapi terlindungi
        }
    }
}
