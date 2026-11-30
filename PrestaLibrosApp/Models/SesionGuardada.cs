using SQLite;

namespace PrestaLibrosApp.Models;

// La sesion se guarda en SQLite para que al volver a abrir la app
// no haya que entrar otra vez (mientras el token no venza)
public class SesionGuardada
{
    [PrimaryKey]
    public int UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";
    public DateTime Expira { get; set; }   // en UTC, igual que el token
}
