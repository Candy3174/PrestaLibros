namespace PrestaLibrosAPI.Datos;

public class Prestamo
{
    public int Id { get; set; }
    public int LibroId { get; set; }      // llave foranea a Libros
    public int UsuarioId { get; set; }    // llave foranea a Usuarios
    public DateTime FechaPrestamo { get; set; }       // todas las fechas en UTC
    public DateTime FechaLimite { get; set; }
    public DateTime? FechaDevolucion { get; set; }    // null mientras no se devuelve
    public int Renovaciones { get; set; }
    public EstadoPrestamo Estado { get; set; } = EstadoPrestamo.Activo;
}

// "Vencido" no se guarda: es un prestamo Activo cuya FechaLimite ya paso
public enum EstadoPrestamo { Activo, Devuelto }
