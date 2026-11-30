namespace PrestaLibrosApp.Services;

// Quien esta usando la app ahorita. La llena AuthService con lo que
// regresa el servidor al iniciar sesion. Solo sirve para la pantalla:
// el servidor no le cree a esto, el lee el token.
public class SesionActual
{
    public int UsuarioId { get; set; }   // 0 = nadie
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";

    public bool HaySesion => UsuarioId != 0;
    public bool EsAdmin => Rol == "admin";
}
