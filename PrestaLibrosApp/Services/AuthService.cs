using System.Net;
using System.Net.Http.Json;
using PrestaLibrosApp.Models;

namespace PrestaLibrosApp.Services;

public class AuthService
{
    private readonly HttpClient _http;
    private readonly SesionActual _sesion;
    private readonly BaseLocal _local;

    public AuthService(HttpClient http, SesionActual sesion, BaseLocal local)
    {
        _http = http;
        _sesion = sesion;
        _local = local;
    }

    // true = entro. false = usuario o clave incorrectos (401).
    // Si no hay red o el servidor falla sale una excepcion (la maneja el ViewModel).
    public async Task<bool> EntrarAsync(string usuario, string clave)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", new { usuario, clave });
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            return false;
        resp.EnsureSuccessStatusCode();

        var datos = await resp.Content.ReadFromJsonAsync<RespuestaLogin>();
        if (datos is null) return false;

        // el token va cifrado por el sistema operativo
        await SecureStorage.Default.SetAsync("token", datos.Token);

        // se borra lo que hubiera de otra persona y se guarda la sesion nueva
        await _local.BorrarTodoAsync();
        await _local.GuardarSesionAsync(new SesionGuardada
        {
            UsuarioId = datos.UsuarioId,
            NombreUsuario = usuario,
            Nombre = datos.Nombre,
            Rol = datos.Rol,
            Expira = datos.Expira
        });

        // para proponerlo la proxima vez en el login
        Preferences.Default.Set("ultimo_usuario", usuario);

        LlenarSesion(datos.UsuarioId, datos.Nombre, datos.Rol);
        return true;
    }

    // Al abrir la app: si quedo una sesion guardada y su token no ha vencido, se usa.
    public async Task<bool> RecuperarSesionAsync()
    {
        var guardada = await _local.LeerSesionAsync();
        var token = await SecureStorage.Default.GetAsync("token");

        if (guardada is null || string.IsNullOrEmpty(token))
            return false;
        if (guardada.Expira <= DateTime.UtcNow)
            return false;

        LlenarSesion(guardada.UsuarioId, guardada.Nombre, guardada.Rol);
        return true;
    }

    public async Task SalirAsync()
    {
        SecureStorage.Default.Remove("token");
        await _local.BorrarTodoAsync();
        LlenarSesion(0, "", "");
    }

    private void LlenarSesion(int id, string nombre, string rol)
    {
        _sesion.UsuarioId = id;
        _sesion.Nombre = nombre;
        _sesion.Rol = rol;
    }

    private record RespuestaLogin(string Token, int UsuarioId, string Nombre, string Rol, DateTime Expira);
}
