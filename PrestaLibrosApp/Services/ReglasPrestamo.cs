using PrestaLibrosApp.Models;

namespace PrestaLibrosApp.Services;

public static class ReglasPrestamo
{
    public const int DiasPrestamo = 7;
    public const int MaxPrestamosActivos = 3;
    public const int MaxRenovaciones = 1;

    public static bool EstaVencido(Prestamo p)
    {
        return p.Estado == EstadoPrestamo.Activo && p.FechaLimite < DateTime.UtcNow;
    }

    public static bool PuedePedir(Libro libro, List<Prestamo> misPrestamos)
    {
        var activos = misPrestamos.Where(p => p.Estado == EstadoPrestamo.Activo).ToList();

        return libro.Disponibles > 0
            && activos.Count < MaxPrestamosActivos
            && !activos.Any(p => p.LibroId == libro.Id);
    }

    public static bool PuedeRenovar(Prestamo p)
    {
        return p.Estado == EstadoPrestamo.Activo
            && !EstaVencido(p)
            && p.Renovaciones < MaxRenovaciones;
    }

    public static bool PuedeDevolver(Prestamo p)
    {
        return p.Estado == EstadoPrestamo.Activo;
    }

    public static bool PuedeEliminar(Libro libro)
    {
        return libro.Disponibles == libro.Ejemplares;
    }
}
