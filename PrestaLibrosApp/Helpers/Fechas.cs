using System.Globalization;

namespace PrestaLibrosApp.Helpers;

public static class Fechas
{
    private static readonly CultureInfo Mexico = new("es-MX");

    // Las fechas llegan en UTC (del servidor o de SQLite). En pantalla van en hora local.
    // SQLite las regresa sin "Kind", pero se guardaron en UTC, por eso se marcan como UTC.
    public static DateTime ALocal(DateTime fecha)
    {
        if (fecha.Kind == DateTimeKind.Unspecified)
            fecha = DateTime.SpecifyKind(fecha, DateTimeKind.Utc);
        return fecha.ToLocalTime();
    }

    // "7 de diciembre de 2026"
    public static string Corta(DateTime fechaUtc)
    {
        return ALocal(fechaUtc).ToString("d 'de' MMMM 'de' yyyy", Mexico);
    }

    // "Lunes, 30 de noviembre de 2026" (para el encabezado, recibe la fecha local de hoy)
    public static string Larga(DateTime fechaLocal)
    {
        string texto = fechaLocal.ToString("dddd, d 'de' MMMM 'de' yyyy", Mexico);
        return char.ToUpper(texto[0]) + texto.Substring(1);
    }
}
