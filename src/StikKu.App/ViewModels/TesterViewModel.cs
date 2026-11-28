using CommunityToolkit.Mvvm.ComponentModel;
using StikKu.Core.Input;
using StikKu.Core.Mapping;
using StikKu.Core.Output;
using StikKu.Core.Profiles;

namespace StikKu.App.ViewModels;

/// <summary>
/// Tes langsung: gambar stik dari input fisik, plus pratinjau keluaran untuk profil yang
/// dipilih di daftar. Pratinjau dihitung dengan Mapper lokal dan tidak mengirim apa pun.
/// </summary>
public sealed partial class TesterViewModel : ObservableObject
{
    private Mapper? _preview;
    private OutputKind _previewOutput = OutputKind.Off;

    [ObservableProperty]
    public partial GamepadState Input { get; set; }

    [ObservableProperty]
    public partial string OutputText { get; set; } = "";

    public void SetPreviewProfile(Profile? profile)
    {
        _preview = profile is null ? null : new Mapper(CompiledProfile.Compile(profile));
        _previewOutput = profile?.Output ?? OutputKind.Off;
    }

    public void Update(GamepadState input, float dtSeconds)
    {
        Input = input;
        OutputText = _preview is null ? "" : OutputDescriber.Describe(_preview.Tick(input, dtSeconds), _previewOutput);
    }
}
