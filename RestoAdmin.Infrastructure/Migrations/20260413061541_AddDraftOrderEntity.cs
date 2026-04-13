using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoAdmin.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDraftOrderEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DraftOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Phone_Value = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Delivery_City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Delivery_Municipality = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Delivery_MainStreet = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Delivery_Street1 = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Delivery_Street2 = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Delivery_HouseNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Delivery_ApartmentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Delivery_AdditionalInfo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DesiredDeliveryTimeUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateCustomerName = table.Column<bool>(type: "boolean", nullable: false),
                    UpdateCustomerAddress = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftOrders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DraftOrderItem",
                columns: table => new
                {
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    DraftOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UnitPriceAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    UnitPriceCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftOrderItem", x => new { x.DraftOrderId, x.ProductId });
                    table.ForeignKey(
                        name: "FK_DraftOrderItem_DraftOrders_DraftOrderId",
                        column: x => x.DraftOrderId,
                        principalTable: "DraftOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DraftOrderItem");

            migrationBuilder.DropTable(
                name: "DraftOrders");
        }
    }
}
