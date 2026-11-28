using System.Diagnostics;
using System.Windows;
using StikKu.App.Platform;

namespace StikKu.App.Views;

public partial class HidHideGuideWindow : Window
{
    private const string ReleasesUrl = "https://github.com/nefarius/HidHide/releases";

    public HidHideGuideWindow()
    {
        InitializeComponent();
        OpenButton.IsEnabled = DriverStatus.HidHideClientPath is not null;
    }

    private void OnDownload(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(ReleasesUrl) { UseShellExecute = true });

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (DriverStatus.HidHideClientPath is { } path)
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
