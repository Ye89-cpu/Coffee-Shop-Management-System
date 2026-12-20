using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YncCafe.Data.Migrations.Business
{
    /// <inheritdoc />
    public partial class AddProductionRecipeManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFinishedProduct",
                table: "RawItem",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ProductionRecipe",
                columns: table => new
                {
                    ProductionRecipeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OutputRawItemId = table.Column<int>(type: "int", nullable: false),
                    YieldQuantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionRecipe", x => x.ProductionRecipeId);
                    table.CheckConstraint("CK_ProductionRecipe_YieldQuantity", "[YieldQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_ProductionRecipe_OutputRawItem",
                        column: x => x.OutputRawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionRecipeItem",
                columns: table => new
                {
                    ProductionRecipeItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductionRecipeId = table.Column<int>(type: "int", nullable: false),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    UnitConversionId = table.Column<int>(type: "int", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionRecipeItem", x => x.ProductionRecipeItemId);
                    table.CheckConstraint("CK_ProductionRecipeItem_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_ProductionRecipeItem_ProductionRecipe",
                        column: x => x.ProductionRecipeId,
                        principalTable: "ProductionRecipe",
                        principalColumn: "ProductionRecipeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionRecipeItem_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionRecipeItem_UnitConversion",
                        column: x => x.UnitConversionId,
                        principalTable: "UnitConversion",
                        principalColumn: "UnitConversionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRecipe_Name",
                table: "ProductionRecipe",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRecipe_OutputRawItemId",
                table: "ProductionRecipe",
                column: "OutputRawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRecipeItem_ProductionRecipeId_RawItemId",
                table: "ProductionRecipeItem",
                columns: new[] { "ProductionRecipeId", "RawItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRecipeItem_RawItemId",
                table: "ProductionRecipeItem",
                column: "RawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRecipeItem_UnitConversionId",
                table: "ProductionRecipeItem",
                column: "UnitConversionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductionRecipeItem");

            migrationBuilder.DropTable(
                name: "ProductionRecipe");

            migrationBuilder.DropColumn(
                name: "IsFinishedProduct",
                table: "RawItem");
        }
    }
}
