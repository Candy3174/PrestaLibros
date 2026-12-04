using System.Globalization;

namespace PrestaLibrosApp.Converters;

public class EstadoAColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            "Vencido" => Color.FromArgb("#C62828"),
            "Devuelto" => Color.FromArgb("#6E6E6E"),
            _ => Color.FromArgb("#2E7D32"),
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
