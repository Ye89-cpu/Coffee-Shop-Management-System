using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YncCafe.Data.Migrations.Business
{
    public partial class PreserveInventoryUnitCost : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.columns
                    WHERE object_id=OBJECT_ID(N'dbo.InventoryTransaction') AND name=N'UnitCost'
                    AND TYPE_NAME(user_type_id) IN ('decimal','numeric') AND precision=18 AND scale=2 AND is_nullable=1)
                    THROW 51010, 'Expected nullable decimal(18,2) inventory unit cost. Check schema.', 1;
                """ + "\n" + Resize("decimal(23,6)"));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.columns
                    WHERE object_id=OBJECT_ID(N'dbo.InventoryTransaction') AND name=N'UnitCost'
                    AND TYPE_NAME(user_type_id) IN ('decimal','numeric') AND precision=23 AND scale=6 AND is_nullable=1)
                    THROW 51011, 'Unexpected inventory cost schema.', 1;
                IF EXISTS (SELECT 1 FROM dbo.InventoryTransaction WITH (TABLOCKX,HOLDLOCK)
                    WHERE UnitCost IS NOT NULL AND (TRY_CONVERT(decimal(18,2),UnitCost) IS NULL
                        OR TRY_CONVERT(decimal(18,2),UnitCost) <> UnitCost))
                    THROW 51012, 'Rollback would lose inventory cost precision.', 1;
                """ + "\n" + Resize("decimal(18,2)"));
        }

        // EF executes the column change and constraint restoration in one transaction.
        private static string Resize(string target) => $"""
            DECLARE @check nvarchar(max);
            SELECT @check = definition FROM sys.check_constraints
            WHERE parent_object_id=OBJECT_ID(N'dbo.InventoryTransaction')
              AND name=N'CK_InventoryTransaction_Cost' AND is_disabled=0 AND is_not_trusted=0;
            IF @check IS NULL
                THROW 51013, 'Expected enabled and trusted CK_InventoryTransaction_Cost.', 1;
            ALTER TABLE dbo.InventoryTransaction DROP CONSTRAINT CK_InventoryTransaction_Cost;
            ALTER TABLE dbo.InventoryTransaction ALTER COLUMN UnitCost {target} NULL;
            DECLARE @restore nvarchar(max) =
                N'ALTER TABLE dbo.InventoryTransaction WITH CHECK ADD CONSTRAINT CK_InventoryTransaction_Cost CHECK ' + @check;
            EXEC sys.sp_executesql @restore;
            """;
    }
}
