using Microsoft.EntityFrameworkCore.Migrations;

namespace YncCafe.Data.Migrations.Business;

public partial class AddMenuPhotos : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MenuPhoto",
            columns: table => new {
                MenuId = table.Column<int>(type: "int", nullable: false),
                Jpeg = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
            },
            constraints: table => {
                table.PrimaryKey("PK_MenuPhoto", x => x.MenuId);
                table.ForeignKey("FK_MenuPhoto_Menu_MenuId", x => x.MenuId,
                    "Menu", "MenuId", onDelete: ReferentialAction.Cascade);
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM dbo.MenuPhoto) THROW 51015, 'Export and remove menu photos before downgrade.', 1;");
        migrationBuilder.DropTable("MenuPhoto");
    }
}
