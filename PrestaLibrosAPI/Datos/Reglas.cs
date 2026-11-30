namespace PrestaLibrosAPI.Datos;

// Son las mismas reglas que ReglasPrestamo en la app. En la app sirven para
// deshabilitar botones, pero aqui se vuelven a revisar porque la app solo
// propone; el que decide es el servidor.
public static class Reglas
{
    public const int DiasPrestamo = 7;
    public const int MaxPrestamosActivos = 3;
    public const int MaxRenovaciones = 1;

    public static bool EstaVencido(Prestamo p)
    {
        return p.Estado == EstadoPrestamo.Activo && p.FechaLimite < DateTime.UtcNow;
    }

    public static bool PuedeRenovar(Prestamo p)
    {
        return p.Estado == EstadoPrestamo.Activo
            && !EstaVencido(p)
            && p.Renovaciones < MaxRenovaciones;
    }
}
