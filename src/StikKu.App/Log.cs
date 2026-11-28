using System.IO;

namespace StikKu.App;

/// <summary>
/// Log sederhana ke logs\stikku-yyyyMMdd.log; hanya 7 file terbaru yang disimpan.
/// Menulis log tidak boleh pernah menjatuhkan app, jadi kegagalan I/O diabaikan.
/// </summary>
public static class Log
{
    private const int KeepFiles = 7;
    private static readonly Lock Gate = new();
    private static bool _pruned;

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message}: {ex}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppPaths.Logs);
                if (!_pruned)
                {
                    Prune();
                    _pruned = true;
                }
                var file = Path.Combine(AppPaths.Logs, $"stikku-{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(file, $"{DateTime.Now:HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Sengaja diabaikan.
        }
    }

    private static void Prune()
    {
        var old = new DirectoryInfo(AppPaths.Logs)
            .GetFiles("stikku-*.log")
            .OrderByDescending(f => f.Name)
            .Skip(KeepFiles);
        foreach (var f in old)
            f.Delete();
    }
}
