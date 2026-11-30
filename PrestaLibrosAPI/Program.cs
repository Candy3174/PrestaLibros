using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PrestaLibrosAPI.Datos;

var builder = WebApplication.CreateBuilder(args);

// ================= CONFIGURACION =================

// La cadena de conexion no esta en el codigo: en local sale de user-secrets
// y en Render de la variable de entorno ConnectionStrings__Biblioteca
var cadena = builder.Configuration.GetConnectionString("Biblioteca")
    ?? throw new InvalidOperationException("Falta la cadena de conexion 'Biblioteca' (user-secrets o variable de entorno)");

builder.Services.AddDbContext<BibliotecaContext>(o => o.UseNpgsql(cadena));

// La clave con la que se firman los tokens tambien va fuera del repositorio
var claveJwt = builder.Configuration["Jwt:Clave"]
    ?? throw new InvalidOperationException("Falta Jwt:Clave (user-secrets o variable de entorno Jwt__Clave)");
if (claveJwt.Length < 32)
    throw new InvalidOperationException("Jwt:Clave tiene que tener al menos 32 caracteres");

var emisor = builder.Configuration["Jwt:Emisor"] ?? "prestalibros-api";
var llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        // lo que se revisa en cada token que llega
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = emisor,
            ValidateAudience = true,
            ValidAudience = emisor,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = llave
        };
    });

builder.Services.AddAuthorization(o =>
{
    // solo la bibliotecaria (rol admin) cambia el catalogo y recibe devoluciones
    o.AddPolicy("SoloAdmin", p => p.RequireRole("admin"));
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// ================= ENDPOINTS =================

// para saber si la API esta viva (y despertar Render antes de presentar)
app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok", hora = DateTime.UtcNow }));

// ---------- LOGIN ----------
app.MapPost("/api/auth/login", async (PeticionLogin pet, BibliotecaContext db) =>
{
    if (string.IsNullOrWhiteSpace(pet.Usuario) || string.IsNullOrWhiteSpace(pet.Clave))
        return Results.Unauthorized();

    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == pet.Usuario);

    // si no existe o la clave esta mal se responde igual, asi no se puede adivinar quien existe
    if (usuario is null || !BCrypt.Net.BCrypt.Verify(pet.Clave, usuario.ClaveHash))
        return Results.Unauthorized();

    var expira = DateTime.UtcNow.AddHours(8);
    var token = new JwtSecurityToken(
        issuer: emisor,
        audience: emisor,
        claims: new[]
        {
            new Claim("usuario_id", usuario.Id.ToString()),
            new Claim("nombre", usuario.Nombre),
            new Claim(ClaimTypes.Role, usuario.Rol)
        },
        expires: expira,
        signingCredentials: new SigningCredentials(llave, SecurityAlgorithms.HmacSha256));

    return Results.Ok(new
    {
        token = new JwtSecurityTokenHandler().WriteToken(token),
        usuarioId = usuario.Id,
        nombre = usuario.Nombre,
        rol = usuario.Rol,
        expira
    });
});

// ---------- LIBROS ----------

// el catalogo lo puede ver cualquiera que haya iniciado sesion
app.MapGet("/api/libros", async (BibliotecaContext db) =>
{
    var libros = await db.Libros
        .OrderBy(l => l.Titulo)
        .Select(l => new
        {
            l.Id,
            l.Titulo,
            l.Autor,
            l.Ejemplares,
            // los disponibles no se guardan, se calculan: ejemplares menos los prestados ahorita
            Disponibles = l.Ejemplares - db.Prestamos.Count(p => p.LibroId == l.Id && p.Estado == EstadoPrestamo.Activo)
        })
        .ToListAsync();
    return Results.Ok(libros);
}).RequireAuthorization();

app.MapGet("/api/libros/{id:int}", async (int id, BibliotecaContext db) =>
{
    var libro = await db.Libros.FindAsync(id);
    if (libro is null) return Results.NotFound();

    int prestados = await db.Prestamos.CountAsync(p => p.LibroId == id && p.Estado == EstadoPrestamo.Activo);
    return Results.Ok(new { libro.Id, libro.Titulo, libro.Autor, libro.Ejemplares, Disponibles = libro.Ejemplares - prestados });
}).RequireAuthorization();

app.MapPost("/api/libros", async (Libro nuevo, BibliotecaContext db) =>
{
    var error = ValidarLibro(nuevo);
    if (error is not null) return Results.BadRequest(new { mensaje = error });

    nuevo.Id = 0;   // el id lo pone la base
    nuevo.Titulo = nuevo.Titulo.Trim();
    nuevo.Autor = nuevo.Autor.Trim();
    db.Libros.Add(nuevo);
    await db.SaveChangesAsync();

    return Results.Created($"/api/libros/{nuevo.Id}",
        new { nuevo.Id, nuevo.Titulo, nuevo.Autor, nuevo.Ejemplares, Disponibles = nuevo.Ejemplares });
}).RequireAuthorization("SoloAdmin");

app.MapPut("/api/libros/{id:int}", async (int id, Libro cambios, BibliotecaContext db) =>
{
    var error = ValidarLibro(cambios);
    if (error is not null) return Results.BadRequest(new { mensaje = error });

    var libro = await db.Libros.FindAsync(id);
    if (libro is null) return Results.NotFound();

    // no se pueden dejar menos ejemplares de los que estan prestados
    int prestados = await db.Prestamos.CountAsync(p => p.LibroId == id && p.Estado == EstadoPrestamo.Activo);
    if (cambios.Ejemplares < prestados)
        return Results.Conflict(new { mensaje = $"Hay {prestados} ejemplares prestados, no puede quedar con menos" });

    libro.Titulo = cambios.Titulo.Trim();
    libro.Autor = cambios.Autor.Trim();
    libro.Ejemplares = cambios.Ejemplares;
    await db.SaveChangesAsync();

    return Results.Ok(new { libro.Id, libro.Titulo, libro.Autor, libro.Ejemplares, Disponibles = libro.Ejemplares - prestados });
}).RequireAuthorization("SoloAdmin");

app.MapDelete("/api/libros/{id:int}", async (int id, BibliotecaContext db) =>
{
    var libro = await db.Libros.FindAsync(id);
    if (libro is null) return Results.NotFound();

    bool estaPrestado = await db.Prestamos.AnyAsync(p => p.LibroId == id && p.Estado == EstadoPrestamo.Activo);
    if (estaPrestado)
        return Results.Conflict(new { mensaje = "No se puede borrar un libro que alguien tiene prestado" });

    // los prestamos ya devueltos de este libro se borran con el (cascada)
    db.Libros.Remove(libro);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization("SoloAdmin");

// ---------- PRESTAMOS ----------

// un lector solo ve los suyos; la admin ve todos
app.MapGet("/api/prestamos", async (ClaimsPrincipal yo, BibliotecaContext db) =>
{
    int miId = IdDelToken(yo);
    bool esAdmin = yo.IsInRole("admin");

    var lista = await (from p in db.Prestamos
                       join l in db.Libros on p.LibroId equals l.Id
                       join u in db.Usuarios on p.UsuarioId equals u.Id
                       where esAdmin || p.UsuarioId == miId
                       orderby p.FechaPrestamo descending
                       select new
                       {
                           p.Id,
                           p.LibroId,
                           LibroTitulo = l.Titulo,
                           p.UsuarioId,
                           UsuarioNombre = u.Nombre,
                           p.FechaPrestamo,
                           p.FechaLimite,
                           p.FechaDevolucion,
                           p.Renovaciones,
                           p.Estado
                       }).ToListAsync();
    return Results.Ok(lista);
}).RequireAuthorization();

app.MapGet("/api/prestamos/{id:int}", async (int id, ClaimsPrincipal yo, BibliotecaContext db) =>
{
    var prestamo = await db.Prestamos.FindAsync(id);

    // si no existe o es de otra persona la respuesta es la misma: 404
    if (prestamo is null || (!yo.IsInRole("admin") && prestamo.UsuarioId != IdDelToken(yo)))
        return Results.NotFound();

    return Results.Ok(prestamo);
}).RequireAuthorization();

// pedir prestado: el dueño del prestamo sale del token, nunca del cuerpo
app.MapPost("/api/prestamos", async (PeticionPrestamo pet, ClaimsPrincipal yo, BibliotecaContext db) =>
{
    int miId = IdDelToken(yo);

    var libro = await db.Libros.FindAsync(pet.LibroId);
    if (libro is null) return Results.NotFound();

    int prestados = await db.Prestamos.CountAsync(p => p.LibroId == libro.Id && p.Estado == EstadoPrestamo.Activo);
    if (prestados >= libro.Ejemplares)
        return Results.Conflict(new { mensaje = "Ya no quedan ejemplares de ese libro" });

    var misActivos = await db.Prestamos
        .Where(p => p.UsuarioId == miId && p.Estado == EstadoPrestamo.Activo)
        .ToListAsync();
    if (misActivos.Count >= Reglas.MaxPrestamosActivos)
        return Results.Conflict(new { mensaje = $"Solo puedes tener {Reglas.MaxPrestamosActivos} libros prestados a la vez" });
    if (misActivos.Any(p => p.LibroId == libro.Id))
        return Results.Conflict(new { mensaje = "Ya tienes prestado ese libro" });

    var ahora = DateTime.UtcNow;
    var prestamo = new Prestamo
    {
        LibroId = libro.Id,
        UsuarioId = miId,
        FechaPrestamo = ahora,
        FechaLimite = ahora.AddDays(Reglas.DiasPrestamo),
        Estado = EstadoPrestamo.Activo
    };
    db.Prestamos.Add(prestamo);
    await db.SaveChangesAsync();
    return Results.Created($"/api/prestamos/{prestamo.Id}", prestamo);
}).RequireAuthorization();

// renovar: solo el dueño, y solo si la regla lo deja
app.MapPut("/api/prestamos/{id:int}/renovar", async (int id, ClaimsPrincipal yo, BibliotecaContext db) =>
{
    var prestamo = await db.Prestamos.FindAsync(id);
    if (prestamo is null || prestamo.UsuarioId != IdDelToken(yo))
        return Results.NotFound();

    if (!Reglas.PuedeRenovar(prestamo))
        return Results.Conflict(new { mensaje = "Este préstamo ya no se puede renovar" });

    prestamo.FechaLimite = prestamo.FechaLimite.AddDays(Reglas.DiasPrestamo);
    prestamo.Renovaciones++;
    await db.SaveChangesAsync();
    return Results.Ok(prestamo);
}).RequireAuthorization();

// devolver: lo registra la bibliotecaria cuando recibe el libro
app.MapPut("/api/prestamos/{id:int}/devolver", async (int id, BibliotecaContext db) =>
{
    var prestamo = await db.Prestamos.FindAsync(id);
    if (prestamo is null) return Results.NotFound();

    if (prestamo.Estado == EstadoPrestamo.Devuelto)
        return Results.Conflict(new { mensaje = "Ese libro ya se había devuelto" });

    prestamo.Estado = EstadoPrestamo.Devuelto;
    prestamo.FechaDevolucion = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(prestamo);
}).RequireAuthorization("SoloAdmin");

// ---------- USUARIOS (solo admin) ----------
app.MapGet("/api/usuarios", async (BibliotecaContext db) =>
{
    // nunca se manda el hash de la clave
    var usuarios = await db.Usuarios
        .OrderBy(u => u.Nombre)
        .Select(u => new { u.Id, u.NombreUsuario, u.Nombre, u.Rol })
        .ToListAsync();
    return Results.Ok(usuarios);
}).RequireAuthorization("SoloAdmin");

app.Run();


// ================= AUXILIARES =================

// el id del usuario sale del token firmado, no de lo que mande la app
static int IdDelToken(ClaimsPrincipal yo)
{
    var valor = yo.FindFirstValue("usuario_id")
        ?? throw new InvalidOperationException("El token no trae usuario_id");
    return int.Parse(valor);
}

static string? ValidarLibro(Libro libro)
{
    if (string.IsNullOrWhiteSpace(libro.Titulo)) return "El título es obligatorio";
    if (string.IsNullOrWhiteSpace(libro.Autor)) return "El autor es obligatorio";
    if (libro.Ejemplares < 1) return "Tiene que haber al menos 1 ejemplar";
    return null;
}

public record PeticionLogin(string Usuario, string Clave);
public record PeticionPrestamo(int LibroId);
