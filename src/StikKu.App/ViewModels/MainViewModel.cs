using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StikKu.App.Engine;
using StikKu.App.Platform;
using StikKu.App.Views;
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
    private string? _selectAfterRebuild;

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
    [NotifyCanExecuteChangedFor(nameof(RenameProfileCommand))]
    [NotifyCanExecuteChangedFor(nameof(DuplicateProfileCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteProfileCommand))]
    [NotifyCanExecuteChangedFor(nameof(SetFallbackCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddRunningAppCommand))]
    [NotifyCanExecuteChangedFor(nameof(BrowseExeCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveAppCommand))]
    public partial ProfileItemViewModel? SelectedProfile { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveAppCommand))]
    public partial string? SelectedApp { get; set; }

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

    // ---------- Kelola profil ----------

    private static Window? Owner => Application.Current.MainWindow;

    [RelayCommand]
    private void NewProfile()
    {
        var answer = ProfileNameWindow.Ask(Owner, "Profil baru", "", askOutput: true,
            name => ProfileNames.Validate(name, _controller.Names, null));
        if (answer is not { } a)
            return;
        _selectAfterRebuild = a.Name;
        ShowError(_controller.CreateProfile(a.Name, a.Output));
    }

    [RelayCommand(CanExecute = nameof(CanRename))]
    private void RenameProfile()
    {
        var oldName = SelectedProfile!.Name;
        var answer = ProfileNameWindow.Ask(Owner, "Ganti nama profil", oldName, askOutput: false,
            name => ProfileNames.Validate(name, _controller.Names, oldName));
        if (answer is not { } a)
            return;
        _selectAfterRebuild = a.Name;
        ShowError(_controller.RenameProfile(oldName, a.Name));
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void DuplicateProfile()
    {
        var name = SelectedProfile!.Name;
        _selectAfterRebuild = ProfileNames.UniqueCopyName(name, _controller.Names);
        _controller.DuplicateProfile(name);
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void DeleteProfile()
    {
        var name = SelectedProfile!.Name;
        var confirm = MessageBox.Show(Owner!, $"Hapus profil \"{name}\"?", "StikKu",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm == MessageBoxResult.Yes)
            ShowError(_controller.DeleteProfile(name));
    }

    [RelayCommand(CanExecute = nameof(CanSetFallback))]
    private void SetFallback()
    {
        _selectAfterRebuild = SelectedProfile!.Name;
        _controller.SetFallback(SelectedProfile.Name);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void AddRunningApp()
    {
        if (ProcessPickerWindow.Pick(Owner) is { } exe)
            AddApp(exe);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void BrowseExe()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Pilih file .exe game atau aplikasi",
            Filter = "Program (*.exe)|*.exe",
        };
        if (dialog.ShowDialog(Owner) == true)
            AddApp(Path.GetFileName(dialog.FileName));
    }

    [RelayCommand(CanExecute = nameof(CanRemoveApp))]
    private void RemoveApp()
    {
        var profile = SelectedProfile!.Profile;
        var app = SelectedApp;
        _selectAfterRebuild = profile.Name;
        _controller.SaveProfile(profile with
        {
            Apps = profile.Apps.Where(a => !string.Equals(a, app, StringComparison.OrdinalIgnoreCase)).ToList(),
        });
    }

    private void AddApp(string exe)
    {
        var profile = SelectedProfile!.Profile;
        if (profile.Apps.Any(a => string.Equals(a, exe, StringComparison.OrdinalIgnoreCase)))
            return;
        _selectAfterRebuild = profile.Name;
        _controller.SaveProfile(profile with { Apps = [.. profile.Apps, exe] });
    }

    private bool HasSelection() => SelectedProfile is not null;
    private bool CanRename() => SelectedProfile is { } p && !ProfileEdits.IsBuiltInOff(p.Profile);
    private bool CanDelete() => SelectedProfile is { } p && !ProfileEdits.IsBuiltInOff(p.Profile) && !p.IsFallback;
    private bool CanSetFallback() => SelectedProfile is { IsFallback: false };
    private bool CanRemoveApp() => SelectedProfile is not null && SelectedApp is not null;

    private static void ShowError(string? error)
    {
        if (error is not null)
            MessageBox.Show(error, "StikKu", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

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
        var selectedName = _selectAfterRebuild ?? SelectedProfile?.Name ?? _controller.ActiveProfileName;
        _selectAfterRebuild = null;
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
