using System.Text.Json.Serialization;
using SQLite;

namespace PrestaLibrosApp.Models;

public class Libro
{
    [PrimaryKey]
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Autor { get; set; } = "";
    public int Ejemplares { get; set; }
    public int Disponibles { get; set; }

    [Ignore, JsonIgnore]
    public string DisponiblesTexto => Disponibles > 0
        ? $"{Disponibles} de {Ejemplares} disponibles"
        : "Sin ejemplares disponibles";
}
