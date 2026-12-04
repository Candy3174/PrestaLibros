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

    public async Task<bool> EntrarAsync(string usuario, string clave)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", new { usuario, clave });
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            return false;
        resp.EnsureSuccessStatusCode();

        var datos = await resp.Content.ReadFromJsonAsync<RespuestaLogin>();
        if (datos is null) return false;

        await SecureStorage.Default.SetAsync("token", datos.Token);

        await _local.BorrarTodoAsync();
        await _local.GuardarSesionAsync(new SesionGuardada
        {
            UsuarioId = datos.UsuarioId,
            NombreUsuario = usuario,
            Nombre = datos.Nombre,
            Rol = datos.Rol,
            Expira = datos.Expira
        });

        Preferences.Default.Set("ultimo_usuario", usuario);

        LlenarSesion(datos.UsuarioId, datos.Nombre, datos.Rol);
        return true;
    }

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
