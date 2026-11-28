using System.IO;
using System.Runtime.InteropServices;
using StikKu.App.Platform;

namespace StikKu.App;

/// <summary>
/// `StikKu.exe --selftest`: memeriksa bagian yang hanya bisa diuji di Windows sungguhan,
/// tanpa stik fisik. Hasilnya ditulis ke logs\selftest.txt; exit code 0 bila tidak ada FAIL.
/// </summary>
public static class SelfTest
{
    public static int Run()
    {
        var report = new SelfTestReport();

        report.Check("input-struct-size", () =>
        {
            var size = Marshal.SizeOf<NativeMethods.INPUT>();
            return size == 40 ? Result.Ok("40 byte") : Result.Fail($"{size} byte, seharusnya 40");
        });

        using var factory = new ViGEmPadFactory();
        report.Check("vigembus", () => factory.IsAvailable
            ? Result.Ok("driver terpasang")
            : Result.Skip("ViGEmBus belum terpasang"));

        report.Save(AppPaths.SelfTestReport);
        return report.HasFailures ? 1 : 0;
    }

    internal enum Outcome { Ok, Fail, Skip }

    internal readonly record struct Result(Outcome Outcome, string Detail)
    {
        public static Result Ok(string detail = "") => new(Outcome.Ok, detail);
        public static Result Fail(string detail) => new(Outcome.Fail, detail);
        public static Result Skip(string detail) => new(Outcome.Skip, detail);
    }

    internal sealed class SelfTestReport
    {
        private readonly List<string> _lines = [];

        public bool HasFailures { get; private set; }

        /// <summary>Menjalankan satu pemeriksaan; exception dihitung sebagai FAIL.</summary>
        public void Check(string name, Func<Result> check)
        {
            Result result;
            try
            {
                result = check();
            }
            catch (Exception ex)
            {
                result = Result.Fail($"{ex.GetType().Name}: {ex.Message}");
            }

            if (result.Outcome == Outcome.Fail)
                HasFailures = true;
            var label = result.Outcome.ToString().ToUpperInvariant();
            _lines.Add(result.Detail.Length > 0 ? $"{label} {name}: {result.Detail}" : $"{label} {name}");
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllLines(path, _lines);
        }
    }
}
