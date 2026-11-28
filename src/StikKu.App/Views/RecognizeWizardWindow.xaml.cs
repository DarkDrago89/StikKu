using System.Windows;
using System.Windows.Threading;
using StikKu.App.Engine;
using StikKu.App.Platform;
using StikKu.Core.Mapping;

namespace StikKu.App.Views;

/// <summary>
/// Kenali Stik: meminta pemilik menekan setiap kontrol satu per satu, lalu menyusun mapping SDL.
/// Keadaan diam diambil dari snapshot pertama, jadi stik tidak boleh disentuh saat wizard dibuka.
/// </summary>
public partial class RecognizeWizardWindow : Window
{
    private static readonly (MappingSlot Slot, string Prompt)[] Steps =
    [
        (MappingSlot.A, "Tekan tombol BAWAH di kelompok tombol kanan (posisi A Xbox)"),
        (MappingSlot.B, "Tekan tombol KANAN di kelompok tombol kanan (posisi B)"),
        (MappingSlot.X, "Tekan tombol KIRI di kelompok tombol kanan (posisi X)"),
        (MappingSlot.Y, "Tekan tombol ATAS di kelompok tombol kanan (posisi Y)"),
        (MappingSlot.LeftShoulder, "Tekan bahu kiri (LB / L1)"),
        (MappingSlot.RightShoulder, "Tekan bahu kanan (RB / R1)"),
        (MappingSlot.LeftTrigger, "Tekan trigger kiri (LT / L2) sampai penuh"),
        (MappingSlot.RightTrigger, "Tekan trigger kanan (RT / R2) sampai penuh"),
        (MappingSlot.Back, "Tekan tombol Back / Select / Share"),
        (MappingSlot.Start, "Tekan tombol Start / Options"),
        (MappingSlot.Guide, "Tekan tombol Home / Guide (Lewati bila tidak ada)"),
        (MappingSlot.LeftStick, "Klik (tekan ke dalam) analog kiri"),
        (MappingSlot.RightStick, "Klik (tekan ke dalam) analog kanan"),
        (MappingSlot.DpUp, "Tekan D-pad ATAS"),
        (MappingSlot.DpDown, "Tekan D-pad BAWAH"),
        (MappingSlot.DpLeft, "Tekan D-pad KIRI"),
        (MappingSlot.DpRight, "Tekan D-pad KANAN"),
        (MappingSlot.LeftX, "Dorong analog kiri ke KANAN"),
        (MappingSlot.LeftY, "Dorong analog kiri ke BAWAH"),
        (MappingSlot.RightX, "Dorong analog kanan ke KANAN"),
        (MappingSlot.RightY, "Dorong analog kanan ke BAWAH"),
    ];

    private readonly StikKuController _controller;
    private readonly UnmappedJoystick _joystick;
    private readonly Dictionary<MappingSlot, RawElement> _found = [];
    private readonly DispatcherTimer _timer;
    private RawJoystickState? _baseline;
    private int _step;
    private bool _waitRelease;

    public RecognizeWizardWindow(StikKuController controller, UnmappedJoystick joystick)
    {
        InitializeComponent();
        _controller = controller;
        _joystick = joystick;
        HeaderText.Text = $"Kenali stik: {joystick.Name}";
        StatusText.Text = "Jangan sentuh stik dulu, sedang membaca keadaan diam…";

        _controller.SetRawCapture(joystick.InstanceId);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _timer.Tick += (_, _) => OnTick();
        _timer.Start();
        Closed += (_, _) =>
        {
            _timer.Stop();
            _controller.SetRawCapture(null);
        };
        ShowStep();
    }

    private void OnTick()
    {
        var raw = _controller.Snapshot.Raw;
        if (raw is null)
            return;
        if (_baseline is null)
        {
            _baseline = raw;
            StatusText.Text = "Siap. Ikuti perintah di atas.";
            return;
        }
        if (_waitRelease)
        {
            // Tunggu kontrol sebelumnya dilepas supaya tidak terekam dua kali.
            if (SdlMappingBuilder.Detect(MappingSlot.A, _baseline, raw) is null)
                _waitRelease = false;
            return;
        }
        if (_step >= Steps.Length)
            return;

        var element = SdlMappingBuilder.Detect(Steps[_step].Slot, _baseline, raw);
        if (element is null)
            return;
        _found[Steps[_step].Slot] = element;
        StatusText.Text = $"Terekam. Lepaskan dulu, lalu lanjut.";
        _step++;
        _waitRelease = true;
        ShowStep();
    }

    private void OnSkip(object sender, RoutedEventArgs e)
    {
        _step++;
        ShowStep();
    }

    private void ShowStep()
    {
        if (_step >= Steps.Length)
        {
            Finish();
            return;
        }
        StepText.Text = $"Langkah {_step + 1} dari {Steps.Length}";
        PromptText.Text = Steps[_step].Prompt;
    }

    private void Finish()
    {
        _timer.Stop();
        if (_found.Count == 0)
        {
            MessageBox.Show(this, "Tidak ada kontrol yang terekam, jadi stik belum dikenali.", "Kenali Stik",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
            return;
        }
        _controller.AddGamepadMapping(SdlMappingBuilder.Build(_joystick.Guid, _joystick.Name, _found));
        MessageBox.Show(this, $"Stik dikenali! {_found.Count} kontrol terekam. Stik ini sekarang bisa dipakai di semua profil.",
            "Kenali Stik", MessageBoxButton.OK, MessageBoxImage.Information);
        DialogResult = true;
    }
}
