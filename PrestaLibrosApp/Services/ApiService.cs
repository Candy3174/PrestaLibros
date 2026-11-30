using System.Net;
using System.Net.Http.Json;
using PrestaLibrosApp.Models;

namespace PrestaLibrosApp.Services;

// Todas las llamadas a la API (menos el login). El token lo pone AuthHandler.
// Aqui no se atrapan errores: los manejan los ViewModels.
public class ApiService
{
    private readonly HttpClient _http;

    public ApiService(HttpClient http)
    {
        _http = http;
    }

    // ---------- libros ----------

    public async Task<List<Libro>> ObtenerLibrosAsync()
    {
        var libros = await _http.GetFromJsonAsync<List<Libro>>("api/libros");
        return libros ?? new List<Libro>();
    }

    public async Task CrearLibroAsync(Libro libro)
    {
        var resp = await _http.PostAsJsonAsync("api/libros", libro);
        await RevisarAsync(resp);
    }

    public async Task EditarLibroAsync(Libro libro)
    {
        var resp = await _http.PutAsJsonAsync($"api/libros/{libro.Id}", libro);
        await RevisarAsync(resp);
    }

    public async Task EliminarLibroAsync(int id)
    {
        var resp = await _http.DeleteAsync($"api/libros/{id}");
        await RevisarAsync(resp);
    }

    // ---------- prestamos ----------

    public async Task<List<Prestamo>> ObtenerPrestamosAsync()
    {
        var prestamos = await _http.GetFromJsonAsync<List<Prestamo>>("api/prestamos");
        return prestamos ?? new List<Prestamo>();
    }

    public async Task PedirPrestadoAsync(int libroId)
    {
        // solo se manda el libro; quien lo pide lo saca el servidor del token
        var resp = await _http.PostAsJsonAsync("api/prestamos", new { libroId });
        await RevisarAsync(resp);
    }

    public async Task RenovarAsync(int prestamoId)
    {
        var resp = await _http.PutAsync($"api/prestamos/{prestamoId}/renovar", null);
        await RevisarAsync(resp);
    }

    public async Task DevolverAsync(int prestamoId)
    {
        var resp = await _http.PutAsync($"api/prestamos/{prestamoId}/devolver", null);
        await RevisarAsync(resp);
    }

    // Si el servidor rechaza algo por una regla (400 o 409) manda el motivo en
    // { "mensaje": "..." } y ese texto es el que ve el usuario.
    // Cualquier otro error sale como HttpRequestException.
    private static async Task RevisarAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;

        if (resp.StatusCode == HttpStatusCode.BadRequest || resp.StatusCode == HttpStatusCode.Conflict)
        {
            var error = await resp.Content.ReadFromJsonAsync<RespuestaError>();
            throw new InvalidOperationException(error?.Mensaje ?? "El servidor no aceptó el cambio");
        }

        resp.EnsureSuccessStatusCode();
    }

    private record RespuestaError(string Mensaje);
}
