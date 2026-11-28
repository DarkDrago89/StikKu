using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using H.NotifyIcon;
using StikKu.App.Engine;
using StikKu.App.Platform;
using StikKu.App.ViewModels;
using StikKu.Core.Profiles;

namespace StikKu.App;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private StikKuController? _controller;
    private ForegroundWatcher? _watcher;
    private MainViewModel? _viewModel;
    private MainWindow? _window;
    private TaskbarIcon? _tray;
    private MenuItem? _trayProfileItem;
    private MenuItem? _trayEnabledItem;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // `StikKu.exe --selftest`: jalankan pemeriksaan tanpa UI lalu keluar dengan exit code hasilnya.
        if (e.Args.Contains("--selftest"))
        {
            Shutdown(SelfTest.Run());
            return;
        }

        _singleInstance = new Mutex(true, @"Local\StikKu.SingleInstance", out bool firstInstance);
        if (!firstInstance)
        {
            _singleInstance.Dispose();
            _singleInstance = null;
            MessageBox.Show("StikKu sudah berjalan. Lihat ikon di tray.", "StikKu",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        // App tetap hidup di tray walaupun jendelanya ditutup.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Kesalahan di UI", args.Exception);
            _controller?.ReleaseAll();
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            Log.Error("Kesalahan fatal", args.ExceptionObject as Exception);
            _controller?.Dispose(); // sesi melepas semua tombol dan mencabut stik virtual
        };

        _controller = new StikKuController(new ProfileStore(AppPaths.Root));
        _controller.Start();

        _watcher = new ForegroundWatcher();
        _watcher.Changed += _controller.OnForegroundChanged;
        _controller.OnForegroundChanged(_watcher.Current);

        _viewModel = new MainViewModel(_controller);
        _window = new MainWindow { DataContext = _viewModel };
        _window.Closing += (_, args) =>
        {
            if (_exiting)
                return;
            args.Cancel = true; // tutup jendela = sembunyikan ke tray
            _window.Hide();
        };

        _tray = CreateTray();
        _controller.ActiveProfileChanged += UpdateTray;
        UpdateTray();

        if (!e.Args.Contains("--minimized"))
            ShowMainWindow();
        Log.Info("StikKu dimulai.");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _viewModel?.Dispose();
        _watcher?.Dispose();
        _controller?.Dispose();
        _tray?.Dispose();
        if (_singleInstance is not null)
        {
            _singleInstance.ReleaseMutex();
            _singleInstance.Dispose();
            Log.Info("StikKu ditutup.");
        }
        base.OnExit(e);
    }

    private TaskbarIcon CreateTray()
    {
        _trayProfileItem = new MenuItem { IsEnabled = false };
        _trayEnabledItem = new MenuItem { Header = "Aktif", IsCheckable = true, IsChecked = _controller!.Settings.Enabled };
        _trayEnabledItem.Click += (_, _) => _controller.SetEnabled(_trayEnabledItem.IsChecked);
        var open = new MenuItem { Header = "Buka StikKu" };
        open.Click += (_, _) => ShowMainWindow();
        var exit = new MenuItem { Header = "Keluar" };
        exit.Click += (_, _) => ExitApp();

        var menu = new ContextMenu();
        menu.Items.Add(_trayProfileItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(_trayEnabledItem);
        menu.Items.Add(open);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);

        var tray = new TaskbarIcon
        {
            ToolTipText = "StikKu",
            ContextMenu = menu,
            IconSource = new GeneratedIconSource
            {
                Text = "S",
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)),
                FontWeight = FontWeights.Bold,
            },
        };
        tray.TrayMouseDoubleClick += (_, _) => ShowMainWindow();
        tray.ForceCreate();
        return tray;
    }

    private void UpdateTray()
    {
        if (_tray is null || _controller is null)
            return;
        var name = _controller.ActiveProfileName ?? DefaultProfiles.OffName;
        var output = _controller.Profiles.FirstOrDefault(p => p.Name == name)?.Output ?? OutputKind.Off;
        var label = $"{name} ({OutputLabel(output)})";
        _trayProfileItem!.Header = $"Profil: {label}";
        _trayEnabledItem!.IsChecked = _controller.Settings.Enabled;
        _tray.ToolTipText = _controller.Settings.Enabled ? $"StikKu · {label}" : "StikKu · nonaktif";
    }

    private void ShowMainWindow()
    {
        if (_window is null)
            return;
        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void ExitApp()
    {
        _exiting = true;
        _window?.Close();
        Shutdown();
    }

    private static string OutputLabel(OutputKind o) => o switch
    {
        OutputKind.Xbox360 => "Stik X",
        OutputKind.DualShock4 => "Stik D",
        OutputKind.KeyboardMouse => "Keyboard + Mouse",
        _ => "Mati",
    };
}
