using System.Windows;

namespace StikKu.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // `StikKu.exe --selftest`: jalankan pemeriksaan tanpa UI lalu keluar dengan exit code hasilnya.
        if (e.Args.Contains("--selftest"))
        {
            Shutdown(SelfTest.Run());
            return;
        }

        new MainWindow().Show();
    }
}
