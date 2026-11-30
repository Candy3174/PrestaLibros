using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrestaLibrosApp.Services;

namespace PrestaLibrosApp.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _auth;

    [ObservableProperty] private string _usuario = "";
    [ObservableProperty] private string _clave = "";
    [ObservableProperty] private string _mensajeError = "";
    [ObservableProperty] private bool _cargando;

    public LoginViewModel(AuthService auth)
    {
        _auth = auth;
        // recordar usuario: se propone el ultimo que entro
        Usuario = Preferences.Default.Get("ultimo_usuario", "");
    }

    // Se llama cada vez que aparece el login. Si hay una sesion guardada
    // que no ha vencido, entra directo sin pedir la clave otra vez.
    [RelayCommand]
    private async Task RevisarSesionAsync()
    {
        if (await _auth.RecuperarSesionAsync())
            await Shell.Current.GoToAsync("//LibrosPage");
    }

    [RelayCommand]
    private async Task EntrarAsync()
    {
        if (string.IsNullOrWhiteSpace(Usuario) || string.IsNullOrWhiteSpace(Clave))
        {
            MensajeError = "Escribe tu usuario y tu contraseña";
            return;
        }

        try
        {
            Cargando = true;
            MensajeError = "";

            bool entro = await _auth.EntrarAsync(Usuario.Trim(), Clave);
            if (entro)
            {
                Clave = "";
                await Shell.Current.GoToAsync("//LibrosPage");
            }
            else
            {
                MensajeError = "Usuario o contraseña incorrectos";
            }
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // no hubo respuesta: sin red o la API apagada
            MensajeError = "No se pudo conectar con el servidor";
        }
        catch (HttpRequestException ex)
        {
            // si hubo respuesta, pero de error (500, 403...)
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}";
        }
        catch (TaskCanceledException)
        {
            // se paso de los 15 segundos del Timeout (Render dormido, red lenta)
            MensajeError = "El servidor tardó demasiado en responder, intenta otra vez";
        }
        catch (Exception ex)
        {
            MensajeError = "Error: " + ex.Message;
        }
        finally
        {
            Cargando = false;
        }
    }
}
