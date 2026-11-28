using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using StikKu.App.Platform;

namespace StikKu.App.Views;

public sealed record RunningApp(string ExeName, string Title)
{
    public string Display => $"{ExeName} — {Title}";
}

/// <summary>Memilih aplikasi dari proses yang sedang punya jendela.</summary>
public partial class ProcessPickerWindow : Window
{
    private ProcessPickerWindow()
    {
        InitializeComponent();
        AppList.ItemsSource = ListRunningApps();
    }

    /// <summary>Nama .exe yang dipilih, atau null bila dibatalkan.</summary>
    public static string? Pick(Window? owner)
    {
        var window = new ProcessPickerWindow { Owner = owner };
        return window.ShowDialog() == true ? (window.AppList.SelectedItem as RunningApp)?.ExeName : null;
    }

    private void OnPick(object sender, RoutedEventArgs e)
    {
        if (AppList.SelectedItem is not null)
            DialogResult = true;
    }

    private static List<RunningApp> ListRunningApps()
    {
        var own = Environment.ProcessId;
        var apps = new List<RunningApp>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == own || process.MainWindowHandle == 0 || string.IsNullOrWhiteSpace(process.MainWindowTitle))
                        continue;
                    if (ProcessInfo.GetExeName(process.Id) is { } exe)
                        apps.Add(new RunningApp(exe, process.MainWindowTitle));
                }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
                {
                    // Proses keluar atau tidak boleh dibaca: lewati.
                }
            }
        }
        return apps.OrderBy(a => a.ExeName, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
