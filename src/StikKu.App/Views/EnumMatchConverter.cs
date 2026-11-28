using System.Globalization;
using System.Windows.Data;

namespace StikKu.App.Views;

/// <summary>
/// Untuk RadioButton yang terikat ke enum: tercentang bila nilainya sama dengan ConverterParameter.
/// RadioButton yang lepas centang tidak mengubah apa pun (Binding.DoNothing).
/// </summary>
public sealed class EnumMatchConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Equals(value, parameter);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true && parameter is not null ? parameter : Binding.DoNothing;
}
