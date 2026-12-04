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
        Usuario = Preferences.Default.Get("ultimo_usuario", "");
    }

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
            MensajeError = "No se pudo conectar con el servidor";
        }
        catch (HttpRequestException ex)
        {
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}";
        }
        catch (TaskCanceledException)
        {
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
