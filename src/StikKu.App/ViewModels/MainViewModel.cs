using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StikKu.App.Engine;
using StikKu.App.Platform;
using StikKu.Core.Input;
using StikKu.Core.Profiles;
using StikKu.Core.Runtime;

namespace StikKu.App.ViewModels;

/// <summary>ViewModel jendela utama. Status diperbarui ~30×/detik dari snapshot loop input.</summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private const string ViGEmReleasesUrl = "https://github.com/nefarius/ViGEmBus/releases";
    private static readonly PadChoice AutoPad = new(null, "Otomatis (terakhir dipakai)");

    private readonly StikKuController _controller;
    private readonly DispatcherTimer _timer;
    private bool _syncing;
    private int _driverCheckCountdown;
    private string _padSignature = "";

    public MainViewModel(StikKuController controller)
    {
        _controller = controller;
        PadChoices.Add(AutoPad);
        SelectedPad = AutoPad;
        ViGEmInstalled = DriverStatus.ViGEmBusInstalled;

        RebuildProfiles();
        controller.ProfilesChanged += RebuildProfiles;
        controller.ActiveProfileChanged += RefreshMarkers;

        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(33) };
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
    }

    public TesterViewModel Tester { get; } = new();
    public ObservableCollection<ProfileItemViewModel> Profiles { get; } = [];
    public ObservableCollection<PadChoice> PadChoices { get; } = [];

    [ObservableProperty]
    public partial ProfileItemViewModel? SelectedProfile { get; set; }

    [ObservableProperty]
    public partial OutputKind SelectedOutput { get; set; }

    [ObservableProperty]
    public partial PadChoice? SelectedPad { get; set; }

    [ObservableProperty]
    public partial bool HasMultiplePads { get; set; }

    [ObservableProperty]
    public partial string PadText { get; set; } = "Tidak ada stik";

    [ObservableProperty]
    public partial string SessionText { get; set; } = "";

    [ObservableProperty]
    public partial bool ViGEmInstalled { get; set; }

    public bool ViGEmMissing => !ViGEmInstalled;
    public string ViGEmText => ViGEmInstalled ? "✓ terpasang" : "✗ belum terpasang";

    /// <summary>False untuk profil bawaan "Mati": keluarannya dikunci.</summary>
    public bool CanEditOutput => SelectedProfile is { } p && ProfileEdits.CanChangeOutput(p.Profile);

    /// <summary>Stik X/D butuh profil yang boleh diubah dan driver ViGEmBus.</summary>
    public bool CanPickVirtualPad => CanEditOutput && ViGEmInstalled;

    public bool OutputLocked => SelectedProfile is not null && !CanEditOutput;

    public void Dispose()
    {
        _timer.Stop();
        _controller.ProfilesChanged -= RebuildProfiles;
        _controller.ActiveProfileChanged -= RefreshMarkers;
    }

    [RelayCommand]
    private void OpenViGEmDownload() =>
        Process.Start(new ProcessStartInfo(ViGEmReleasesUrl) { UseShellExecute = true });

    partial void OnViGEmInstalledChanged(bool value)
    {
        OnPropertyChanged(nameof(ViGEmMissing));
        OnPropertyChanged(nameof(ViGEmText));
        OnPropertyChanged(nameof(CanPickVirtualPad));
    }

    partial void OnSelectedProfileChanged(ProfileItemViewModel? value)
    {
        _syncing = true;
        SelectedOutput = value?.Profile.Output ?? OutputKind.Off;
        _syncing = false;
        Tester.SetPreviewProfile(value?.Profile);
        OnPropertyChanged(nameof(CanEditOutput));
        OnPropertyChanged(nameof(CanPickVirtualPad));
        OnPropertyChanged(nameof(OutputLocked));
    }

    partial void OnSelectedOutputChanged(OutputKind value)
    {
        if (_syncing || SelectedProfile is not { } item || item.Profile.Output == value)
            return;
        if (!ProfileEdits.CanChangeOutput(item.Profile))
            return;
        var updated = ProfileEdits.ChangeOutput(item.Profile, value);
        // Disimpan setelah binding RadioButton selesai, supaya daftar profil tidak dibangun ulang di tengah klik.
        Application.Current.Dispatcher.BeginInvoke(() => _controller.SaveProfile(updated));
    }

    partial void OnSelectedPadChanged(PadChoice? value)
    {
        if (value is not null)
            _controller.SelectPad(value.InstanceId);
    }

    private void RebuildProfiles()
    {
        var selectedName = SelectedProfile?.Name ?? _controller.ActiveProfileName;
        Profiles.Clear();
        foreach (var p in _controller.Profiles)
            Profiles.Add(new ProfileItemViewModel(p));
        RefreshMarkers();
        SelectedProfile =
            Profiles.FirstOrDefault(p => string.Equals(p.Name, selectedName, StringComparison.OrdinalIgnoreCase))
            ?? Profiles.FirstOrDefault();
    }

    private void RefreshMarkers()
    {
        foreach (var item in Profiles)
        {
            item.IsActive = string.Equals(item.Name, _controller.ActiveProfileName, StringComparison.OrdinalIgnoreCase);
            item.IsFallback = string.Equals(item.Name, _controller.Settings.FallbackProfile, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void Refresh()
    {
        var snapshot = _controller.Snapshot;
        Tester.Update(snapshot.Input, (float)_timer.Interval.TotalSeconds);
        PadText = snapshot.ActivePad is { } pad
            ? $"{pad.Name} · mode {ModeLetter(pad.Kind)}"
            : "Tidak ada stik terdeteksi. Colokkan stik (USB/Bluetooth) dan pastikan menyala.";
        SessionText = StatusText.Describe(snapshot.Status);
        UpdatePadChoices(snapshot.Pads);

        if (--_driverCheckCountdown <= 0)
        {
            _driverCheckCountdown = 150; // ±5 detik
            ViGEmInstalled = DriverStatus.ViGEmBusInstalled;
        }
    }

    private void UpdatePadChoices(IReadOnlyList<PadInfo> pads)
    {
        var signature = string.Join("|", pads.Select(p => p.InstanceId));
        if (signature == _padSignature)
            return;
        _padSignature = signature;

        var selectedId = SelectedPad?.InstanceId;
        PadChoices.Clear();
        PadChoices.Add(AutoPad);
        foreach (var p in pads)
            PadChoices.Add(new PadChoice(p.InstanceId, $"{p.Name} (mode {ModeLetter(p.Kind)})"));
        SelectedPad = PadChoices.FirstOrDefault(c => c.InstanceId == selectedId) ?? AutoPad;
        HasMultiplePads = pads.Count > 1;
    }

    private static string ModeLetter(PadKind kind) => kind == PadKind.XInput ? "X" : "D";
}
