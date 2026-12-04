using System.Text.Json.Serialization;
using PrestaLibrosApp.Helpers;
using PrestaLibrosApp.Services;
using SQLite;

namespace PrestaLibrosApp.Models;

public class Prestamo
{
    [PrimaryKey]
    public int Id { get; set; }
    public int LibroId { get; set; }
    public string LibroTitulo { get; set; } = "";
    public int UsuarioId { get; set; }
    public string UsuarioNombre { get; set; } = "";
    public DateTime FechaPrestamo { get; set; }
    public DateTime FechaLimite { get; set; }
    public DateTime? FechaDevolucion { get; set; }
    public int Renovaciones { get; set; }
    public EstadoPrestamo Estado { get; set; }

    [Ignore, JsonIgnore]
    public bool EstaVencido => ReglasPrestamo.EstaVencido(this);

    [Ignore, JsonIgnore]
    public string EstadoTexto
    {
        get
        {
            if (Estado == EstadoPrestamo.Devuelto) return "Devuelto";
            if (EstaVencido) return "Vencido";
            return "Activo";
        }
    }

    [Ignore, JsonIgnore]
    public string FechasTexto
    {
        get
        {
            if (Estado == EstadoPrestamo.Devuelto && FechaDevolucion is not null)
                return "Devuelto el " + Fechas.Corta(FechaDevolucion.Value);
            return "Vence el " + Fechas.Corta(FechaLimite);
        }
    }
}

public enum EstadoPrestamo { Activo, Devuelto }
