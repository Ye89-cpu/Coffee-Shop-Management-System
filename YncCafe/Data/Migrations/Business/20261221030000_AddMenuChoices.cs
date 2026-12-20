using Microsoft.EntityFrameworkCore.Migrations;

namespace YncCafe.Data.Migrations.Business;

public partial class AddMenuChoices : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name:"OptionSummary",table:"OrderItems",
            type:"nvarchar(2000)",maxLength:2000,nullable:true);

        migrationBuilder.CreateTable(name:"MenuOption", columns: table => new
        {
            MenuOptionId = table.Column<int>(type:"int",nullable:false).Annotation("SqlServer:Identity","1, 1"),
            MenuId = table.Column<int>(type:"int",nullable:false),
            Name = table.Column<string>(type:"nvarchar(60)",maxLength:60,nullable:false),
            Enabled = table.Column<bool>(type:"bit",nullable:false),
            IsSize = table.Column<bool>(type:"bit",nullable:false),
            Price = table.Column<decimal>(type:"decimal(12,2)",precision:12,scale:2,nullable:false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_MenuOption",x=>x.MenuOptionId);
            table.CheckConstraint("CK_MenuOption_Price","[Price] >= 0 AND ([IsSize] = 0 OR [Price] > 0)");
            table.ForeignKey("FK_MenuOption_Menu_MenuId",x=>x.MenuId,"Menu","MenuId",onDelete:ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex(name:"IX_MenuOption_MenuId_IsSize_Name",table:"MenuOption",
            columns:new[]{"MenuId","IsSize","Name"},unique:true,filter:"[Enabled] = 1");

        migrationBuilder.CreateTable(name:"MenuOptionPart", columns: table => new
        {
            MenuOptionId = table.Column<int>(type:"int",nullable:false),
            RawItemId = table.Column<int>(type:"int",nullable:false),
            Amount = table.Column<decimal>(type:"decimal(18,3)",precision:18,scale:3,nullable:false),
            BaseUnit = table.Column<string>(type:"nvarchar(100)",maxLength:100,nullable:false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_MenuOptionPart",x=>new { x.MenuOptionId,x.RawItemId });
            table.CheckConstraint("CK_MenuOptionPart_Amount","[Amount] > 0");
            table.ForeignKey("FK_MenuOptionPart_MenuOption_MenuOptionId",x=>x.MenuOptionId,
                "MenuOption","MenuOptionId",onDelete:ReferentialAction.Cascade);
            table.ForeignKey("FK_MenuOptionPart_RawItem_RawItemId",x=>x.RawItemId,
                "RawItem","RawItemId",onDelete:ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex(name:"IX_MenuOptionPart_RawItemId",table:"MenuOptionPart",column:"RawItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM dbo.MenuOption) OR EXISTS (SELECT 1 FROM dbo.OrderItems WHERE OptionSummary IS NOT NULL)
                THROW 51016, 'Menu choices or order history exist. Restore a backup instead of dropping them.', 1;
            """);
        migrationBuilder.DropTable("MenuOptionPart");
        migrationBuilder.DropTable("MenuOption");
        migrationBuilder.DropColumn("OptionSummary","OrderItems");
    }
}
