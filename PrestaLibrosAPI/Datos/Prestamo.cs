namespace PrestaLibrosAPI.Datos;

public class Prestamo
{
    public int Id { get; set; }
    public int LibroId { get; set; }
    public int UsuarioId { get; set; }
    public DateTime FechaPrestamo { get; set; }
    public DateTime FechaLimite { get; set; }
    public DateTime? FechaDevolucion { get; set; }
    public int Renovaciones { get; set; }
    public EstadoPrestamo Estado { get; set; } = EstadoPrestamo.Activo;
}

public enum EstadoPrestamo { Activo, Devuelto }
