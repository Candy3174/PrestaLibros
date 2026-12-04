using System.Net;
using System.Net.Http.Headers;

namespace PrestaLibrosApp.Services;

public class AuthHandler : DelegatingHandler
{
    private readonly SesionActual _sesion;

    public AuthHandler(SesionActual sesion)
    {
        _sesion = sesion;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await SecureStorage.Default.GetAsync("token");
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var respuesta = await base.SendAsync(request, cancellationToken);

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized && _sesion.HaySesion)
        {
            SecureStorage.Default.Remove("token");
            _sesion.UsuarioId = 0;
            _sesion.Nombre = "";
            _sesion.Rol = "";
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await Shell.Current.GoToAsync("//LoginPage");
            });
        }

        return respuesta;
    }
}
