using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoAdmin.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryFeeModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryFeeMode",
                table: "Tenants",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Messenger");

            migrationBuilder.AddColumn<string>(
                name: "DeliveryFeeOwner",
                table: "Orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryFee_Amount",
                table: "Orders",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryFee_Currency",
                table: "Orders",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryZoneName",
                table: "Orders",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RestaurantPayment_Amount",
                table: "Orders",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RestaurantPayment_Currency",
                table: "Orders",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveryFeeMode",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "DeliveryFeeOwner",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryFee_Amount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryFee_Currency",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryZoneName",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RestaurantPayment_Amount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RestaurantPayment_Currency",
                table: "Orders");
        }
    }
}
