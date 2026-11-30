using PrestaLibrosApp.Models;
using SQLite;

namespace PrestaLibrosApp.Services;

// SQLite del telefono. Guarda la sesion y una copia de lo ultimo que llego
// del servidor, asi la app tiene algo que mostrar aunque se cierre o no haya red.
public class BaseLocal
{
    private SQLiteAsyncConnection? _db;

    private async Task<SQLiteAsyncConnection> ConexionAsync()
    {
        if (_db is not null) return _db;

        string ruta = Path.Combine(FileSystem.AppDataDirectory, "prestalibros.db3");
        _db = new SQLiteAsyncConnection(ruta);
        await _db.CreateTableAsync<SesionGuardada>();
        await _db.CreateTableAsync<Libro>();
        await _db.CreateTableAsync<Prestamo>();
        return _db;
    }

    // ---- sesion ----

    public async Task GuardarSesionAsync(SesionGuardada sesion)
    {
        var db = await ConexionAsync();
        await db.DeleteAllAsync<SesionGuardada>();   // solo hay una sesion a la vez
        await db.InsertAsync(sesion);
    }

    public async Task<SesionGuardada?> LeerSesionAsync()
    {
        var db = await ConexionAsync();
        return await db.Table<SesionGuardada>().FirstOrDefaultAsync();
    }

    // ---- copia de los datos ----

    public async Task GuardarLibrosAsync(List<Libro> libros)
    {
        var db = await ConexionAsync();
        await db.DeleteAllAsync<Libro>();
        await db.InsertAllAsync(libros);
    }

    public async Task<List<Libro>> LeerLibrosAsync()
    {
        var db = await ConexionAsync();
        return await db.Table<Libro>().OrderBy(l => l.Titulo).ToListAsync();
    }

    public async Task GuardarPrestamosAsync(List<Prestamo> prestamos)
    {
        var db = await ConexionAsync();
        await db.DeleteAllAsync<Prestamo>();
        await db.InsertAllAsync(prestamos);
    }

    public async Task<List<Prestamo>> LeerPrestamosAsync()
    {
        var db = await ConexionAsync();
        return await db.Table<Prestamo>().OrderByDescending(p => p.FechaPrestamo).ToListAsync();
    }

    // al cerrar sesion (o al entrar otra persona) no debe quedar nada del anterior
    public async Task BorrarTodoAsync()
    {
        var db = await ConexionAsync();
        await db.DeleteAllAsync<SesionGuardada>();
        await db.DeleteAllAsync<Libro>();
        await db.DeleteAllAsync<Prestamo>();
    }
}
