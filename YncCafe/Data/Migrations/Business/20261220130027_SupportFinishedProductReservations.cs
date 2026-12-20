using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YncCafe.Data.Migrations.Business
{
    /// <inheritdoc />
    public partial class SupportFinishedProductReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reservation_DeliveryItem",
                table: "OrderIngredientReservation");

            // Support existing databases with either
            // a unique constraint or a unique index.
            migrationBuilder.Sql(
                """
                IF EXISTS
                (
                    SELECT 1
                    FROM sys.key_constraints
                    WHERE name = N'UQ_OrderItem_RawItem_Batch'
                    AND parent_object_id =
                        OBJECT_ID(N'dbo.OrderIngredientReservation')
                    AND type = 'UQ'
                )
                BEGIN
                    ALTER TABLE dbo.OrderIngredientReservation
                    DROP CONSTRAINT UQ_OrderItem_RawItem_Batch;
                END
                ELSE IF EXISTS
                (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = N'UQ_OrderItem_RawItem_Batch'
                    AND object_id =
                        OBJECT_ID(N'dbo.OrderIngredientReservation')
                    AND is_unique = 1
                    AND is_unique_constraint = 0
                )
                BEGIN
                    DROP INDEX UQ_OrderItem_RawItem_Batch
                    ON dbo.OrderIngredientReservation;
                END
                ELSE
                BEGIN
                    THROW 50002,
                    'Expected reservation unique constraint or index was not found.',
                    1;
                END;
                """
            );

            migrationBuilder.AlterColumn<int>(
                name: "SupplierDeliveryItemId",
                table: "OrderIngredientReservation",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "FinishedProductBatchId",
                table: "OrderIngredientReservation",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reservation_FinishedBatch_Status",
                table: "OrderIngredientReservation",
                columns: new[] { "FinishedProductBatchId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UQ_OrderItem_RawItem_Batch",
                table: "OrderIngredientReservation",
                columns: new[] { "OrderItemId", "RawItemId", "SupplierDeliveryItemId" },
                unique: true,
                filter: "[SupplierDeliveryItemId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_OrderItem_RawItem_FinishedBatch",
                table: "OrderIngredientReservation",
                columns: new[] { "OrderItemId", "RawItemId", "FinishedProductBatchId" },
                unique: true,
                filter: "[FinishedProductBatchId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reservation_StockSource",
                table: "OrderIngredientReservation",
                sql: "(\r\n    [SupplierDeliveryItemId] IS NOT NULL\r\n    AND [FinishedProductBatchId] IS NULL\r\n)\r\nOR\r\n(\r\n    [SupplierDeliveryItemId] IS NULL\r\n    AND [FinishedProductBatchId] IS NOT NULL\r\n)");

            migrationBuilder.AddForeignKey(
                name: "FK_Reservation_DeliveryItem",
                table: "OrderIngredientReservation",
                column: "SupplierDeliveryItemId",
                principalTable: "SupplierDeliveryItem",
                principalColumn: "SupplierDeliveryItemId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reservation_FinishedProductBatch",
                table: "OrderIngredientReservation",
                column: "FinishedProductBatchId",
                principalTable: "FinishedProductBatch",
                principalColumn: "FinishedProductBatchId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Prevent rollback when finished product
            // reservation history already exists.
            migrationBuilder.Sql(
                """
                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.OrderIngredientReservation
                    WHERE FinishedProductBatchId IS NOT NULL
                       OR SupplierDeliveryItemId IS NULL
                )
                BEGIN
                    THROW 50003,
                    'Cannot rollback because finished product reservations exist.',
                    1;
                END;
                """
            );

            migrationBuilder.DropForeignKey(
                name: "FK_Reservation_DeliveryItem",
                table: "OrderIngredientReservation");

            migrationBuilder.DropForeignKey(
                name: "FK_Reservation_FinishedProductBatch",
                table: "OrderIngredientReservation");

            migrationBuilder.DropIndex(
                name: "IX_Reservation_FinishedBatch_Status",
                table: "OrderIngredientReservation");

            migrationBuilder.DropIndex(
                name: "UQ_OrderItem_RawItem_Batch",
                table: "OrderIngredientReservation");

            migrationBuilder.DropIndex(
                name: "UQ_OrderItem_RawItem_FinishedBatch",
                table: "OrderIngredientReservation");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reservation_StockSource",
                table: "OrderIngredientReservation");

            migrationBuilder.DropColumn(
                name: "FinishedProductBatchId",
                table: "OrderIngredientReservation");

            migrationBuilder.AlterColumn<int>(
                name: "SupplierDeliveryItemId",
                table: "OrderIngredientReservation",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UQ_OrderItem_RawItem_Batch",
                table: "OrderIngredientReservation",
                columns: new[] { "OrderItemId", "RawItemId", "SupplierDeliveryItemId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Reservation_DeliveryItem",
                table: "OrderIngredientReservation",
                column: "SupplierDeliveryItemId",
                principalTable: "SupplierDeliveryItem",
                principalColumn: "SupplierDeliveryItemId");
        }
    }
}