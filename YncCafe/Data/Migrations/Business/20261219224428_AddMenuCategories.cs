using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YncCafe.Data.Migrations.Business
{
    /// <inheritdoc />
    public partial class AddMenuCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Menu",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MenuCategoryId",
                table: "Menu",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MenuCategory",
                columns: table => new
                {
                    MenuCategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuCategory", x => x.MenuCategoryId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Menu_MenuCategoryId",
                table: "Menu",
                column: "MenuCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategory_Name",
                table: "MenuCategory",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Menu_MenuCategory",
                table: "Menu",
                column: "MenuCategoryId",
                principalTable: "MenuCategory",
                principalColumn: "MenuCategoryId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Menu_MenuCategory",
                table: "Menu");

            migrationBuilder.DropTable(
                name: "MenuCategory");

            migrationBuilder.DropIndex(
                name: "IX_Menu_MenuCategoryId",
                table: "Menu");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Menu");

            migrationBuilder.DropColumn(
                name: "MenuCategoryId",
                table: "Menu");
        }
    }
}
