using PrestaLibrosApp.ViewModels;

namespace PrestaLibrosApp.Views;

public partial class PrestamosPage : ContentPage
{
    private readonly PrestamosViewModel _vm;

    public PrestamosPage(PrestamosViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarCommand.ExecuteAsync(null);
    }
}
