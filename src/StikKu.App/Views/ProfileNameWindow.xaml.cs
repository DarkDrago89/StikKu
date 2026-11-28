using System.Windows;
using StikKu.Core.Profiles;

namespace StikKu.App.Views;

/// <summary>Pilihan keluaran untuk ComboBox.</summary>
public sealed record OutputOption(OutputKind Kind, string Label)
{
    public static IReadOnlyList<OutputOption> All { get; } =
    [
        new(OutputKind.Xbox360, "Stik X"),
        new(OutputKind.DualShock4, "Stik D"),
        new(OutputKind.KeyboardMouse, "Keyboard + Mouse"),
        new(OutputKind.Off, "Mati"),
    ];
}

/// <summary>Dialog nama profil: untuk profil baru (dengan pilihan keluaran) dan ganti nama.</summary>
public partial class ProfileNameWindow : Window
{
    private readonly Func<string, string?> _validate;

    private ProfileNameWindow(string title, string initialName, bool askOutput, Func<string, string?> validate)
    {
        InitializeComponent();
        Title = title;
        _validate = validate;
        NameBox.Text = initialName;
        OutputPanel.Visibility = askOutput ? Visibility.Visible : Visibility.Collapsed;
        OutputBox.ItemsSource = OutputOption.All;
        OutputBox.SelectedValue = OutputKind.Xbox360;
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    /// <summary>null bila dibatalkan.</summary>
    public static (string Name, OutputKind Output)? Ask(
        Window? owner, string title, string initialName, bool askOutput, Func<string, string?> validate)
    {
        var window = new ProfileNameWindow(title, initialName, askOutput, validate) { Owner = owner };
        return window.ShowDialog() == true
            ? (window.NameBox.Text.Trim(), (OutputKind)window.OutputBox.SelectedValue)
            : null;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var error = _validate(NameBox.Text);
        if (error is not null)
        {
            ErrorText.Text = error;
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        DialogResult = true;
    }
}
