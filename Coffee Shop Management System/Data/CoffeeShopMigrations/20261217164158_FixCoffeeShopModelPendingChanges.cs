using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Coffee_Shop_Management_System.Data.CoffeeShopMigrations
{
    /// <inheritdoc />
    public partial class FixCoffeeShopModelPendingChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderIngredientReservations_OrderItems_OrderItemId",
                table: "OrderIngredientReservations");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderIngredientReservations_RawItem_RawItemId",
                table: "OrderIngredientReservations");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderIngredientReservations_SupplierDeliveryItem_SupplierDeliveryItemId",
                table: "OrderIngredientReservations");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "OrderIngredientReservations",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<decimal>(
                name: "QuantityReserved",
                table: "OrderIngredientReservations",
                type: "decimal(18,3)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderIngredientReservations_OrderItems_OrderItemId",
                table: "OrderIngredientReservations",
                column: "OrderItemId",
                principalTable: "OrderItems",
                principalColumn: "OrderItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderIngredientReservations_RawItem_RawItemId",
                table: "OrderIngredientReservations",
                column: "RawItemId",
                principalTable: "RawItem",
                principalColumn: "RawItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderIngredientReservations_SupplierDeliveryItem_SupplierDeliveryItemId",
                table: "OrderIngredientReservations",
                column: "SupplierDeliveryItemId",
                principalTable: "SupplierDeliveryItem",
                principalColumn: "SupplierDeliveryItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderIngredientReservations_OrderItems_OrderItemId",
                table: "OrderIngredientReservations");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderIngredientReservations_RawItem_RawItemId",
                table: "OrderIngredientReservations");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderIngredientReservations_SupplierDeliveryItem_SupplierDeliveryItemId",
                table: "OrderIngredientReservations");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "OrderIngredientReservations",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<decimal>(
                name: "QuantityReserved",
                table: "OrderIngredientReservations",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderIngredientReservations_OrderItems_OrderItemId",
                table: "OrderIngredientReservations",
                column: "OrderItemId",
                principalTable: "OrderItems",
                principalColumn: "OrderItemId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderIngredientReservations_RawItem_RawItemId",
                table: "OrderIngredientReservations",
                column: "RawItemId",
                principalTable: "RawItem",
                principalColumn: "RawItemId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderIngredientReservations_SupplierDeliveryItem_SupplierDeliveryItemId",
                table: "OrderIngredientReservations",
                column: "SupplierDeliveryItemId",
                principalTable: "SupplierDeliveryItem",
                principalColumn: "SupplierDeliveryItemId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
