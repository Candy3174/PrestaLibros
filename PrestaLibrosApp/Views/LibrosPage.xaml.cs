using PrestaLibrosApp.ViewModels;

namespace PrestaLibrosApp.Views;

public partial class LibrosPage : ContentPage
{
    private readonly LibrosViewModel _vm;

    public LibrosPage(LibrosViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // cada vez que se entra a la pestaña se vuelve a cargar
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarCommand.ExecuteAsync(null);
    }
}
