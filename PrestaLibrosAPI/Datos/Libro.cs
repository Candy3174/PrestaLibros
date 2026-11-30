namespace PrestaLibrosAPI.Datos;

public class Libro
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Autor { get; set; } = "";
    public int Ejemplares { get; set; } = 1;   // cuantos hay en la biblioteca
}
