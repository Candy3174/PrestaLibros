using PrestaLibrosApp.Models;

namespace PrestaLibrosApp.Services;

// Todas las reglas del negocio en un solo lugar.
// La app las usa para habilitar o deshabilitar botones (CanExecute);
// el servidor revisa las mismas en Reglas.cs de la API.
public static class ReglasPrestamo
{
    public const int DiasPrestamo = 7;
    public const int MaxPrestamosActivos = 3;
    public const int MaxRenovaciones = 1;

    // vencido = sigue activo y ya paso la fecha limite (no se guarda, se calcula)
    public static bool EstaVencido(Prestamo p)
    {
        return p.Estado == EstadoPrestamo.Activo && p.FechaLimite < DateTime.UtcNow;
    }

    // un lector puede pedir un libro si quedan ejemplares, si no lo tiene ya
    // y si no ha llegado al maximo de prestamos activos
    public static bool PuedePedir(Libro libro, List<Prestamo> misPrestamos)
    {
        var activos = misPrestamos.Where(p => p.Estado == EstadoPrestamo.Activo).ToList();

        return libro.Disponibles > 0
            && activos.Count < MaxPrestamosActivos
            && !activos.Any(p => p.LibroId == libro.Id);
    }

    // se renueva una sola vez y solo si todavia no se vence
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

    // un libro solo se puede borrar si nadie lo tiene prestado
    public static bool PuedeEliminar(Libro libro)
    {
        return libro.Disponibles == libro.Ejemplares;
    }
}
