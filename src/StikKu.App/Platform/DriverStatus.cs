using System.IO;
using Microsoft.Win32;

namespace StikKu.App.Platform;

/// <summary>Mengecek driver yang dipasang pemilik sendiri (StikKu tidak pernah memasang driver).</summary>
public static class DriverStatus
{
    public static bool ViGEmBusInstalled => IsServiceInstalled("ViGEmBus");

    public static bool HidHideInstalled => IsServiceInstalled("HidHide");

    /// <summary>Lokasi HidHide Configuration Client bawaan installer, bila ada.</summary>
    public static string? HidHideClientPath
    {
        get
        {
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Nefarius Software Solutions", "HidHide", "x64", "HidHideClient.exe");
            return File.Exists(path) ? path : null;
        }
    }

    public static bool IsServiceInstalled(string name)
    {
        using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{name}");
        return key is not null;
    }
}
