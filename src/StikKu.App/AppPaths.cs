using System.IO;

namespace StikKu.App;

/// <summary>Lokasi data StikKu di %APPDATA%\StikKu.</summary>
public static class AppPaths
{
    /// <summary>Folder root; dipakai juga oleh ProfileStore (profiles\ dan settings.json ada di sini).</summary>
    public static string Root { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StikKu");

    public static string Logs => Path.Combine(Root, "logs");

    /// <summary>Pemetaan SDL hasil wizard Kenali Stik.</summary>
    public static string MappingsFile => Path.Combine(Root, "mappings.txt");

    public static string SelfTestReport => Path.Combine(Logs, "selftest.txt");
}
