using System.Globalization;

namespace PrestaLibrosApp.Helpers;

public static class Fechas
{
    private static readonly CultureInfo Mexico = new("es-MX");

    public static DateTime ALocal(DateTime fecha)
    {
        if (fecha.Kind == DateTimeKind.Unspecified)
            fecha = DateTime.SpecifyKind(fecha, DateTimeKind.Utc);
        return fecha.ToLocalTime();
    }

    public static string Corta(DateTime fechaUtc)
    {
        return ALocal(fechaUtc).ToString("d 'de' MMMM 'de' yyyy", Mexico);
    }

    public static string Larga(DateTime fechaLocal)
    {
        string texto = fechaLocal.ToString("dddd, d 'de' MMMM 'de' yyyy", Mexico);
        return char.ToUpper(texto[0]) + texto.Substring(1);
    }
}
