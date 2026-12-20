using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YncCafe.Data.Migrations.Business
{
    /// <inheritdoc />
    public partial class AddMenuStockConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LinkedRawItemId",
                table: "Menu",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MenuType",
                table: "Menu",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "MadeToOrder");

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityPerSale",
                table: "Menu",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Menu_LinkedRawItemId",
                table: "Menu",
                column: "LinkedRawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Menu_MenuType",
                table: "Menu",
                column: "MenuType");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Menu_MenuType",
                table: "Menu",
                sql: "[MenuType] IN\r\n(\r\n    'MadeToOrder',\r\n    'FinishedProduct',\r\n    'PurchasedProduct'\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Menu_StockConfiguration",
                table: "Menu",
                sql: "(\r\n    [MenuType] = 'MadeToOrder'\r\n    AND [LinkedRawItemId] IS NULL\r\n    AND [QuantityPerSale] IS NULL\r\n)\r\nOR\r\n(\r\n    [MenuType] IN\r\n    (\r\n        'FinishedProduct',\r\n        'PurchasedProduct'\r\n    )\r\n    AND [LinkedRawItemId] IS NOT NULL\r\n    AND [QuantityPerSale] IS NOT NULL\r\n    AND [QuantityPerSale] > 0\r\n)");

            migrationBuilder.AddForeignKey(
                name: "FK_Menu_LinkedRawItem",
                table: "Menu",
                column: "LinkedRawItemId",
                principalTable: "RawItem",
                principalColumn: "RawItemId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)

        {
            migrationBuilder.Sql(
    """
    IF EXISTS
    (
        SELECT 1
        FROM dbo.Menu
        WHERE MenuType <> 'MadeToOrder'
           OR LinkedRawItemId IS NOT NULL
           OR QuantityPerSale IS NOT NULL
    )
    BEGIN
        THROW 50004,
        'Cannot rollback because linked inventory menus exist.',
        1;
    END;
    """
);
            migrationBuilder.DropForeignKey(
                name: "FK_Menu_LinkedRawItem",
                table: "Menu");

            migrationBuilder.DropIndex(
                name: "IX_Menu_LinkedRawItemId",
                table: "Menu");

            migrationBuilder.DropIndex(
                name: "IX_Menu_MenuType",
                table: "Menu");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Menu_MenuType",
                table: "Menu");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Menu_StockConfiguration",
                table: "Menu");

            migrationBuilder.DropColumn(
                name: "LinkedRawItemId",
                table: "Menu");

            migrationBuilder.DropColumn(
                name: "MenuType",
                table: "Menu");

            migrationBuilder.DropColumn(
                name: "QuantityPerSale",
                table: "Menu");
        }
    }
}
