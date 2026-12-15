using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Coffee_Shop_Management_System.Data.CoffeeShopMigrations
{
    /// <inheritdoc />
    public partial class InitialCoffeeShopSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CafeTable",
                columns: table => new
                {
                    CafeTableId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TableNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    QRToken = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CafeTabl__4BDCF7015CD7B232", x => x.CafeTableId);
                });

            migrationBuilder.CreateTable(
                name: "Menu",
                columns: table => new
                {
                    MenuId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SellingPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Menu__C99ED23085C91572", x => x.MenuId);
                });

            migrationBuilder.CreateTable(
                name: "RawItemType",
                columns: table => new
                {
                    RawItemTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RawItemT__66B425BDFCC735DE", x => x.RawItemTypeId);
                });

            migrationBuilder.CreateTable(
                name: "Supplier",
                columns: table => new
                {
                    SupplierId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Supplier__4BE666B409D29A42", x => x.SupplierId);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    OrderId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: true),
                    CafeTableId = table.Column<int>(type: "int", nullable: true),
                    OrderedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysdatetime())"),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Pending"),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    OrderSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Counter")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Orders__C3905BCFDFFF6502", x => x.OrderId);
                    table.ForeignKey(
                        name: "FK_Orders_CafeTable",
                        column: x => x.CafeTableId,
                        principalTable: "CafeTable",
                        principalColumn: "CafeTableId");
                });

            migrationBuilder.CreateTable(
                name: "Recipe",
                columns: table => new
                {
                    RecipeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MenuId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    YieldQuantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false, defaultValue: 1m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Recipe__FDD988B037816EE3", x => x.RecipeId);
                    table.ForeignKey(
                        name: "FK_Recipe_Menu",
                        column: x => x.MenuId,
                        principalTable: "Menu",
                        principalColumn: "MenuId");
                });

            migrationBuilder.CreateTable(
                name: "RawItem",
                columns: table => new
                {
                    RawItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RawItemTypeId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    BaseUnit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ReorderLevel = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RawItem__1D8ED89E05EC4C95", x => x.RawItemId);
                    table.ForeignKey(
                        name: "FK_RawItem_Type",
                        column: x => x.RawItemTypeId,
                        principalTable: "RawItemType",
                        principalColumn: "RawItemTypeId");
                });

            migrationBuilder.CreateTable(
                name: "SupplierDelivery",
                columns: table => new
                {
                    SupplierDeliveryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: false),
                    DeliveredByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysdatetime())"),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Supplier__44CEA8F3BCB53013", x => x.SupplierDeliveryId);
                    table.ForeignKey(
                        name: "FK_Delivery_Supplier",
                        column: x => x.SupplierId,
                        principalTable: "Supplier",
                        principalColumn: "SupplierId");
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    OrderItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    MenuId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", nullable: true, computedColumnSql: "(CONVERT([decimal](18,2),[Quantity]*[UnitPrice]))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__OrderIte__57ED068121C64509", x => x.OrderItemId);
                    table.ForeignKey(
                        name: "FK_OrderItems_Menu",
                        column: x => x.MenuId,
                        principalTable: "Menu",
                        principalColumn: "MenuId");
                    table.ForeignKey(
                        name: "FK_OrderItems_Order",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId");
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    PaymentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Pending"),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CashReceived = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ChangeAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    BankingProvider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TransactionReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReceivedByUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Payments__9B556A384CE396A4", x => x.PaymentId);
                    table.ForeignKey(
                        name: "FK_Payments_Order",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId");
                });

            migrationBuilder.CreateTable(
                name: "Inventory",
                columns: table => new
                {
                    InventoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    QuantityOnHand = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Inventor__F5FDE6B33E2F7DCF", x => x.InventoryId);
                    table.ForeignKey(
                        name: "FK_Inventory_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId");
                });

            migrationBuilder.CreateTable(
                name: "PriceChange",
                columns: table => new
                {
                    PriceChangeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    SupplierId = table.Column<int>(type: "int", nullable: true),
                    ReviewedByUserId = table.Column<int>(type: "int", nullable: true),
                    OldUnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    NewUnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ChangePercent = table.Column<decimal>(type: "decimal(9,2)", nullable: true, computedColumnSql: "(case when [OldUnitCost]=(0) then NULL else CONVERT([decimal](9,2),(([NewUnitCost]-[OldUnitCost])*(100.0))/nullif([OldUnitCost],(0))) end)", stored: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PriceCha__C9C66DF982273DFA", x => x.PriceChangeId);
                    table.ForeignKey(
                        name: "FK_PriceChange_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId");
                    table.ForeignKey(
                        name: "FK_PriceChange_Supplier",
                        column: x => x.SupplierId,
                        principalTable: "Supplier",
                        principalColumn: "SupplierId");
                });

            migrationBuilder.CreateTable(
                name: "UnitConversion",
                columns: table => new
                {
                    UnitConversionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    FromUnit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ToUnit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Factor = table.Column<decimal>(type: "decimal(18,6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UnitConv__5D64C5BFA6CA4781", x => x.UnitConversionId);
                    table.ForeignKey(
                        name: "FK_Conversion_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId");
                });

            migrationBuilder.CreateTable(
                name: "SupplierDeliveryItem",
                columns: table => new
                {
                    SupplierDeliveryItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierDeliveryId = table.Column<int>(type: "int", nullable: false),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    QuantityReceived = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    QuantityRemaining = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: true, computedColumnSql: "(CONVERT([decimal](18,2),[QuantityReceived]*[UnitCost]))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Supplier__AF2428D5479175FE", x => x.SupplierDeliveryItemId);
                    table.ForeignKey(
                        name: "FK_DeliveryItem_Delivery",
                        column: x => x.SupplierDeliveryId,
                        principalTable: "SupplierDelivery",
                        principalColumn: "SupplierDeliveryId");
                    table.ForeignKey(
                        name: "FK_DeliveryItem_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId");
                });

            migrationBuilder.CreateTable(
                name: "Refunds",
                columns: table => new
                {
                    RefundId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestedByUserId = table.Column<int>(type: "int", nullable: true),
                    ReviewedByUserId = table.Column<int>(type: "int", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PayoutStartedByUserId = table.Column<int>(type: "int", nullable: true),
                    PayoutStartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PayoutReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PaymentId = table.Column<int>(type: "int", nullable: false),
                    ProcessedByUserId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysdatetime())"),
                    RefundedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Refunds__725AB920B7EF4928", x => x.RefundId);
                    table.ForeignKey(
                        name: "FK_Refunds_Payment",
                        column: x => x.PaymentId,
                        principalTable: "Payments",
                        principalColumn: "PaymentId");
                });

            migrationBuilder.CreateTable(
                name: "RecipeItem",
                columns: table => new
                {
                    RecipeItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecipeId = table.Column<int>(type: "int", nullable: false),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    UnitConversionId = table.Column<int>(type: "int", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RecipeIt__5C2588EC9B460AA8", x => x.RecipeItemId);
                    table.ForeignKey(
                        name: "FK_RecipeItem_Conversion",
                        column: x => x.UnitConversionId,
                        principalTable: "UnitConversion",
                        principalColumn: "UnitConversionId");
                    table.ForeignKey(
                        name: "FK_RecipeItem_RawItem",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId");
                    table.ForeignKey(
                        name: "FK_RecipeItem_Recipe",
                        column: x => x.RecipeId,
                        principalTable: "Recipe",
                        principalColumn: "RecipeId");
                });

            migrationBuilder.CreateTable(
                name: "OrderIngredientReservations",
                columns: table => new
                {
                    ReservationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderItemId = table.Column<int>(type: "int", nullable: false),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    SupplierDeliveryItemId = table.Column<int>(type: "int", nullable: false),
                    QuantityReserved = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReservedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConsumedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderIngredientReservations", x => x.ReservationId);
                    table.ForeignKey(
                        name: "FK_OrderIngredientReservations_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "OrderItemId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderIngredientReservations_RawItem_RawItemId",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderIngredientReservations_SupplierDeliveryItem_SupplierDeliveryItemId",
                        column: x => x.SupplierDeliveryItemId,
                        principalTable: "SupplierDeliveryItem",
                        principalColumn: "SupplierDeliveryItemId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InventoryTransactions",
                columns: table => new
                {
                    InventoryTransactionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceConsumptionId = table.Column<int>(type: "int", nullable: true),
                    RawItemId = table.Column<int>(type: "int", nullable: false),
                    SupplierDeliveryItemId = table.Column<int>(type: "int", nullable: true),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    OrderItemId = table.Column<int>(type: "int", nullable: true),
                    RefundId = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    TransactionType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QuantityChange = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalQuantityBefore = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalQuantityAfter = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    BatchQuantityBefore = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    BatchQuantityAfter = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryTransactions", x => x.InventoryTransactionId);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "OrderItemId");
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId");
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_RawItem_RawItemId",
                        column: x => x.RawItemId,
                        principalTable: "RawItem",
                        principalColumn: "RawItemId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_Refunds_RefundId",
                        column: x => x.RefundId,
                        principalTable: "Refunds",
                        principalColumn: "RefundId");
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_SupplierDeliveryItem_SupplierDeliveryItemId",
                        column: x => x.SupplierDeliveryItemId,
                        principalTable: "SupplierDeliveryItem",
                        principalColumn: "SupplierDeliveryItemId");
                });

            migrationBuilder.CreateIndex(
                name: "UQ__CafeTabl__7CC967E51072A645",
                table: "CafeTable",
                column: "QRToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__CafeTabl__E8E0DB521C7ACBDE",
                table: "CafeTable",
                column: "TableNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__Inventor__1D8ED89F6FFFB17C",
                table: "Inventory",
                column: "RawItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_OrderId",
                table: "InventoryTransactions",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_OrderItemId",
                table: "InventoryTransactions",
                column: "OrderItemId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_RawItemId",
                table: "InventoryTransactions",
                column: "RawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_RefundId",
                table: "InventoryTransactions",
                column: "RefundId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_SupplierDeliveryItemId",
                table: "InventoryTransactions",
                column: "SupplierDeliveryItemId");

            migrationBuilder.CreateIndex(
                name: "UQ__Menu__737584F65CC0B7F0",
                table: "Menu",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderIngredientReservations_OrderItemId",
                table: "OrderIngredientReservations",
                column: "OrderItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderIngredientReservations_RawItemId",
                table: "OrderIngredientReservations",
                column: "RawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderIngredientReservations_SupplierDeliveryItemId",
                table: "OrderIngredientReservations",
                column: "SupplierDeliveryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_MenuId",
                table: "OrderItems",
                column: "MenuId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CafeTableId",
                table: "Orders",
                column: "CafeTableId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderedAt",
                table: "Orders",
                column: "OrderedAt");

            migrationBuilder.CreateIndex(
                name: "UX_Payments_BankingReference",
                table: "Payments",
                columns: new[] { "BankingProvider", "TransactionReference" },
                unique: true,
                filter: "([BankingProvider] IS NOT NULL AND [TransactionReference] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_Payments_OrderId",
                table: "Payments",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceChange_RawItemId",
                table: "PriceChange",
                column: "RawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceChange_Status",
                table: "PriceChange",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PriceChange_SupplierId",
                table: "PriceChange",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "UQ_RawItem_Name",
                table: "RawItem",
                columns: new[] { "RawItemTypeId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__RawItemT__737584F60DE4760E",
                table: "RawItemType",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__Recipe__C99ED2314D8F85DF",
                table: "Recipe",
                column: "MenuId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecipeItem_RawItemId",
                table: "RecipeItem",
                column: "RawItemId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeItem_UnitConversionId",
                table: "RecipeItem",
                column: "UnitConversionId");

            migrationBuilder.CreateIndex(
                name: "UQ_RecipeItem",
                table: "RecipeItem",
                columns: new[] { "RecipeId", "RawItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_Payment",
                table: "Refunds",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDelivery_SupplierId",
                table: "SupplierDelivery",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryItem_Expiry",
                table: "SupplierDeliveryItem",
                column: "ExpiryDate");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryItem_RawItem_Expiry",
                table: "SupplierDeliveryItem",
                columns: new[] { "RawItemId", "ExpiryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDeliveryItem_SupplierDeliveryId",
                table: "SupplierDeliveryItem",
                column: "SupplierDeliveryId");

            migrationBuilder.CreateIndex(
                name: "UQ_Conversion",
                table: "UnitConversion",
                columns: new[] { "RawItemId", "FromUnit", "ToUnit" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Inventory");

            migrationBuilder.DropTable(
                name: "InventoryTransactions");

            migrationBuilder.DropTable(
                name: "OrderIngredientReservations");

            migrationBuilder.DropTable(
                name: "PriceChange");

            migrationBuilder.DropTable(
                name: "RecipeItem");

            migrationBuilder.DropTable(
                name: "Refunds");

            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "SupplierDeliveryItem");

            migrationBuilder.DropTable(
                name: "UnitConversion");

            migrationBuilder.DropTable(
                name: "Recipe");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "SupplierDelivery");

            migrationBuilder.DropTable(
                name: "RawItem");

            migrationBuilder.DropTable(
                name: "Menu");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "Supplier");

            migrationBuilder.DropTable(
                name: "RawItemType");

            migrationBuilder.DropTable(
                name: "CafeTable");
        }
    }
}
