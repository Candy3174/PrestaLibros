using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PrestaLibrosAPI.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Libros",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Titulo = table.Column<string>(type: "text", nullable: false),
                    Autor = table.Column<string>(type: "text", nullable: false),
                    Ejemplares = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Libros", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NombreUsuario = table.Column<string>(type: "text", nullable: false),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    ClaveHash = table.Column<string>(type: "text", nullable: false),
                    Rol = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Prestamos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LibroId = table.Column<int>(type: "integer", nullable: false),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    FechaPrestamo = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaLimite = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaDevolucion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Renovaciones = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prestamos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Prestamos_Libros_LibroId",
                        column: x => x.LibroId,
                        principalTable: "Libros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Prestamos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Libros",
                columns: new[] { "Id", "Autor", "Ejemplares", "Titulo" },
                values: new object[,]
                {
                    { 1, "Gabriel García Márquez", 2, "Cien años de soledad" },
                    { 2, "Juan Rulfo", 1, "Pedro Páramo" },
                    { 3, "Octavio Paz", 1, "El laberinto de la soledad" },
                    { 4, "Julio Cortázar", 1, "Rayuela" },
                    { 5, "Isabel Allende", 2, "La casa de los espíritus" },
                    { 6, "Cormen, Leiserson, Rivest y Stein", 3, "Introducción a los algoritmos" },
                    { 7, "Silberschatz, Korth y Sudarshan", 2, "Fundamentos de bases de datos" },
                    { 8, "Antoine de Saint-Exupéry", 2, "El principito" }
                });

            migrationBuilder.InsertData(
                table: "Usuarios",
                columns: new[] { "Id", "ClaveHash", "Nombre", "NombreUsuario", "Rol" },
                values: new object[,]
                {
                    { 1, "$2a$11$DJNrTqKBTa6nk8bwXfBAWuh3LVYcBYhvUO0NESoSCzkw1GPAE2sy.", "Marta", "admin", "admin" },
                    { 2, "$2a$11$dyOSg/1HbA/0pgnfaF2CvOhybdik.WgIsNDgV8puCqyPkC/8gGJMO", "Ana", "ana", "lector" },
                    { 3, "$2a$11$OQEequM9Ueqy/M2bAF6ZjeuFr2Q4NvhtI4e2fIGeTxVRET5UooIXa", "Luis", "luis", "lector" }
                });

            migrationBuilder.InsertData(
                table: "Prestamos",
                columns: new[] { "Id", "Estado", "FechaDevolucion", "FechaLimite", "FechaPrestamo", "LibroId", "Renovaciones", "UsuarioId" },
                values: new object[,]
                {
                    { 1, 0, null, new DateTime(2026, 11, 17, 16, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 10, 16, 0, 0, 0, DateTimeKind.Utc), 2, 0, 3 },
                    { 2, 1, new DateTime(2026, 11, 8, 19, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 9, 17, 30, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 2, 17, 30, 0, 0, DateTimeKind.Utc), 1, 0, 2 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Prestamos_LibroId",
                table: "Prestamos",
                column: "LibroId");

            migrationBuilder.CreateIndex(
                name: "IX_Prestamos_UsuarioId",
                table: "Prestamos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios",
                column: "NombreUsuario",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Prestamos");

            migrationBuilder.DropTable(
                name: "Libros");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
