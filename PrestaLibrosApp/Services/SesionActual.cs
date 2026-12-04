namespace PrestaLibrosApp.Services;

public class SesionActual
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";

    public bool HaySesion => UsuarioId != 0;
    public bool EsAdmin => Rol == "admin";
}
