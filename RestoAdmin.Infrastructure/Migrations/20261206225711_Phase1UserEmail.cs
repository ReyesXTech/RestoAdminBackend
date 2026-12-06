using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoAdmin.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase1UserEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Users",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            // Backfill: el administrador histórico entraba con nombre de usuario.
            // Se le asigna el email por defecto SOLO AL PRIMERO (el índice es único
            // global, y en bases de ensayo puede haber más de un "admin").
            // Los demás usuarios históricos conservan el login por nombre de usuario.
            migrationBuilder.Sql(
                "UPDATE \"Users\" SET \"Email\" = 'admin@restoadmin.local' " +
                "WHERE \"Id\" = (" +
                "  SELECT \"Id\" FROM \"Users\" " +
                "  WHERE \"Email\" IS NULL AND \"FullName\" = 'admin' " +
                "  ORDER BY \"CreatedAtUtc\" ASC, \"Id\" ASC LIMIT 1" +
                ");");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Users");
        }
    }
}
