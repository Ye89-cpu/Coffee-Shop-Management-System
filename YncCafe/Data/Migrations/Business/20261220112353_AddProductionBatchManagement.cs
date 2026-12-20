using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YncCafe.Data.Migrations.Business
{
    /// <inheritdoc />
    public partial class AddProductionBatchManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FinishedProductBatchId",
                table: "InventoryTransaction",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductionBatchId",
                table: "InventoryTransaction",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProductionBatch",
                columns: table => new
                {
                    ProductionBatchId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProductionRecipeId = table.Column<int>(type: "int", nullable: false),
                    OutputRawItemId = table.Column<int>(type: "int", nullable: false),
                    BatchCount = table.Column<int>(type: "int", nullable: false),
                    YieldPerBatch = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ExpectedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ActualQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    EstimatedTotalCost = table.Column<decimal>(type: "decimal(23,5)", precision: 23, scale: 5, nullable: false),
                    ActualTotalCost = table.Column<decimal>(type: "decimal(23,5)", precision: 23, scale: 5, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(23,6)", precision: 23, scale: 6, nullable: false),
                    ProducedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProducedByUserId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Completed"),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionBatch", x => x.ProductionBatchId);
                    table.CheckConstraint("CK_ProductionBatch_ActualQuantity", "[ActualQuantity] > 0");
                    table.CheckConstraint("CK_ProductionBatch_BatchCount", "[BatchCount] > 0");
                    table.CheckConstraint("CK_ProductionBatch_ClientRequestId", "[ClientRequestId] <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_ProductionBatch_Cost", "[EstimatedTotalCost] >= 0 AND [ActualTotalCost] >= 0 AND [UnitCost] >= 0");
                    table.CheckConstraint("CK_ProductionBatch_ExpectedQuantity", "[ExpectedQuantity] > 0 AND [ExpectedQuantity] = [BatchCount] * [YieldPerBatch]");
                    table.CheckConstraint("CK_ProductionBatch_Status", "[Status] IN ('Completed', 'Reversed')");
                    table.CheckConstraint("CK_ProductionBatch_YieldPerBatch", "[YieldPerBatch] > 0");
                    table.ForeignKey(
                        name: "FK_ProductionBatch_OutputRawItem",
                        column: x => x.OutputRawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionBatch_ProductionRecipe",
                        column: x => x.ProductionRecipeId,
                        principalTable: "ProductionRecipe",
                        principalColumn: "ProductionRecipeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinishedProductBatch",
                columns: table => new
                {
                    FinishedProductBatchId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductionBatchId = table.Column<int>(type: "int", nullable: false),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    QuantityProduced = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    QuantityRemaining = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(23,6)", precision: 23, scale: 6, nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinishedProductBatch", x => x.FinishedProductBatchId);
                    table.CheckConstraint("CK_FinishedProductBatch_QuantityProduced", "[QuantityProduced] > 0");
                    table.CheckConstraint("CK_FinishedProductBatch_QuantityRemaining", "[QuantityRemaining] >= 0 AND [QuantityRemaining] <= [QuantityProduced]");
                    table.CheckConstraint("CK_FinishedProductBatch_UnitCost", "[UnitCost] >= 0");
                    table.ForeignKey(
                        name: "FK_FinishedProductBatch_ProductionBatch",
                        column: x => x.ProductionBatchId,
                        principalTable: "ProductionBatch",
                        principalColumn: "ProductionBatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinishedProductBatch_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionBatchItem",
                columns: table => new
                {
                    ProductionBatchItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductionBatchId = table.Column<int>(type: "int", nullable: false),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    SupplierDeliveryItemId = table.Column<int>(type: "int", nullable: false),
                    QuantityUsed = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalCost = table.Column<decimal>(type: "decimal(23,5)", precision: 23, scale: 5, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionBatchItem", x => x.ProductionBatchItemId);
                    table.CheckConstraint("CK_ProductionBatchItem_QuantityUsed", "[QuantityUsed] > 0");
                    table.CheckConstraint("CK_ProductionBatchItem_TotalCost", "[TotalCost] >= 0");
                    table.CheckConstraint("CK_ProductionBatchItem_UnitCost", "[UnitCost] >= 0");
                    table.ForeignKey(
                        name: "FK_ProductionBatchItem_ProductionBatch",
                        column: x => x.ProductionBatchId,
                        principalTable: "ProductionBatch",
                        principalColumn: "ProductionBatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionBatchItem_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionBatchItem_SupplierDeliveryItem",
                        column: x => x.SupplierDeliveryItemId,
                        principalTable: "SupplierDeliveryItem",
                        principalColumn: "SupplierDeliveryItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransaction_FinishedProductBatch",
                table: "InventoryTransaction",
                column: "FinishedProductBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransaction_ProductionBatch",
                table: "InventoryTransaction",
                column: "ProductionBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_FinishedProductBatch_FEFO",
                table: "FinishedProductBatch",
                columns: new[] { "RawItemId", "ExpiryDate", "FinishedProductBatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinishedProductBatch_ProductionBatchId",
                table: "FinishedProductBatch",
                column: "ProductionBatchId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBatch_BatchNumber",
                table: "ProductionBatch",
                column: "BatchNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBatch_ClientRequestId",
                table: "ProductionBatch",
                column: "ClientRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBatch_Output_Date",
                table: "ProductionBatch",
                columns: new[] { "OutputRawItemId", "ProducedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBatch_ProductionRecipeId",
                table: "ProductionBatch",
                column: "ProductionRecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBatchItem_RawItemId",
                table: "ProductionBatchItem",
                column: "RawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBatchItem_SupplierDeliveryItemId",
                table: "ProductionBatchItem",
                column: "SupplierDeliveryItemId");

            migrationBuilder.CreateIndex(
                name: "UX_ProductionBatchItem_SourceBatch",
                table: "ProductionBatchItem",
                columns: new[] { "ProductionBatchId", "SupplierDeliveryItemId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryTransaction_FinishedProductBatch",
                table: "InventoryTransaction",
                column: "FinishedProductBatchId",
                principalTable: "FinishedProductBatch",
                principalColumn: "FinishedProductBatchId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryTransaction_ProductionBatch",
                table: "InventoryTransaction",
                column: "ProductionBatchId",
                principalTable: "ProductionBatch",
                principalColumn: "ProductionBatchId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InventoryTransaction_FinishedProductBatch",
                table: "InventoryTransaction");

            migrationBuilder.DropForeignKey(
                name: "FK_InventoryTransaction_ProductionBatch",
                table: "InventoryTransaction");

            migrationBuilder.DropTable(
                name: "FinishedProductBatch");

            migrationBuilder.DropTable(
                name: "ProductionBatchItem");

            migrationBuilder.DropTable(
                name: "ProductionBatch");

            migrationBuilder.DropIndex(
                name: "IX_InventoryTransaction_FinishedProductBatch",
                table: "InventoryTransaction");

            migrationBuilder.DropIndex(
                name: "IX_InventoryTransaction_ProductionBatch",
                table: "InventoryTransaction");

            migrationBuilder.DropColumn(
                name: "FinishedProductBatchId",
                table: "InventoryTransaction");

            migrationBuilder.DropColumn(
                name: "ProductionBatchId",
                table: "InventoryTransaction");
        }
    }
}
