using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoAdmin.Infrastructure.Migrations
{
    /// <summary>
    /// Fase 1 — retrofit multi-tenant.
    ///
    /// ⚠️ Esta migración se aparta a propósito de lo que genera EF. Una migración
    /// autogenerada añade TenantId con valor por defecto Guid.Empty, y eso dejaría
    /// todos los pedidos históricos huérfanos (el filtro global no los devolvería
    /// nunca). Aquí se hace en el orden correcto:
    ///
    ///   1. Crear Tenants e insertar el restaurante que ya existe (ReiSushi).
    ///   2. Quitar los índices únicos GLOBALES (chocarían con los compuestos).
    ///   3. Añadir TenantId NULLABLE a cada tabla de negocio.
    ///   4. Rellenar el histórico con el tenant de ReiSushi.
    ///   5. Poner NOT NULL.
    ///   6. Recrear índices compuestos (TenantId, ...) + FKs a Tenants.
    ///
    /// Sin backup no se corre. El rollback real es restaurar el dump, no el Down().
    /// </summary>
    public partial class Phase1MultiTenant : Migration
    {
        // GUID fijo del restaurante histórico. Debe coincidir con DefaultTenant.Id.
        private const string DefaultTenantId = "11111111-1111-1111-1111-111111111111";

        // Tablas que pasan a llevar TenantId.
        private static readonly string[] TenantTables =
        {
            "Users",
            "Products",
            "Orders",
            "OrderItems",
            "Customers",
            "CurrentExchangeRates",
            "IdempotencyKeys"
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── 1. Tabla de restaurantes + el que ya existía ────────────────────
            migrationBuilder.CreateTable(
                name: "Tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Trial"),
                    PlanCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Basico"),
                    TrialEndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CurrentPeriodEndUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TimeZone = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "America/Havana"),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "CUP"),
                    WhatsAppMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Qr"),
                    LimitsJson = table.Column<string>(type: "text", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            // El restaurante real que ya estaba en producción. Estado Active porque
            // ya está operando; no es un trial de un cliente nuevo.
            migrationBuilder.InsertData(
                table: "Tenants",
                columns: new[]
                {
                    "Id", "Name", "Slug", "Status", "PlanCode", "TimeZone", "Currency",
                    "WhatsAppMode", "CreatedAtUtc", "UpdatedAtUtc", "TrialEndsAtUtc",
                    "CurrentPeriodEndUtc", "LimitsJson"
                },
                values: new object[]
                {
                    new Guid(DefaultTenantId),
                    "Rei Sushi",
                    "rei-sushi",
                    "Active",
                    "Basico",
                    "America/Havana",
                    "CUP",
                    "Qr",
                    new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc),
                    null,
                    null,
                    null,
                    null
                });

            // ── 2. Fuera los índices únicos GLOBALES ────────────────────────────
            // Si se dejan, dos restaurantes no podrán tener el mismo nombre de
            // producto, el mismo cliente ni el mismo usuario.
            migrationBuilder.DropIndex(name: "IX_Users_FullName", table: "Users");
            migrationBuilder.DropIndex(name: "IX_Users_FullName_IsActive", table: "Users");

            migrationBuilder.DropIndex(name: "IX_Products_Category", table: "Products");
            migrationBuilder.DropIndex(name: "IX_Products_IsActive", table: "Products");
            migrationBuilder.DropIndex(name: "IX_Products_Name", table: "Products");

            migrationBuilder.DropIndex(name: "IX_Orders_CreationAtUtc", table: "Orders");
            migrationBuilder.DropIndex(name: "IX_Orders_CustomerId", table: "Orders");
            migrationBuilder.DropIndex(name: "IX_Orders_Status", table: "Orders");

            migrationBuilder.DropIndex(name: "IX_Customers_FullName", table: "Customers");
            migrationBuilder.DropIndex(name: "IX_Customers_Phone_Value", table: "Customers");

            migrationBuilder.DropIndex(name: "IX_CurrentExchangeRates_Id", table: "CurrentExchangeRates");

            migrationBuilder.DropPrimaryKey(name: "PK_IdempotencyKeys", table: "IdempotencyKeys");

            // ── 3. TenantId nullable + backfill + NOT NULL ──────────────────────
            foreach (var table in TenantTables)
            {
                migrationBuilder.AddColumn<Guid>(
                    name: "TenantId",
                    table: table,
                    type: "uuid",
                    nullable: true);
            }

            // Todo lo que ya existía pertenece a ReiSushi: es el único restaurante
            // que había antes de esta migración.
            foreach (var table in TenantTables)
            {
                migrationBuilder.Sql(
                    $"UPDATE \"{table}\" SET \"TenantId\" = '{DefaultTenantId}' WHERE \"TenantId\" IS NULL;");
            }

            foreach (var table in TenantTables)
            {
                migrationBuilder.AlterColumn<Guid>(
                    name: "TenantId",
                    table: table,
                    type: "uuid",
                    nullable: false,
                    // Sin oldNullable, EF cree que la columna ya era NOT NULL y no
                    // emite el SET NOT NULL: la columna quedaría opcional.
                    oldNullable: true);
            }

            // ── 4. PK compuesta de idempotencia ─────────────────────────────────
            migrationBuilder.AddPrimaryKey(
                name: "PK_IdempotencyKeys",
                table: "IdempotencyKeys",
                columns: new[] { "TenantId", "Key" });

            // ── 5. La tasa de cambio deja de tener Id fijo ──────────────────────
            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                table: "CurrentExchangeRates",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldDefaultValue: new Guid("00000000-0000-0000-0000-000000000001"));

            // ── 6. Índices nuevos (compuestos por tenant) ───────────────────────
            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId_FullName",
                table: "Users",
                columns: new[] { "TenantId", "FullName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId_FullName_IsActive",
                table: "Users",
                columns: new[] { "TenantId", "FullName", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_Category",
                table: "Products",
                columns: new[] { "TenantId", "Category" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_IsActive",
                table: "Products",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_Name",
                table: "Products",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_CreationAtUtc",
                table: "Orders",
                columns: new[] { "TenantId", "CreationAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_CustomerId",
                table: "Orders",
                columns: new[] { "TenantId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_Status",
                table: "Orders",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_TenantId",
                table: "OrderItems",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Phone_Value",
                table: "Customers",
                column: "Phone_Value");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_TenantId_FullName",
                table: "Customers",
                columns: new[] { "TenantId", "FullName" });

            migrationBuilder.CreateIndex(
                name: "IX_CurrentExchangeRates_TenantId",
                table: "CurrentExchangeRates",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Slug",
                table: "Tenants",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Status",
                table: "Tenants",
                column: "Status");

            // Teléfono del cliente único POR RESTAURANTE.
            // EF no puede expresar este índice desde el modelo porque Phone es un
            // owned type (sus columnas no son propiedades del dueño), así que se
            // crea con SQL. Queda documentado por si alguien lo busca en el modelo.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"IX_Customers_TenantId_Phone_Value\" " +
                "ON \"Customers\" (\"TenantId\", \"Phone_Value\");");

            // ── 7. Integridad referencial con Tenants ───────────────────────────
            // Sin FK, un TenantId inventado podría quedar en la base y ser
            // invisible para todos. ON DELETE RESTRICT: un restaurante con datos
            // no se borra de golpe; se cancela (soft delete).
            foreach (var table in TenantTables)
            {
                migrationBuilder.Sql(
                    $"ALTER TABLE \"{table}\" ADD CONSTRAINT \"FK_{table}_Tenants_TenantId\" " +
                    $"FOREIGN KEY (\"TenantId\") REFERENCES \"Tenants\" (\"Id\") ON DELETE RESTRICT;");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rollback "de verdad" = restaurar el dump previo. Este Down devuelve el
            // esquema, pero pierde la información de a qué restaurante pertenecía cada
            // fila (y fallará si ya hay datos de dos tenants con nombres repetidos).
            foreach (var table in TenantTables)
            {
                migrationBuilder.Sql(
                    $"ALTER TABLE \"{table}\" DROP CONSTRAINT IF EXISTS \"FK_{table}_Tenants_TenantId\";");
            }

            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Customers_TenantId_Phone_Value\";");

            migrationBuilder.DropIndex(name: "IX_Users_TenantId_FullName", table: "Users");
            migrationBuilder.DropIndex(name: "IX_Users_TenantId_FullName_IsActive", table: "Users");

            migrationBuilder.DropIndex(name: "IX_Products_TenantId_Category", table: "Products");
            migrationBuilder.DropIndex(name: "IX_Products_TenantId_IsActive", table: "Products");
            migrationBuilder.DropIndex(name: "IX_Products_TenantId_Name", table: "Products");

            migrationBuilder.DropIndex(name: "IX_Orders_TenantId_CreationAtUtc", table: "Orders");
            migrationBuilder.DropIndex(name: "IX_Orders_TenantId_CustomerId", table: "Orders");
            migrationBuilder.DropIndex(name: "IX_Orders_TenantId_Status", table: "Orders");

            migrationBuilder.DropIndex(name: "IX_OrderItems_TenantId", table: "OrderItems");

            migrationBuilder.DropIndex(name: "IX_Customers_Phone_Value", table: "Customers");
            migrationBuilder.DropIndex(name: "IX_Customers_TenantId_FullName", table: "Customers");

            migrationBuilder.DropIndex(name: "IX_CurrentExchangeRates_TenantId", table: "CurrentExchangeRates");

            migrationBuilder.DropPrimaryKey(name: "PK_IdempotencyKeys", table: "IdempotencyKeys");

            foreach (var table in TenantTables)
            {
                migrationBuilder.DropColumn(name: "TenantId", table: table);
            }

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                table: "CurrentExchangeRates",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000001"),
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddPrimaryKey(
                name: "PK_IdempotencyKeys",
                table: "IdempotencyKeys",
                column: "Key");

            migrationBuilder.CreateIndex(
                name: "IX_Users_FullName",
                table: "Users",
                column: "FullName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_FullName_IsActive",
                table: "Users",
                columns: new[] { "FullName", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Category",
                table: "Products",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsActive",
                table: "Products",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name",
                table: "Products",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CreationAtUtc",
                table: "Orders",
                column: "CreationAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerId",
                table: "Orders",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status",
                table: "Orders",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_FullName",
                table: "Customers",
                column: "FullName");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Phone_Value",
                table: "Customers",
                column: "Phone_Value",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurrentExchangeRates_Id",
                table: "CurrentExchangeRates",
                column: "Id",
                unique: true);

            migrationBuilder.DropTable(name: "Tenants");
        }
    }
}
