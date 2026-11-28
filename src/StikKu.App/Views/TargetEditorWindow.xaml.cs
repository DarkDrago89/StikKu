using System.Windows;
using System.Windows.Controls;
using StikKu.Core.Input;
using StikKu.Core.Output;
using StikKu.Core.Profiles;

namespace StikKu.App.Views;

/// <summary>Dialog untuk mengubah tujuan satu kontrol stik. Jenis yang ditawarkan sesuai sumber dan keluaran profil.</summary>
public partial class TargetEditorWindow : Window
{
    private sealed record KindOption(TargetKind Kind, string Label);
    private sealed record Choice(object Value, string Label);

    private readonly bool _analogSource;
    private BindingTarget? _result;

    // Kontrol editor yang sedang tampil (tergantung jenis).
    private ComboBox? _choiceBox;
    private KeyCaptureBox? _keyBox;
    private TextBox? _manualKeys;
    private KeyCaptureBox[]? _directionBoxes;
    private Slider? _threshold;
    private Slider? _speed;
    private CheckBox? _diagonals;

    private TargetEditorWindow(Source source, OutputKind output, BindingTarget? current)
    {
        InitializeComponent();
        HeaderText.Text = $"Kontrol: {BindingText.SourceLabel(source)}";
        _analogSource = source.Kind() == SourceKind.Trigger;

        var kinds = TargetKinds.For(source.Kind(), output);
        KindBox.ItemsSource = kinds.Select(k => new KindOption(k, TargetKinds.Label(k))).ToList();
        var currentKind = TargetKinds.KindOf(current);
        if (!kinds.Contains(currentKind))
        {
            currentKind = TargetKind.None;
            current = null;
        }
        KindBox.SelectedValue = currentKind;
        BuildEditor(currentKind, current);
        KindBox.SelectionChanged += (_, _) => BuildEditor((TargetKind)KindBox.SelectedValue, null);
    }

    /// <summary>Ok = false bila dibatalkan; Target null berarti "tidak ada" (binding dihapus).</summary>
    public static (bool Ok, BindingTarget? Target) Edit(Window? owner, Source source, OutputKind output, BindingTarget? current)
    {
        var window = new TargetEditorWindow(source, output, current) { Owner = owner };
        return window.ShowDialog() == true ? (true, window._result) : (false, null);
    }

    private void BuildEditor(TargetKind kind, BindingTarget? current)
    {
        _choiceBox = null; _keyBox = null; _manualKeys = null; _directionBoxes = null;
        _threshold = null; _speed = null; _diagonals = null;
        ErrorText.Visibility = Visibility.Collapsed;

        var target = current ?? (kind == TargetKind.None ? null : TargetKinds.DefaultTarget(kind));
        var panel = new StackPanel();
        switch (target)
        {
            case PadButtonTarget pb:
                AddChoice(panel, "Tombol", Enum.GetValues<PadButton>().Select(b => new Choice(b, BindingText.PadButtonLabel(b))), pb.Button);
                if (_analogSource) AddThreshold(panel, pb.Threshold);
                break;
            case PadTriggerTarget pt:
                AddChoice(panel, "Trigger", [new Choice(PadTrigger.Left, "LT"), new Choice(PadTrigger.Right, "RT")], pt.Trigger);
                break;
            case PadStickTarget ps:
                AddChoice(panel, "Analog", [new Choice(PadStick.Left, "Analog kiri"), new Choice(PadStick.Right, "Analog kanan")], ps.Stick);
                break;
            case KeyTarget kt:
                panel.Children.Add(Label("Klik kotak lalu tekan tombolnya"));
                _keyBox = new KeyCaptureBox { Chord = kt.Keys };
                panel.Children.Add(_keyBox);
                panel.Children.Add(Label("…atau ketik manual (untuk kombinasi yang ditangkap Windows, mis. Alt+Tab)"));
                _manualKeys = new TextBox();
                panel.Children.Add(_manualKeys);
                if (_analogSource) AddThreshold(panel, kt.Threshold);
                break;
            case MouseButtonTarget mb:
                AddChoice(panel, "Tombol mouse",
                    Enum.GetValues<MouseButton>().Select(b => new Choice(b, OutputDescriber.MouseButtonLabel(b))), mb.Button);
                if (_analogSource) AddThreshold(panel, mb.Threshold);
                break;
            case StickKeysTarget sk:
                string[] titles = ["Atas", "Bawah", "Kiri", "Kanan"];
                string[] values = [sk.Up, sk.Down, sk.Left, sk.Right];
                _directionBoxes = new KeyCaptureBox[4];
                for (int i = 0; i < 4; i++)
                {
                    panel.Children.Add(Label(titles[i]));
                    _directionBoxes[i] = new KeyCaptureBox { Chord = values[i] };
                    panel.Children.Add(_directionBoxes[i]);
                }
                AddThreshold(panel, sk.Threshold);
                _diagonals = new CheckBox { Content = "Boleh diagonal (dua tombol sekaligus)", IsChecked = sk.Diagonals, Margin = new Thickness(0, 8, 0, 0) };
                panel.Children.Add(_diagonals);
                break;
            case MouseMoveTarget mm:
                AddSpeed(panel, "Kecepatan (piksel/detik saat didorong penuh)", 200, 4000, 100, mm.Speed);
                break;
            case ScrollTarget st:
                AddSpeed(panel, "Kecepatan (notch/detik saat didorong penuh)", 1, 30, 1, st.Speed);
                break;
            default:
                panel.Children.Add(Label("Kontrol ini tidak mengirim apa pun."));
                break;
        }
        EditorHost.Content = panel;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var kind = (TargetKind)KindBox.SelectedValue;
        string? error = null;
        _result = kind switch
        {
            TargetKind.None => null,
            TargetKind.PadButton => new PadButtonTarget((PadButton)Selected(), Threshold()),
            TargetKind.PadTrigger => new PadTriggerTarget((PadTrigger)Selected()),
            TargetKind.PadStick => new PadStickTarget((PadStick)Selected()),
            TargetKind.MouseButton => new MouseButtonTarget((MouseButton)Selected(), Threshold()),
            TargetKind.MouseMove => new MouseMoveTarget((float)_speed!.Value),
            TargetKind.Scroll => new ScrollTarget((float)_speed!.Value),
            TargetKind.Key => KeyResult(ref error),
            TargetKind.StickKeys => new StickKeysTarget(
                _directionBoxes![0].Chord, _directionBoxes[1].Chord, _directionBoxes[2].Chord, _directionBoxes[3].Chord,
                Threshold(), _diagonals!.IsChecked == true),
            _ => null,
        };
        if (error is not null)
        {
            ErrorText.Text = error;
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        DialogResult = true;
    }

    private KeyTarget? KeyResult(ref string? error)
    {
        var manual = _manualKeys!.Text.Trim();
        var chord = manual.Length > 0 ? manual : _keyBox!.Chord;
        if (!KeyNames.TryParseChord(chord, out var keys))
        {
            error = manual.Length > 0
                ? $"Kombinasi \"{manual}\" tidak dikenal. Contoh yang benar: Alt+Tab, Ctrl+Shift+Esc, F5."
                : "Klik kotak lalu tekan tombolnya dulu.";
            return null;
        }
        return new KeyTarget(KeyNames.FormatChord(keys), Threshold());
    }

    private object Selected() => _choiceBox!.SelectedValue;
    private float Threshold() => _threshold is null ? 0.5f : (float)Math.Round(_threshold.Value, 2);

    private void AddChoice(Panel panel, string title, IEnumerable<Choice> choices, object selected)
    {
        panel.Children.Add(Label(title));
        _choiceBox = new ComboBox { ItemsSource = choices.ToList(), DisplayMemberPath = "Label", SelectedValuePath = "Value", SelectedValue = selected };
        panel.Children.Add(_choiceBox);
    }

    private void AddThreshold(Panel panel, float value)
    {
        var label = Label("");
        _threshold = new Slider { Minimum = 0.1, Maximum = 0.9, TickFrequency = 0.05, IsSnapToTickEnabled = true, Value = value };
        _threshold.ValueChanged += (_, _) => label.Text = $"Aktif mulai: {_threshold.Value:P0} ditekan/didorong";
        label.Text = $"Aktif mulai: {value:P0} ditekan/didorong";
        panel.Children.Add(label);
        panel.Children.Add(_threshold);
    }

    private void AddSpeed(Panel panel, string title, double min, double max, double step, float value)
    {
        var label = Label("");
        _speed = new Slider { Minimum = min, Maximum = max, TickFrequency = step, IsSnapToTickEnabled = true, Value = value };
        _speed.ValueChanged += (_, _) => label.Text = $"{title}: {_speed.Value:0}";
        label.Text = $"{title}: {value:0}";
        panel.Children.Add(label);
        panel.Children.Add(_speed);
    }

    private static TextBlock Label(string text) => new() { Text = text, Margin = new Thickness(0, 8, 0, 4), TextWrapping = TextWrapping.Wrap };
}
