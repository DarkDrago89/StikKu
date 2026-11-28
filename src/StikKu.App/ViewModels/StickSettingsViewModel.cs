using CommunityToolkit.Mvvm.ComponentModel;
using StikKu.Core.Input;
using StikKu.Core.Profiles;

namespace StikKu.App.ViewModels;

/// <summary>Satu baris di tabel pemetaan.</summary>
public sealed record BindingRow(Source Source, string Label, string TargetText);

/// <summary>Slider pengaturan satu analog. Nilai dibulatkan 2 desimal supaya "bawaan" tetap terdeteksi sama.</summary>
public sealed partial class StickSettingsViewModel : ObservableObject
{
    private readonly Action? _changed;

    public StickSettingsViewModel(string title, StickSettings s, Action changed)
    {
        Title = title;
        InnerDeadzone = s.InnerDeadzone;
        OuterDeadzone = s.OuterDeadzone;
        Curve = s.Curve;
        InvertX = s.InvertX;
        InvertY = s.InvertY;
        _changed = changed; // dipasang terakhir: pengisian nilai awal tidak memicu simpan
    }

    public string Title { get; }

    [ObservableProperty] public partial double InnerDeadzone { get; set; }
    [ObservableProperty] public partial double OuterDeadzone { get; set; }
    [ObservableProperty] public partial double Curve { get; set; }
    [ObservableProperty] public partial bool InvertX { get; set; }
    [ObservableProperty] public partial bool InvertY { get; set; }

    public StickSettings ToSettings() => new(
        (float)Math.Round(InnerDeadzone, 2),
        (float)Math.Round(OuterDeadzone, 2),
        (float)Math.Round(Curve, 2),
        InvertX,
        InvertY);

    partial void OnInnerDeadzoneChanged(double value) => _changed?.Invoke();
    partial void OnOuterDeadzoneChanged(double value) => _changed?.Invoke();
    partial void OnCurveChanged(double value) => _changed?.Invoke();
    partial void OnInvertXChanged(bool value) => _changed?.Invoke();
    partial void OnInvertYChanged(bool value) => _changed?.Invoke();
}
