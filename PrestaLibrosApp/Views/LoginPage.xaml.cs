using PrestaLibrosApp.ViewModels;

namespace PrestaLibrosApp.Views;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _vm;

    public LoginPage(LoginViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // si hay una sesion guardada en SQLite se entra directo
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.RevisarSesionCommand.ExecuteAsync(null);
    }
}
