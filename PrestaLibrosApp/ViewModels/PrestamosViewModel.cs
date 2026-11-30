using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrestaLibrosApp.Models;
using PrestaLibrosApp.Services;

namespace PrestaLibrosApp.ViewModels;

public partial class PrestamosViewModel : ObservableObject
{
    private readonly ApiService _api;
    private readonly BaseLocal _local;
    private readonly SesionActual _sesion;

    private List<Prestamo> _todos = new();
    public ObservableCollection<Prestamo> Prestamos { get; } = new();

    // opciones del Picker de filtro
    public List<string> Filtros { get; } = new() { "Todos", "Activos", "Vencidos", "Devueltos" };

    [ObservableProperty] private string _filtro = "Todos";
    [ObservableProperty] private string _titulo = "Mis préstamos";
    [ObservableProperty] private bool _cargando;
    [ObservableProperty] private string _aviso = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsLector))]
    [NotifyCanExecuteChangedFor(nameof(RenovarCommand))]
    [NotifyCanExecuteChangedFor(nameof(DevolverCommand))]
    private bool _esAdmin;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RenovarCommand))]
    [NotifyCanExecuteChangedFor(nameof(DevolverCommand))]
    private Prestamo? _seleccionado;

    public bool HayError => MensajeError != "";
    public bool EsLector => !EsAdmin;

    public PrestamosViewModel(ApiService api, BaseLocal local, SesionActual sesion)
    {
        _api = api;
        _local = local;
        _sesion = sesion;
    }

    partial void OnFiltroChanged(string value)
    {
        Filtrar();
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        if (!_sesion.HaySesion)
        {
            await Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        EsAdmin = _sesion.EsAdmin;
        Titulo = EsAdmin ? "Todos los préstamos" : "Mis préstamos";

        // primero lo guardado en SQLite
        _todos = await _local.LeerPrestamosAsync();
        Filtrar();

        try
        {
            Cargando = true;
            MensajeError = "";

            _todos = await _api.ObtenerPrestamosAsync();
            await _local.GuardarPrestamosAsync(_todos);

            Seleccionado = null;
            Filtrar();
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // no hubo respuesta: sin red o la API apagada
            MensajeError = "No hay conexión con el servidor. Estás viendo lo último que se guardó.";
        }
        catch (HttpRequestException ex)
        {
            // si hubo respuesta, pero de error (500, 403...)
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}. Estás viendo lo último que se guardó.";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "El servidor tardó demasiado. Estás viendo lo último que se guardó.";
        }
        catch (Exception ex)
        {
            MensajeError = "No se pudo cargar: " + ex.Message;
        }
        finally
        {
            Cargando = false;
        }
    }

    private void Filtrar()
    {
        Prestamos.Clear();
        foreach (var p in _todos)
        {
            bool entra = Filtro switch
            {
                "Activos" => p.Estado == EstadoPrestamo.Activo && !p.EstaVencido,
                "Vencidos" => p.EstaVencido,
                "Devueltos" => p.Estado == EstadoPrestamo.Devuelto,
                _ => true   // Todos
            };
            if (entra)
                Prestamos.Add(p);
        }

        RenovarCommand.NotifyCanExecuteChanged();
        DevolverCommand.NotifyCanExecuteChanged();
    }

    // ---------- lector: renovar ----------

    private bool PuedeRenovar()
    {
        return !EsAdmin
            && Seleccionado is not null
            && ReglasPrestamo.PuedeRenovar(Seleccionado);
    }

    [RelayCommand(CanExecute = nameof(PuedeRenovar))]
    private async Task RenovarAsync()
    {
        if (Seleccionado is null) return;
        var prestamo = Seleccionado;
        bool listo = false;

        try
        {
            Cargando = true;
            MensajeError = "";
            Aviso = "";
            await _api.RenovarAsync(prestamo.Id);
            Aviso = $"Renovado: \"{prestamo.LibroTitulo}\" tiene {ReglasPrestamo.DiasPrestamo} días más.";
            listo = true;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // no hubo respuesta: sin red o la API apagada
            MensajeError = "No hay conexión con el servidor, no se renovó.";
        }
        catch (HttpRequestException ex)
        {
            // si hubo respuesta, pero de error (500, 403...)
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}, no se renovó.";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "El servidor tardó demasiado, no se renovó.";
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            Cargando = false;
        }

        if (listo)
            await CargarAsync();
    }

    // ---------- admin: registrar devolucion ----------

    private bool PuedeDevolver()
    {
        return EsAdmin
            && Seleccionado is not null
            && ReglasPrestamo.PuedeDevolver(Seleccionado);
    }

    [RelayCommand(CanExecute = nameof(PuedeDevolver))]
    private async Task DevolverAsync()
    {
        if (Seleccionado is null) return;
        var prestamo = Seleccionado;
        bool listo = false;

        try
        {
            Cargando = true;
            MensajeError = "";
            Aviso = "";
            await _api.DevolverAsync(prestamo.Id);
            Aviso = $"Se registró la devolución de \"{prestamo.LibroTitulo}\".";
            listo = true;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // no hubo respuesta: sin red o la API apagada
            MensajeError = "No hay conexión con el servidor, no se registró.";
        }
        catch (HttpRequestException ex)
        {
            // si hubo respuesta, pero de error (500, 403...)
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}, no se registró.";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "El servidor tardó demasiado, no se registró.";
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            Cargando = false;
        }

        if (listo)
            await CargarAsync();
    }
}
