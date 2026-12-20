using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YncCafe.Data.Migrations.Business
{
    public partial class SupportProductionTransactionTypes
        : Migration
    {
        protected override void Up(
            MigrationBuilder migrationBuilder)
        {
            // Remove the existing transaction type constraint
            // if present in the database.

            migrationBuilder.Sql(
                """
                IF EXISTS
                (
                    SELECT 1
                    FROM sys.check_constraints
                    WHERE name = N'CK_InventoryTransaction_Type'
                    AND parent_object_id =
                        OBJECT_ID(N'dbo.InventoryTransaction')
                )
                BEGIN
                    ALTER TABLE dbo.InventoryTransaction
                    DROP CONSTRAINT CK_InventoryTransaction_Type;
                END;
                """
            );

            // Preserve existing transaction types
            // and support production transactions.

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventoryTransaction_Type",
                schema: "dbo",
                table: "InventoryTransaction",
                sql:
                    """
                    [TransactionType] IN
                    (
                        'StockReceived',
                        'OrderConsumption',
                        'ManualAdjustment',
                        'Waste',
                        'Expired',
                        'CustomerReturn',
                        'RefundRestock',
                        'ProductionOut',
                        'ProductionIn'
                    )
                    """
            );
        }

        protected override void Down(
            MigrationBuilder migrationBuilder)
        {
            // Prevent rollback when production history exists.

            migrationBuilder.Sql(
                """
                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.InventoryTransaction
                    WHERE TransactionType IN
                    (
                        'ProductionOut',
                        'ProductionIn'
                    )
                )
                BEGIN
                    THROW 50001,
                    'Cannot rollback while production transactions exist.',
                    1;
                END;
                """
            );

            migrationBuilder.DropCheckConstraint(
                name: "CK_InventoryTransaction_Type",
                schema: "dbo",
                table: "InventoryTransaction"
            );

            // Restore original transaction types.

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventoryTransaction_Type",
                schema: "dbo",
                table: "InventoryTransaction",
                sql:
                    """
                    [TransactionType] IN
                    (
                        'StockReceived',
                        'OrderConsumption',
                        'ManualAdjustment',
                        'Waste',
                        'Expired',
                        'CustomerReturn',
                        'RefundRestock'
                    )
                    """
            );
        }
    }
}