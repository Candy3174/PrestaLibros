# PrestaLibros

App para los préstamos de la biblioteca de la escuela. El **lector** busca un libro y lo pide
prestado desde la app; la **bibliotecaria** lleva el catálogo y registra las devoluciones. Las
reglas (ejemplares disponibles, máximo de préstamos, renovaciones) las revisa el servidor.

| Carpeta / archivo | Qué es |
|---|---|
| `PrestaLibrosApp` | App en .NET MAUI 10 (Windows y Android). MVVM con CommunityToolkit.Mvvm, SQLite para la sesión y la copia local. |
| `PrestaLibrosAPI` | API REST en ASP.NET Core 10 con EF Core y PostgreSQL, login con JWT y dos roles. |
| `PrestaLibrosAPI/Migrations` | Migración `Inicial` (tablas + datos de prueba). |
| `PrestaLibrosAPI/seed.sql` | La misma base y los mismos datos, para correrlo directo en PostgreSQL. |
| `PrestaLibrosAPI/pruebas.http` | Pruebas de la API (401, 403, 404, 409...). |
| `Dockerfile` | Para publicar la API en Render. |
| `DOCUMENTACION.md` | Problema, modelo de datos, reglas, contrato de la API, secretos y conflictos. |

**Cuentas de prueba:** `admin` (bibliotecaria), `ana` y `luis` (lectores). Contraseña: `Biblio2026`.

## Correrlo en local

Hace falta Visual Studio con la carga de .NET MAUI, el SDK de .NET 10 y PostgreSQL.
Los comandos van en una terminal dentro de la carpeta `PrestaLibrosAPI`.

1. Crear una base vacía `prestalibros_dev` en pgAdmin.
2. Herramienta de EF (una vez por computadora): `dotnet tool install --global dotnet-ef`
3. Secretos:
   ```
   dotnet user-secrets set "ConnectionStrings:Biblioteca" "Host=localhost;Port=5432;Database=prestalibros_dev;Username=postgres;Password=TU_CLAVE"
   dotnet user-secrets set "Jwt:Clave" "UNA_CADENA_LARGA_DE_AL_MENOS_32_CARACTERES"
   ```
4. Tablas y datos de prueba: `dotnet ef database update` (o correr `seed.sql` en pgAdmin).
5. API: `dotnet run --launch-profile http` → queda en `http://localhost:5180` y abre `api/salud`.
6. App: en Visual Studio elegir `PrestaLibrosApp` y correr en **Windows Machine** o en el
   emulador de Android (usa `localhost:5180` en Windows y `10.0.2.2:5180` en Android).

## En la nube

- **Base (Neon):** crear las tablas con la cadena *directa* (sin `-pooler`):
  `dotnet ef database update --connection "Host=ep-xxxx.region.aws.neon.tech;Database=neondb;Username=neondb_owner;Password=TU_CLAVE;SSL Mode=VerifyFull;Channel Binding=Require"`
- **API (Render):** Web Service con el `Dockerfile` de la raíz y dos variables de entorno:
  `ConnectionStrings__Biblioteca` (cadena de Neon *con* `-pooler`) y `Jwt__Clave`.
- **App:** en `PrestaLibrosApp/Services/ApiConfig.cs` poner `UsarNube = true`
  (y la URL de Render en `UrlNube` si es otra).
