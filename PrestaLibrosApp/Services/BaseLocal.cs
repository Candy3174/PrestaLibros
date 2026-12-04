using PrestaLibrosApp.Models;
using SQLite;

namespace PrestaLibrosApp.Services;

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

    public async Task GuardarSesionAsync(SesionGuardada sesion)
    {
        var db = await ConexionAsync();
        await db.DeleteAllAsync<SesionGuardada>();
        await db.InsertAsync(sesion);
    }

    public async Task<SesionGuardada?> LeerSesionAsync()
    {
        var db = await ConexionAsync();
        return await db.Table<SesionGuardada>().FirstOrDefaultAsync();
    }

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

    public async Task BorrarTodoAsync()
    {
        var db = await ConexionAsync();
        await db.DeleteAllAsync<SesionGuardada>();
        await db.DeleteAllAsync<Libro>();
        await db.DeleteAllAsync<Prestamo>();
    }
}
