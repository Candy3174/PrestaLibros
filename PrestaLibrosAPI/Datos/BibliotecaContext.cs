using Microsoft.EntityFrameworkCore;

namespace PrestaLibrosAPI.Datos;

public class BibliotecaContext : DbContext
{
    public BibliotecaContext(DbContextOptions<BibliotecaContext> options) : base(options)
    {
    }

    // cada DbSet es una tabla
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Libro> Libros => Set<Libro>();
    public DbSet<Prestamo> Prestamos => Set<Prestamo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Relaciones: cada prestamo es de un libro y de un usuario.
        // Con esto la base crea las llaves foraneas y no deja guardar
        // un prestamo de un libro o usuario que no existe.
        modelBuilder.Entity<Prestamo>()
            .HasOne<Libro>()
            .WithMany()
            .HasForeignKey(p => p.LibroId);

        modelBuilder.Entity<Prestamo>()
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(p => p.UsuarioId);

        // no puede haber dos cuentas con el mismo nombre de usuario
        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.NombreUsuario)
            .IsUnique();

        // ---- datos iniciales ----
        // La clave de las tres cuentas es Biblio2026 (aqui solo va el hash de BCrypt).
        modelBuilder.Entity<Usuario>().HasData(
            new Usuario { Id = 1, NombreUsuario = "admin", Nombre = "Marta", Rol = "admin",
                ClaveHash = "$2a$11$DJNrTqKBTa6nk8bwXfBAWuh3LVYcBYhvUO0NESoSCzkw1GPAE2sy." },
            new Usuario { Id = 2, NombreUsuario = "ana", Nombre = "Ana", Rol = "lector",
                ClaveHash = "$2a$11$dyOSg/1HbA/0pgnfaF2CvOhybdik.WgIsNDgV8puCqyPkC/8gGJMO" },
            new Usuario { Id = 3, NombreUsuario = "luis", Nombre = "Luis", Rol = "lector",
                ClaveHash = "$2a$11$OQEequM9Ueqy/M2bAF6ZjeuFr2Q4NvhtI4e2fIGeTxVRET5UooIXa" }
        );

        modelBuilder.Entity<Libro>().HasData(
            new Libro { Id = 1, Titulo = "Cien años de soledad", Autor = "Gabriel García Márquez", Ejemplares = 2 },
            new Libro { Id = 2, Titulo = "Pedro Páramo", Autor = "Juan Rulfo", Ejemplares = 1 },
            new Libro { Id = 3, Titulo = "El laberinto de la soledad", Autor = "Octavio Paz", Ejemplares = 1 },
            new Libro { Id = 4, Titulo = "Rayuela", Autor = "Julio Cortázar", Ejemplares = 1 },
            new Libro { Id = 5, Titulo = "La casa de los espíritus", Autor = "Isabel Allende", Ejemplares = 2 },
            new Libro { Id = 6, Titulo = "Introducción a los algoritmos", Autor = "Cormen, Leiserson, Rivest y Stein", Ejemplares = 3 },
            new Libro { Id = 7, Titulo = "Fundamentos de bases de datos", Autor = "Silberschatz, Korth y Sudarshan", Ejemplares = 2 },
            new Libro { Id = 8, Titulo = "El principito", Autor = "Antoine de Saint-Exupéry", Ejemplares = 2 }
        );

        // Fechas fijas y en UTC (si se usara DateTime.UtcNow cambiaria en cada migracion).
        // El 1 es de Luis y ya esta vencido; el 2 es de Ana y ya lo devolvio.
        modelBuilder.Entity<Prestamo>().HasData(
            new Prestamo { Id = 1, LibroId = 2, UsuarioId = 3,
                FechaPrestamo = new DateTime(2026, 11, 10, 16, 0, 0, DateTimeKind.Utc),
                FechaLimite = new DateTime(2026, 11, 17, 16, 0, 0, DateTimeKind.Utc),
                Estado = EstadoPrestamo.Activo },
            new Prestamo { Id = 2, LibroId = 1, UsuarioId = 2,
                FechaPrestamo = new DateTime(2026, 11, 2, 17, 30, 0, DateTimeKind.Utc),
                FechaLimite = new DateTime(2026, 11, 9, 17, 30, 0, DateTimeKind.Utc),
                FechaDevolucion = new DateTime(2026, 11, 8, 19, 0, 0, DateTimeKind.Utc),
                Estado = EstadoPrestamo.Devuelto }
        );
    }
}
