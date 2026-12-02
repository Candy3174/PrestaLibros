# PrestaLibros — Documentación

## 1. El problema y para quién es

En la biblioteca de la escuela los préstamos se apuntan en una libreta. No se sabe qué libros
quedan en el estante, quién tiene cuál ni cuándo lo tiene que regresar, y nadie se da cuenta
cuando un préstamo ya se venció.

PrestaLibros es para dos tipos de usuario:

- **Lector** (alumno): busca en el catálogo, pide un libro, ve sus préstamos y los renueva.
- **Bibliotecaria** (rol `admin`): da de alta, edita y borra libros, ve los préstamos de todos
  y registra cuando le regresan un libro.

## 2. Cómo está armado

```
App MAUI (Windows / Android)  --HTTP + token JWT-->  API REST en Render  --EF Core-->  PostgreSQL en Neon
        |
        +-- SQLite en el teléfono: la sesión y una copia de lo último que llegó
```

Tres pantallas:

| Pantalla | Qué tiene |
|---|---|
| Login | Usuario (se recuerda el último que entró) y contraseña. Si quedó una sesión que no ha vencido, entra directo. |
| Libros | Saludo según la hora, fecha de hoy, búsqueda por título o autor. El lector pide prestado el libro seleccionado; la bibliotecaria tiene el formulario para agregar, editar y eliminar. Botón para cerrar sesión. |
| Préstamos | El lector ve los suyos y la bibliotecaria todos. Filtro por estado. El lector renueva; la bibliotecaria registra la devolución. |

Las dos pantallas con datos tienen estado de carga (indicador), vacío (mensaje cuando la lista
no tiene nada) y error (caja roja con botón **Reintentar**). Si la API no responde se queda a la
vista lo último que se guardó en SQLite.

La app usa MVVM: cada pantalla tiene su ViewModel con comandos (`[RelayCommand]`). Los botones
que no se pueden usar en ese momento se ven deshabilitados porque su comando tiene `CanExecute`.

### Capas

| Capa | Dónde | Qué hace |
|---|---|---|
| Vistas | PrestaLibrosApp/Views | Las 3 pantallas en XAML; solo enlazan datos y comandos |
| ViewModels | PrestaLibrosApp/ViewModels | Estado de cada pantalla y sus comandos |
| Servicios de la app | PrestaLibrosApp/Services | ApiService y AuthHandler (red), BaseLocal (SQLite), ReglasPrestamo |
| API | PrestaLibrosAPI/Program.cs | Endpoints, token y roles |
| Reglas del dominio | PrestaLibrosAPI/Datos/Reglas.cs | Las reglas del préstamo |
| Datos | PrestaLibrosAPI/Datos (BibliotecaContext) | Acceso a PostgreSQL con EF Core |

## 3. Modelo de datos

Tres tablas en PostgreSQL. `Prestamos` apunta a las otras dos con llaves foráneas.

| Tabla | Campos |
|---|---|
| `Usuarios` | `Id`, `NombreUsuario` (único), `Nombre`, `ClaveHash` (BCrypt), `Rol` (`lector` o `admin`) |
| `Libros` | `Id`, `Titulo`, `Autor`, `Ejemplares` (cuántos tiene la biblioteca) |
| `Prestamos` | `Id`, `LibroId` → Libros, `UsuarioId` → Usuarios, `FechaPrestamo`, `FechaLimite`, `FechaDevolucion` (vacía hasta que se regresa), `Renovaciones`, `Estado` |

Un usuario tiene muchos préstamos y un libro aparece en muchos préstamos. Todas las fechas se
guardan en UTC y la app las muestra en hora local.

Los **disponibles** de un libro no se guardan: la API los calcula como
`Ejemplares - préstamos activos de ese libro`.

El esquema sale de la migración `Inicial` (EF Core, carpeta `PrestaLibrosAPI/Migrations`).
`PrestaLibrosAPI/seed.sql` deja la misma base con los mismos datos de prueba sin usar EF.

## 4. Estados y reglas

Un préstamo tiene dos estados guardados: **Activo** y **Devuelto**. **Vencido** no se guarda:
es un préstamo Activo cuya fecha límite ya pasó. Si se guardara, alguien tendría que estarlo
actualizando cada día.

```
pedir ──► Activo ──(la bibliotecaria lo recibe)──► Devuelto
           │  ▲
           └──┘ renovar (+7 días, una sola vez)

Activo + fecha límite pasada = se muestra como Vencido
```

| Regla | Dónde se revisa |
|---|---|
| Un préstamo dura 7 días. | API |
| Solo se pide un libro si le quedan ejemplares disponibles. | API (409) y app (botón deshabilitado) |
| Un lector tiene como máximo 3 préstamos activos. | API (409) y app |
| No se puede pedir un libro que ya tienes. | API (409) y app |
| Se renueva una sola vez y solo si todavía no se vence. | API (409) y app |
| Solo se registra la devolución de un préstamo Activo. | API (409) y app |
| No se borra un libro que alguien tiene prestado, ni se le dejan menos ejemplares de los que están prestados. | API (409) y app |

Las reglas están juntas en `PrestaLibrosAPI/Datos/Reglas.cs` y en
`PrestaLibrosApp/Services/ReglasPrestamo.cs`. La app las usa para habilitar o deshabilitar
botones; el servidor las vuelve a revisar porque a la API se le puede llamar sin la app.

## 5. Roles

| Acción | Lector | Admin |
|---|---|---|
| Ver catálogo | sí | sí |
| Agregar, editar, borrar libros | 403 | sí |
| Pedir prestado, renovar | sí (solo los suyos) | — |
| Ver préstamos | solo los suyos | todos |
| Registrar devolución | 403 | sí |
| Ver usuarios | 403 | sí |

## 6. Contrato de la API

URL pública: `https://prestalibros-api.onrender.com` · local: `http://localhost:5180`

Todo menos `salud` y `login` pide el encabezado `Authorization: Bearer <token>`.
Sin token o con un token vencido o alterado la respuesta es **401**.

| Método | Ruta | Quién | Cuerpo | Respuestas |
|---|---|---|---|---|
| GET | `/api/salud` | cualquiera | — | 200 |
| POST | `/api/auth/login` | cualquiera | `{ "usuario", "clave" }` | 200 `{ token, usuarioId, nombre, rol, expira }` · 401 |
| GET | `/api/libros` | con sesión | — | 200 lista con `disponibles` |
| GET | `/api/libros/{id}` | con sesión | — | 200 · 404 |
| POST | `/api/libros` | admin | `{ "titulo", "autor", "ejemplares" }` | 201 · 400 · 403 |
| PUT | `/api/libros/{id}` | admin | `{ "titulo", "autor", "ejemplares" }` | 200 · 400 · 403 · 404 · 409 |
| DELETE | `/api/libros/{id}` | admin | — | 204 · 403 · 404 · 409 |
| GET | `/api/prestamos` | con sesión | — | 200 (lector: los suyos; admin: todos) |
| GET | `/api/prestamos/{id}` | con sesión | — | 200 · 404 si no existe o es de otro |
| POST | `/api/prestamos` | con sesión | `{ "libroId" }` | 201 · 404 · 409 |
| PUT | `/api/prestamos/{id}/renovar` | dueño | — | 200 · 404 · 409 |
| PUT | `/api/prestamos/{id}/devolver` | admin | — | 200 · 403 · 404 · 409 |
| GET | `/api/usuarios` | admin | — | 200 (sin hashes) · 403 |

- Los 400 y 409 traen `{ "mensaje": "..." }` con el motivo y la app lo muestra tal cual.
- El estado viaja como número: `0` Activo, `1` Devuelto. Las fechas van en UTC (ISO 8601).
- Los préstamos se regresan con `libroTitulo` y `usuarioNombre` (un join).
- El dueño de un préstamo nuevo sale del token (`usuario_id`), nunca del cuerpo ni de la URL.
- Consultar o renovar el préstamo de otra persona da **404** y no 403, para no confirmar que existe.
- Todos los casos están en `PrestaLibrosAPI/pruebas.http`.

## 7. Dónde viven los secretos

Ningún secreto está en el código ni en el zip.

| Secreto | En local | En Render |
|---|---|---|
| Cadena de conexión | user-secrets `ConnectionStrings:Biblioteca` | variable `ConnectionStrings__Biblioteca` (cadena de Neon con `-pooler`) |
| Clave para firmar los tokens (32+ caracteres) | user-secrets `Jwt:Clave` | variable `Jwt__Clave` |

- user-secrets guarda los valores en el perfil de Windows (`%APPDATA%\Microsoft\UserSecrets`),
  fuera de la carpeta del proyecto.
- `appsettings.json` solo tiene el emisor del token (`Jwt:Emisor`), que no es secreto.
- Las contraseñas se guardan con BCrypt. En el código solo hay hashes.
- En la app el token va en `SecureStorage` (lo cifra el sistema operativo).
- Si falta un secreto la API no arranca y dice cuál falta.

## 8. Estrategia de conflictos y qué se pierde

- **La app no guarda cambios sin conexión.** Pedir, renovar, devolver o editar un libro se manda
  al servidor en ese momento. Si no hay red sale el error y no se hace nada; no hay cola.
  *Se pierde:* trabajar sin conexión (solo se puede ver la última copia).
- **El servidor gana.** SQLite es solo una copia de lectura: cada vez que la API responde, la
  copia se borra y se reemplaza completa.
- **El servidor vuelve a revisar las reglas.** Si dos lectores ven el mismo libro con 1
  ejemplar, el primero que lo pide se lo lleva y el segundo recibe 409 "Ya no quedan ejemplares".
  *Se pierde:* si las dos peticiones llegan exactamente al mismo tiempo, las dos pueden pasar la
  revisión (no hay transacción ni candado), y se prestaría un ejemplar de más.
- **Edición de libros: gana el último que guarda.** No hay control de versión.
  *Se pierde:* si dos personas editan el mismo libro, el cambio del primero se sobrescribe sin aviso.
- **Borrar un libro borra en cascada sus préstamos ya devueltos.** *Se pierde:* ese historial.

## 9. Lo que no se logró y qué haríamos con dos semanas más

No se logró:

- El bonus sin conexión: sin red solo se puede ver la última copia, no hacer cambios.
- Alta de usuarios: las cuentas vienen del sembrado.
- La URL de Render se cambia a mano en `ApiConfig.cs`.
- Las pruebas son manuales (`pruebas.http`), no automatizadas.

Con dos semanas más:

1. Cola de cambios pendientes en SQLite que se mande al volver la conexión (el bonus offline).
2. Pedir prestado dentro de una transacción para cerrar el hueco del último ejemplar, y un
   token de concurrencia (`xmin` de PostgreSQL) para que una edición vieja reciba 409.
3. Pantalla de la bibliotecaria para dar de alta lectores.
4. Aviso un día antes de que venza un préstamo.
5. Pruebas automáticas de las reglas (xUnit).

## 10. Cuentas de prueba

`admin` (Marta, bibliotecaria), `ana` y `luis` (lectores). Contraseña de las tres: `Biblio2026`.
En los datos de prueba Luis tiene *Pedro Páramo* ya vencido y Ana tiene un préstamo devuelto.
