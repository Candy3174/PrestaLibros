using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrestaLibrosApp.Helpers;
using PrestaLibrosApp.Models;
using PrestaLibrosApp.Services;

namespace PrestaLibrosApp.ViewModels;

public partial class LibrosViewModel : ObservableObject
{
    private readonly ApiService _api;
    private readonly BaseLocal _local;
    private readonly SesionActual _sesion;
    private readonly AuthService _auth;

    // _todos tiene el catalogo completo; Libros es lo que se ve despues de buscar
    private List<Libro> _todos = new();
    // los prestamos del lector, para saber si puede pedir otro libro
    private List<Prestamo> _misPrestamos = new();

    public ObservableCollection<Libro> Libros { get; } = new();

    [ObservableProperty] private string _saludo = "";
    [ObservableProperty] private string _fecha = "";
    [ObservableProperty] private bool _cargando;
    [ObservableProperty] private string _aviso = "";
    [ObservableProperty] private string _busqueda = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsLector))]
    [NotifyCanExecuteChangedFor(nameof(PedirCommand))]
    [NotifyCanExecuteChangedFor(nameof(EliminarCommand))]
    private bool _esAdmin;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    [NotifyCanExecuteChangedFor(nameof(PedirCommand))]
    [NotifyCanExecuteChangedFor(nameof(EliminarCommand))]
    private Libro? _libroSeleccionado;

    // campos del formulario de la admin
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
    private string _titulo = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
    private string _autor = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
    private string _ejemplares = "1";

    public bool HayError => MensajeError != "";
    public bool EsLector => !EsAdmin;
    public string TextoGuardar => LibroSeleccionado is null ? "Agregar" : "Guardar";

    public LibrosViewModel(ApiService api, BaseLocal local, SesionActual sesion, AuthService auth)
    {
        _api = api;
        _local = local;
        _sesion = sesion;
        _auth = auth;
    }

    // cada letra que se escribe en la busqueda vuelve a filtrar
    partial void OnBusquedaChanged(string value)
    {
        Filtrar();
    }

    // al tocar un libro, sus datos pasan al formulario (para la admin)
    partial void OnLibroSeleccionadoChanged(Libro? value)
    {
        if (value is null)
        {
            Titulo = "";
            Autor = "";
            Ejemplares = "1";
            return;
        }
        Titulo = value.Titulo;
        Autor = value.Autor;
        Ejemplares = value.Ejemplares.ToString();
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
        Saludo = ArmarSaludo();
        Fecha = Fechas.Larga(DateTime.Now);

        // 1) primero lo que quedo guardado en SQLite, asi la pantalla no sale vacia
        _todos = await _local.LeerLibrosAsync();
        _misPrestamos = await _local.LeerPrestamosAsync();
        Filtrar();

        // 2) luego lo nuevo del servidor
        try
        {
            Cargando = true;
            MensajeError = "";

            _todos = await _api.ObtenerLibrosAsync();
            _misPrestamos = await _api.ObtenerPrestamosAsync();

            // se guarda la copia para la proxima vez
            await _local.GuardarLibrosAsync(_todos);
            await _local.GuardarPrestamosAsync(_misPrestamos);

            LibroSeleccionado = null;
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
            // se paso de los 15 segundos del Timeout (Render dormido, red lenta)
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
        string texto = (Busqueda ?? "").Trim().ToLower();

        Libros.Clear();
        foreach (var libro in _todos)
        {
            if (texto == "" || libro.Titulo.ToLower().Contains(texto) || libro.Autor.ToLower().Contains(texto))
                Libros.Add(libro);
        }

        PedirCommand.NotifyCanExecuteChanged();
        EliminarCommand.NotifyCanExecuteChanged();
    }

    // ---------- lector ----------

    private bool PuedePedir()
    {
        return !EsAdmin
            && LibroSeleccionado is not null
            && ReglasPrestamo.PuedePedir(LibroSeleccionado, _misPrestamos);
    }

    [RelayCommand(CanExecute = nameof(PuedePedir))]
    private async Task PedirAsync()
    {
        if (LibroSeleccionado is null) return;
        var libro = LibroSeleccionado;
        bool listo = false;

        try
        {
            Cargando = true;
            MensajeError = "";
            Aviso = "";
            await _api.PedirPrestadoAsync(libro.Id);
            Aviso = $"Listo, te llevas \"{libro.Titulo}\" por {ReglasPrestamo.DiasPrestamo} días.";
            listo = true;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // no hubo respuesta: sin red o la API apagada
            MensajeError = "No hay conexión con el servidor, no se pidió el libro.";
        }
        catch (HttpRequestException ex)
        {
            // si hubo respuesta, pero de error (500, 403...)
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}, no se pidió el libro.";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "El servidor tardó demasiado, no se pidió el libro.";
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;   // aqui llegan los motivos que manda el servidor (409)
        }
        finally
        {
            Cargando = false;
        }

        if (listo)
            await CargarAsync();
    }

    // ---------- admin ----------

    [RelayCommand]
    private void Nuevo()
    {
        // sin libro seleccionado el formulario queda vacio y Guardar agrega uno nuevo
        LibroSeleccionado = null;
        Titulo = "";
        Autor = "";
        Ejemplares = "1";
    }

    private bool PuedeGuardar()
    {
        return !string.IsNullOrWhiteSpace(Titulo)
            && !string.IsNullOrWhiteSpace(Autor)
            && int.TryParse(Ejemplares, out int cantidad)
            && cantidad > 0;
    }

    [RelayCommand(CanExecute = nameof(PuedeGuardar))]
    private async Task GuardarAsync()
    {
        var libro = new Libro
        {
            Id = LibroSeleccionado?.Id ?? 0,
            Titulo = Titulo.Trim(),
            Autor = Autor.Trim(),
            Ejemplares = int.Parse(Ejemplares)
        };
        bool listo = false;

        try
        {
            Cargando = true;
            MensajeError = "";
            Aviso = "";
            if (libro.Id == 0)
            {
                await _api.CrearLibroAsync(libro);
                Aviso = "Libro agregado al catálogo.";
            }
            else
            {
                await _api.EditarLibroAsync(libro);
                Aviso = "Cambios guardados.";
            }
            listo = true;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // no hubo respuesta: sin red o la API apagada
            MensajeError = "No hay conexión con el servidor, no se guardó.";
        }
        catch (HttpRequestException ex)
        {
            // si hubo respuesta, pero de error (500, 403...)
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}, no se guardó.";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "El servidor tardó demasiado, no se guardó.";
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
        {
            Nuevo();
            await CargarAsync();
        }
    }

    private bool PuedeEliminar()
    {
        return EsAdmin
            && LibroSeleccionado is not null
            && ReglasPrestamo.PuedeEliminar(LibroSeleccionado);
    }

    [RelayCommand(CanExecute = nameof(PuedeEliminar))]
    private async Task EliminarAsync()
    {
        if (LibroSeleccionado is null) return;
        var libro = LibroSeleccionado;

        bool seguro = await Shell.Current.DisplayAlertAsync("Eliminar libro",
            $"¿Seguro que quieres borrar \"{libro.Titulo}\"?", "Sí, borrar", "Cancelar");
        if (!seguro) return;

        bool listo = false;
        try
        {
            Cargando = true;
            MensajeError = "";
            Aviso = "";
            await _api.EliminarLibroAsync(libro.Id);
            Aviso = "Libro eliminado.";
            listo = true;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            // no hubo respuesta: sin red o la API apagada
            MensajeError = "No hay conexión con el servidor, no se borró.";
        }
        catch (HttpRequestException ex)
        {
            // si hubo respuesta, pero de error (500, 403...)
            MensajeError = $"El servidor respondió con error {(int?)ex.StatusCode}, no se borró.";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "El servidor tardó demasiado, no se borró.";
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
        {
            Nuevo();
            await CargarAsync();
        }
    }

    // ---------- sesion ----------

    [RelayCommand]
    private async Task SalirAsync()
    {
        await _auth.SalirAsync();
        _todos.Clear();
        _misPrestamos.Clear();
        Libros.Clear();
        Aviso = "";
        MensajeError = "";
        await Shell.Current.GoToAsync("//LoginPage");
    }

    private string ArmarSaludo()
    {
        int hora = DateTime.Now.Hour;
        string saludo;
        if (hora < 12)
            saludo = "Buenos días";
        else if (hora < 19)
            saludo = "Buenas tardes";
        else
            saludo = "Buenas noches";

        return $"{saludo}, {_sesion.Nombre}";
    }
}
