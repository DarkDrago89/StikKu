using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using static StikKu.App.Platform.NativeMethods;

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

    /// <summary>Nama file .exe proses (mis. "Palworld-WinGDK-Shipping.exe"), atau null bila tidak terbaca.</summary>
    public static string? GetExeName(int pid)
    {
        var handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)pid);
        if (handle == 0)
            return FallbackExeName(pid);
        try
        {
            var buffer = new char[1024];
            uint size = (uint)buffer.Length;
            return QueryFullProcessImageName(handle, 0, buffer, ref size)
                ? Path.GetFileName(new string(buffer, 0, (int)size))
                : FallbackExeName(pid);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    /// <summary>
    /// True bila proses berjalan sebagai Administrator. Token yang tidak boleh dibuka
    /// (akses ditolak) juga dianggap Administrator, karena itulah kasus yang memblokir SendInput.
    /// </summary>
    public static bool IsElevated(int pid)
    {
        var handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)pid);
        if (handle == 0)
            return Marshal.GetLastPInvokeError() == ERROR_ACCESS_DENIED;
        try
        {
            if (!OpenProcessToken(handle, TOKEN_QUERY, out var token))
                return Marshal.GetLastPInvokeError() == ERROR_ACCESS_DENIED;
            try
            {
                return GetTokenInformation(token, TokenElevation, out uint elevated, sizeof(uint), out _) && elevated != 0;
            }
            finally
            {
                CloseHandle(token);
            }
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    public static bool IsCurrentProcessElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static string? FallbackExeName(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            return p.ProcessName + ".exe";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }
}
