using SQLite;

namespace PrestaLibrosApp.Models;

public class SesionGuardada
{
    [PrimaryKey]
    public int UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";
    public DateTime Expira { get; set; }
}
