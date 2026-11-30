using System.Globalization;

namespace PrestaLibrosApp.Converters;

// Recibe el EstadoTexto del prestamo ("Activo", "Vencido", "Devuelto") y regresa su color
public class EstadoAColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            "Vencido" => Color.FromArgb("#C62828"),
            "Devuelto" => Color.FromArgb("#6E6E6E"),
            _ => Color.FromArgb("#2E7D32"),   // Activo
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
