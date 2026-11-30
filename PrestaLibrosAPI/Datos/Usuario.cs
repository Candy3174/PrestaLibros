namespace PrestaLibrosAPI.Datos;

public class Usuario
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = "";   // con el que entra, ej. "ana"
    public string Nombre { get; set; } = "";
    public string ClaveHash { get; set; } = "";       // nunca la clave en texto
    public string Rol { get; set; } = "lector";       // "lector" o "admin"
}
