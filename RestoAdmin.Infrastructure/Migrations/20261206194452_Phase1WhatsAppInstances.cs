using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoAdmin.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase1WhatsAppInstances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WhatsAppInstances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstanceName = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Creating"),
                    PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WhatsAppInstances", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppInstances_InstanceName",
                table: "WhatsAppInstances",
                column: "InstanceName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppInstances_TenantId",
                table: "WhatsAppInstances",
                column: "TenantId");

            // La instancia que ya existe. Sin esta fila, el bot no podría
            // resolver su restaurante y el menú seguiría mezclando tenants.
            //
            // El nombre se leyó de evolution."Instance" en la base real: es
            // "rafa-test", NO el slug del restaurante. La doc asumía que serían
            // iguales; la tabla de mapeo es lo que manda.
            migrationBuilder.InsertData(
                table: "WhatsAppInstances",
                columns: new[] { "Id", "TenantId", "InstanceName", "Status", "PhoneNumber", "CreatedAtUtc", "UpdatedAtUtc" },
                values: new object[]
                {
                    new Guid("33333333-3333-3333-3333-333333333333"),
                    new Guid("11111111-1111-1111-1111-111111111111"),
                    "rafa-test",
                    "Connected",
                    null,
                    new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc),
                    null
                });

            migrationBuilder.Sql(
                "ALTER TABLE \"WhatsAppInstances\" ADD CONSTRAINT \"FK_WhatsAppInstances_Tenants_TenantId\" " +
                "FOREIGN KEY (\"TenantId\") REFERENCES \"Tenants\" (\"Id\") ON DELETE CASCADE;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WhatsAppInstances");
        }
    }
}
