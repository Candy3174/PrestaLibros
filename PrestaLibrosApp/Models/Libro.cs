using System.Text.Json.Serialization;
using SQLite;

namespace PrestaLibrosApp.Models;

// Sirve para el JSON de la API y para la copia en SQLite
public class Libro
{
    [PrimaryKey]
    public int Id { get; set; }          // lo pone el servidor
    public string Titulo { get; set; } = "";
    public string Autor { get; set; } = "";
    public int Ejemplares { get; set; }
    public int Disponibles { get; set; } // lo calcula el servidor

    // solo para mostrar: no es columna ni viaja al servidor
    [Ignore, JsonIgnore]
    public string DisponiblesTexto => Disponibles > 0
        ? $"{Disponibles} de {Ejemplares} disponibles"
        : "Sin ejemplares disponibles";
}
