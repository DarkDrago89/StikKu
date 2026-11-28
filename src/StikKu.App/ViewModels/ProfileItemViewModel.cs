using CommunityToolkit.Mvvm.ComponentModel;
using StikKu.Core.Profiles;

namespace StikKu.App.ViewModels;

/// <summary>Satu baris di daftar profil.</summary>
public sealed partial class ProfileItemViewModel(Profile profile) : ObservableObject
{
    public Profile Profile { get; } = profile;
    public string Name => Profile.Name;

    [ObservableProperty]
    public partial bool IsActive { get; set; }

    [ObservableProperty]
    public partial bool IsFallback { get; set; }

    /// <summary>● = sedang aktif, ⓒ = profil cadangan.</summary>
    public string Display => $"{(IsActive ? "● " : "")}{Name}{(IsFallback ? "  ⓒ" : "")}";

    public string ActiveText => IsActive ? "● profil ini sedang dipakai untuk aplikasi yang aktif" : "";

    public string AppsText => Profile.Apps.Count > 0 ? string.Join(", ", Profile.Apps) : "(belum ada aplikasi)";

    partial void OnIsActiveChanged(bool value)
    {
        OnPropertyChanged(nameof(Display));
        OnPropertyChanged(nameof(ActiveText));
    }

    partial void OnIsFallbackChanged(bool value) => OnPropertyChanged(nameof(Display));
}

/// <summary>Pilihan stik di status atas; InstanceId null = otomatis.</summary>
public sealed record PadChoice(uint? InstanceId, string Label);
