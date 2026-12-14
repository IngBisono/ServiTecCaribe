using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ServiTec.Wpf.Convertidores;

/// <summary>Colapsa el elemento cuando el valor es nulo o una cadena vacía; sirve para el mensaje de error.</summary>
public sealed class NuloAVisibilidadConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null or "" ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
