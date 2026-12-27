using System;
using System.Collections.Generic;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Models.Customer;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Data.Business;

public partial class CoffeeShopBusinessDbContext : DbContext
{
    public CoffeeShopBusinessDbContext(DbContextOptions<CoffeeShopBusinessDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<CafeTable> CafeTables { get; set; }

    public virtual DbSet<Inventory> Inventories { get; set; }

    public virtual DbSet<InventoryTransaction> InventoryTransactions { get; set; }

    public virtual DbSet<Menu> Menus { get; set; }

    public virtual DbSet<Order> Orders { get; set; }
    public virtual DbSet<CustomerLoyaltyTransaction>
    CustomerLoyaltyTransactions
    { get; set; } = null!;

    public virtual DbSet<CustomerLoyaltyBalance>
        CustomerLoyaltyBalances
    { get; set; } = null!;

    public virtual DbSet<OrderIngredientReservation> OrderIngredientReservations { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<PriceChange> PriceChanges { get; set; }

    public virtual DbSet<RawItem> RawItems { get; set; }

    public virtual DbSet<RawItemType> RawItemTypes { get; set; }

    public virtual DbSet<Recipe> Recipes { get; set; }

    public virtual DbSet<RecipeItem> RecipeItems { get; set; }

    public virtual DbSet<Refund> Refunds { get; set; }

    public virtual DbSet<Supplier> Suppliers { get; set; }

    public virtual DbSet<SupplierDelivery> SupplierDeliveries { get; set; }

    public virtual DbSet<SupplierDeliveryItem> SupplierDeliveryItems { get; set; }

    public virtual DbSet<UnitConversion> UnitConversions { get; set; }
    public virtual DbSet<MenuCategory> MenuCategories { get; set; }

    public virtual DbSet<ProductionRecipe>
    ProductionRecipes
    { get; set; }

    public virtual DbSet<ProductionRecipeItem>
        ProductionRecipeItems
    { get; set; }
    public virtual DbSet<ProductionBatch>
    ProductionBatches
    { get; set; }

    public virtual DbSet<ProductionBatchItem>
        ProductionBatchItems
    { get; set; }

    public virtual DbSet<FinishedProductBatch>
        FinishedProductBatches
    { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CafeTable>(entity =>
        {

            entity.HasKey(e => e.CafeTableId).HasName("PK__CafeTabl__4BDCF7018BC1220A");

            entity.ToTable("CafeTable");

            entity.HasIndex(e => e.Qrtoken, "UQ__CafeTabl__7CC967E51072A645").IsUnique();

            entity.HasIndex(e => e.TableNumber, "UQ__CafeTabl__E8E0DB521C7ACBDE").IsUnique();

            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Qrtoken)
                .HasMaxLength(100)
                .HasColumnName("QRToken");
            entity.Property(e => e.TableNumber).HasMaxLength(20);
        });

        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.HasKey(e => e.InventoryId).HasName("PK__Inventor__F5FDE6B3F110AD62");

            entity.ToTable("Inventory");

            entity.HasIndex(e => e.RawItemId, "UQ__Inventor__1D8ED89F6FFFB17C").IsUnique();

            entity.Property(e => e.QuantityOnHand).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.RawItem).WithOne(p => p.Inventory)
                .HasForeignKey<Inventory>(d => d.RawItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Inventory_RawItem");
        });

        modelBuilder.Entity<InventoryTransaction>(entity =>
        {
            entity.HasKey(e => e.InventoryTransactionId).HasName("PK__Inventor__0863F808EE15389F");

            entity.ToTable("InventoryTransaction");

            entity.HasIndex(e => new { e.RawItemId, e.CreatedAt }, "IX_InventoryTransaction_RawItem_Date");

            entity.Property(e => e.BatchQuantityAfter).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.BatchQuantityBefore).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.QuantityChange).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.TotalQuantityAfter).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.TotalQuantityBefore).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.TransactionType).HasMaxLength(30);
            entity.Property(e => e.UnitCost).HasColumnType("decimal(23,6)");

            entity.HasOne(d => d.Order).WithMany(p => p.InventoryTransactions)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("FK_InventoryTransaction_Order");

            entity.HasOne(d => d.OrderItem).WithMany(p => p.InventoryTransactions)
                .HasForeignKey(d => d.OrderItemId)
                .HasConstraintName("FK_InventoryTransaction_OrderItem");

            entity.HasOne(d => d.RawItem).WithMany(p => p.InventoryTransactions)
                .HasForeignKey(d => d.RawItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InventoryTransaction_RawItem");

            entity.HasOne(d => d.Refund).WithMany(p => p.InventoryTransactions)
                .HasForeignKey(d => d.RefundId)
                .HasConstraintName("FK_InventoryTransaction_Refund");

            entity.HasOne(d => d.SupplierDeliveryItem).WithMany(p => p.InventoryTransactions)
                .HasForeignKey(d => d.SupplierDeliveryItemId)
                .HasConstraintName("FK_InventoryTransaction_Batch");
            // Production transaction references

            entity.HasOne(e => e.ProductionBatch)
                .WithMany()
                .HasForeignKey(e => e.ProductionBatchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_InventoryTransaction_ProductionBatch");

            entity.HasOne(e => e.FinishedProductBatch)
                .WithMany()
                .HasForeignKey(e => e.FinishedProductBatchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_InventoryTransaction_FinishedProductBatch");

            entity.HasIndex(e => e.ProductionBatchId)
                .HasDatabaseName(
                    "IX_InventoryTransaction_ProductionBatch");

            entity.HasIndex(e => e.FinishedProductBatchId)
                .HasDatabaseName(
                    "IX_InventoryTransaction_FinishedProductBatch");
        });

        modelBuilder.Entity<Menu>(entity =>
        {
            entity.HasKey(e => e.MenuId).HasName("PK__Menu__C99ED23062AD6B25");

            entity.ToTable("Menu", table =>
            {
                // Allowed menu types

                table.HasCheckConstraint(
                    "CK_Menu_MenuType",
                    """
        [MenuType] IN
        (
            'MadeToOrder',
            'FinishedProduct',
            'PurchasedProduct'
        )
        """
                );

                // Validate stock configuration

                table.HasCheckConstraint(
                    "CK_Menu_StockConfiguration",
                    """
        (
            [MenuType] = 'MadeToOrder'
            AND [LinkedRawItemId] IS NULL
            AND [QuantityPerSale] IS NULL
        )
        OR
        (
            [MenuType] IN
            (
                'FinishedProduct',
                'PurchasedProduct'
            )
            AND [LinkedRawItemId] IS NOT NULL
            AND [QuantityPerSale] IS NOT NULL
            AND [QuantityPerSale] > 0
        )
        """
                );
            });
            // ==========================================
// Menu type configuration
// ==========================================

entity.Property(e => e.MenuType)
    .HasMaxLength(30)
    .IsRequired()
    .HasDefaultValue(MenuTypes.MadeToOrder);

entity.Property(e => e.QuantityPerSale)
    .HasPrecision(18, 3);

// ==========================================
// Menu indexes
// ==========================================

entity.HasIndex(e => e.MenuType)
    .HasDatabaseName("IX_Menu_MenuType");

entity.HasIndex(e => e.LinkedRawItemId)
    .HasDatabaseName("IX_Menu_LinkedRawItemId");

// ==========================================
// Linked inventory item relationship
// ==========================================

entity.HasOne(e => e.LinkedRawItem)
    .WithMany(r => r.LinkedMenus)
    .HasForeignKey(e => e.LinkedRawItemId)
    .IsRequired(false)
    .OnDelete(DeleteBehavior.Restrict)
    .HasConstraintName("FK_Menu_LinkedRawItem");

            entity.HasIndex(e => e.Name, "UQ__Menu__737584F65CC0B7F0").IsUnique();

            entity.Property(e => e.IsAvailable).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.SellingPrice).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Description)
    .HasMaxLength(500);

            entity.HasOne(e => e.MenuCategory)
                .WithMany(c => c.Menus)
                .HasForeignKey(e => e.MenuCategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Menu_MenuCategory");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK__Orders__C3905BCF5296FC8D");

            entity.HasIndex(e => e.OrderedAt, "IX_Orders_OrderedAt");

            entity.Property(e => e.OrderSource)
                .HasMaxLength(20)
                .HasDefaultValue("Counter");
            entity.Property(e => e.OrderedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.CafeTable).WithMany(p => p.Orders)
                .HasForeignKey(d => d.CafeTableId)
                .HasConstraintName("FK_Orders_CafeTable");
        });

        // ============================================
        // Order Ingredient Reservation
        // ============================================

        modelBuilder.Entity<OrderIngredientReservation>(entity =>
        {
            entity.HasKey(e => e.ReservationId)
                .HasName("PK__OrderIng__B7EE5F24E5DC2968");

            entity.ToTable(
                "OrderIngredientReservation",
                table =>
                {
                    // Exactly one stock source is required

                    table.HasCheckConstraint(
                        "CK_Reservation_StockSource",
                        """
                (
                    [SupplierDeliveryItemId] IS NOT NULL
                    AND [FinishedProductBatchId] IS NULL
                )
                OR
                (
                    [SupplierDeliveryItemId] IS NULL
                    AND [FinishedProductBatchId] IS NOT NULL
                )
                """
                    );
                });

            // ==========================================
            // Supplier batch reservation lookup
            // ==========================================

            entity.HasIndex(
                e => new
                {
                    e.SupplierDeliveryItemId,
                    e.Status
                },
                "IX_Reservation_Batch_Status");

            // ==========================================
            // Finished product reservation lookup
            // ==========================================

            entity.HasIndex(
                e => new
                {
                    e.FinishedProductBatchId,
                    e.Status
                },
                "IX_Reservation_FinishedBatch_Status");

            // ==========================================
            // Reservation expiry lookup
            // ==========================================

            entity.HasIndex(
                e => new
                {
                    e.Status,
                    e.ExpiresAt
                },
                "IX_Reservation_Expiry");

            // ==========================================
            // Unique supplier stock reservation
            // ==========================================

            entity.HasIndex(
                e => new
                {
                    e.OrderItemId,
                    e.RawItemId,
                    e.SupplierDeliveryItemId
                },
                "UQ_OrderItem_RawItem_Batch")
                .IsUnique()
                .HasFilter(
                    "[SupplierDeliveryItemId] IS NOT NULL");

            // ==========================================
            // Unique finished product reservation
            // ==========================================

            entity.HasIndex(
                e => new
                {
                    e.OrderItemId,
                    e.RawItemId,
                    e.FinishedProductBatchId
                },
                "UQ_OrderItem_RawItem_FinishedBatch")
                .IsUnique()
                .HasFilter(
                    "[FinishedProductBatchId] IS NOT NULL");

            // ==========================================
            // Column configuration
            // ==========================================

            entity.Property(e => e.QuantityReserved)
                .HasColumnType("decimal(18, 3)");

            entity.Property(e => e.ReservedAt)
                .HasDefaultValueSql("(sysdatetime())");

            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Reserved");

            // ==========================================
            // Order Item relationship
            // ==========================================

            entity.HasOne(d => d.OrderItem)
                .WithMany(p => p.OrderIngredientReservations)
                .HasForeignKey(d => d.OrderItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_Reservation_OrderItem");

            // ==========================================
            // Raw Item relationship
            // ==========================================

            entity.HasOne(d => d.RawItem)
                .WithMany(p => p.OrderIngredientReservations)
                .HasForeignKey(d => d.RawItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName(
                    "FK_Reservation_RawItem");

            // ==========================================
            // Supplier stock relationship
            // ==========================================

            entity.HasOne(d => d.SupplierDeliveryItem)
                .WithMany(p => p.OrderIngredientReservations)
                .HasForeignKey(d => d.SupplierDeliveryItemId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_Reservation_DeliveryItem");

            // ==========================================
            // Finished product stock relationship
            // ==========================================

            entity.HasOne(d => d.FinishedProductBatch)
                .WithMany(p => p.OrderIngredientReservations)
                .HasForeignKey(d => d.FinishedProductBatchId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_Reservation_FinishedProductBatch");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.OrderItemId).HasName("PK__OrderIte__57ED0681CC4C3DB7");

            entity.Property(e => e.Subtotal)
                .HasComputedColumnSql("(CONVERT([decimal](18,2),[Quantity]*[UnitPrice]))", true)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Menu).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.MenuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItems_Menu");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItems_Order");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("PK__Payments__9B556A3805852558");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Method).HasMaxLength(30);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.Order).WithMany(p => p.Payments)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payments_Order");

            entity.Property(e => e.CashReceived)
                .HasColumnType("decimal(18, 2)");

            entity.Property(e => e.ChangeAmount)
                .HasColumnType("decimal(18, 2)");

            entity.Property(e => e.BankingProvider)
                .HasMaxLength(50);

            entity.Property(e => e.TransactionReference)
                .HasMaxLength(100);

            entity.HasIndex(e => e.OrderId,
                "UX_Payments_OrderId")
                .IsUnique();

            entity.HasIndex(e => new
            {
                e.BankingProvider,
                e.TransactionReference
            },
                "UX_Payments_BankingReference")
                .IsUnique()
                .HasFilter(
                    "[BankingProvider] IS NOT NULL AND " +
                    "[TransactionReference] IS NOT NULL");

        });

        modelBuilder.Entity<PriceChange>(entity =>
        {
            entity.HasKey(e => e.PriceChangeId).HasName("PK__PriceCha__C9C66DF97A2CC73C");

            entity.ToTable("PriceChange");

            entity.HasIndex(e => e.Status, "IX_PriceChange_Status");

            entity.Property(e => e.ChangePercent)
                .HasComputedColumnSql("(case when [OldUnitCost]=(0) then NULL else CONVERT([decimal](9,2),(([NewUnitCost]-[OldUnitCost])*(100.0))/nullif([OldUnitCost],(0))) end)", true)
                .HasColumnType("decimal(9, 2)");
            entity.Property(e => e.NewUnitCost).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.OldUnitCost).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.RecordedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.RawItem).WithMany(p => p.PriceChanges)
                .HasForeignKey(d => d.RawItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceChange_RawItem");

            entity.HasOne(d => d.Supplier).WithMany(p => p.PriceChanges)
                .HasForeignKey(d => d.SupplierId)
                .HasConstraintName("FK_PriceChange_Supplier");
        });

        modelBuilder.Entity<RawItem>(entity =>
        {
            entity.HasKey(e => e.RawItemId).HasName("PK__RawItem__1D8ED89EC36F466A");

            entity.ToTable("RawItem");

            entity.HasIndex(e => new { e.RawItemTypeId, e.Name }, "UQ_RawItem_Name").IsUnique();

            entity.Property(e => e.BaseUnit).HasMaxLength(30);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.ReorderLevel).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.UnitCost).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.IsFinishedProduct).HasDefaultValue(false);

            entity.HasOne(d => d.RawItemType).WithMany(p => p.RawItems)
                .HasForeignKey(d => d.RawItemTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RawItem_Type");
        });

        modelBuilder.Entity<RawItemType>(entity =>
        {
            entity.HasKey(e => e.RawItemTypeId).HasName("PK__RawItemT__66B425BD005EDBEC");

            entity.ToTable("RawItemType");

            entity.HasIndex(e => e.Name, "UQ__RawItemT__737584F60DE4760E").IsUnique();

            entity.Property(e => e.Description).HasMaxLength(300);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.HasKey(e => e.RecipeId).HasName("PK__Recipe__FDD988B05E5C6E26");

            entity.ToTable("Recipe");

            entity.HasIndex(e => e.MenuId, "UQ__Recipe__C99ED2314D8F85DF").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.YieldQuantity)
                .HasDefaultValue(1m)
                .HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.Menu).WithOne(p => p.Recipe)
                .HasForeignKey<Recipe>(d => d.MenuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Recipe_Menu");
        });

        modelBuilder.Entity<RecipeItem>(entity =>
        {
            entity.HasKey(e => e.RecipeItemId).HasName("PK__RecipeIt__5C2588ECA24CF35C");

            entity.ToTable("RecipeItem");

            entity.HasIndex(e => new { e.RecipeId, e.RawItemId }, "UQ_RecipeItem").IsUnique();

            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.RawItem).WithMany(p => p.RecipeItems)
                .HasForeignKey(d => d.RawItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RecipeItem_RawItem");

            entity.HasOne(d => d.Recipe).WithMany(p => p.RecipeItems)
                .HasForeignKey(d => d.RecipeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RecipeItem_Recipe");

            entity.HasOne(d => d.UnitConversion).WithMany(p => p.RecipeItems)
                .HasForeignKey(d => d.UnitConversionId)
                .HasConstraintName("FK_RecipeItem_Conversion");
        });

        modelBuilder.Entity<Refund>(entity =>
        {
            entity.HasKey(e => e.RefundId).HasName("PK__Refunds__725AB920134F23B2");

            entity.HasIndex(e => e.PaymentId, "IX_Refunds_Payment");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Reason).HasMaxLength(500);
            entity.Property(e => e.RequestedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.Payment).WithMany(p => p.Refunds)
                .HasForeignKey(d => d.PaymentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Refunds_Payment");
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(e => e.SupplierId).HasName("PK__Supplier__4BE666B447EB1506");

            entity.ToTable("Supplier");

            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(30);
        });

        modelBuilder.Entity<SupplierDelivery>(entity =>
        {
            entity.HasKey(e => e.SupplierDeliveryId).HasName("PK__Supplier__44CEA8F3370BD8E8");

            entity.ToTable("SupplierDelivery");

            entity.Property(e => e.DeliveredAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.DeliveredByName).HasMaxLength(150);
            entity.Property(e => e.Notes).HasMaxLength(500);

            entity.HasOne(d => d.Supplier).WithMany(p => p.SupplierDeliveries)
                .HasForeignKey(d => d.SupplierId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Delivery_Supplier");
        });

        modelBuilder.Entity<SupplierDeliveryItem>(entity =>
        {
            entity.HasKey(e => e.SupplierDeliveryItemId).HasName("PK__Supplier__AF2428D51A640097");

            entity.ToTable("SupplierDeliveryItem");

            entity.HasIndex(e => e.ExpiryDate, "IX_DeliveryItem_Expiry");

            entity.HasIndex(e => new { e.RawItemId, e.ExpiryDate }, "IX_DeliveryItem_RawItem_Expiry");

            entity.Property(e => e.BatchNumber).HasMaxLength(100);
            entity.Property(e => e.LineTotal)
                .HasComputedColumnSql("(CONVERT([decimal](18,2),[QuantityReceived]*[UnitCost]))", true)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.QuantityReceived).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.QuantityRemaining).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.UnitCost).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.RawItem).WithMany(p => p.SupplierDeliveryItems)
                .HasForeignKey(d => d.RawItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DeliveryItem_RawItem");

            entity.HasOne(d => d.SupplierDelivery).WithMany(p => p.SupplierDeliveryItems)
                .HasForeignKey(d => d.SupplierDeliveryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DeliveryItem_Delivery");
        });

        modelBuilder.Entity<UnitConversion>(entity =>
        {
            entity.HasKey(e => e.UnitConversionId).HasName("PK__UnitConv__5D64C5BFF383D0FB");

            entity.ToTable("UnitConversion");

            entity.HasIndex(e => new { e.RawItemId, e.FromUnit, e.ToUnit }, "UQ_Conversion").IsUnique();

            entity.Property(e => e.Factor).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.FromUnit).HasMaxLength(30);
            entity.Property(e => e.ToUnit).HasMaxLength(30);

            entity.HasOne(d => d.RawItem).WithMany(p => p.UnitConversions)
                .HasForeignKey(d => d.RawItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Conversion_RawItem");
        });
        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.ToTable("MenuCategory");

            entity.HasKey(e => e.MenuCategoryId);

            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(e => e.Name)
                .IsUnique();

            entity.Property(e => e.Description)
                .HasMaxLength(300);
        });
        modelBuilder.Entity<ProductionRecipe>(entity =>
        {
            entity.ToTable("ProductionRecipe", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductionRecipe_YieldQuantity",
                    "[YieldQuantity] > 0");
            });

            entity.HasKey(e => e.ProductionRecipeId);

            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(e => e.Description)
                .HasMaxLength(500);

            entity.Property(e => e.YieldQuantity)
                .HasColumnType("decimal(18,3)");

            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);

            entity.HasIndex(e => e.Name)
                .IsUnique();

            entity.HasIndex(e => e.OutputRawItemId);

            entity.HasOne(e => e.OutputRawItem)
                .WithMany()
                .HasForeignKey(e => e.OutputRawItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionRecipe_OutputRawItem");
        });
        modelBuilder.Entity<ProductionRecipeItem>(entity =>
        {
            entity.ToTable("ProductionRecipeItem", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductionRecipeItem_Quantity",
                    "[Quantity] > 0");
            });

            entity.HasKey(e => e.ProductionRecipeItemId);

            entity.Property(e => e.Quantity)
                .HasColumnType("decimal(18,3)");

            // Prevent duplicate ingredients
            entity.HasIndex(e => new
            {
                e.ProductionRecipeId,
                e.RawItemId
            })
            .IsUnique();

            entity.HasOne(e => e.ProductionRecipe)
                .WithMany(e => e.ProductionRecipeItems)
                .HasForeignKey(e => e.ProductionRecipeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionRecipeItem_ProductionRecipe");

            entity.HasOne(e => e.RawItem)
                .WithMany()
                .HasForeignKey(e => e.RawItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionRecipeItem_RawItem");

            entity.HasOne(e => e.UnitConversion)
                .WithMany()
                .HasForeignKey(e => e.UnitConversionId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionRecipeItem_UnitConversion");
        });
        // ============================================
        // Production Batch
        // ============================================

        modelBuilder.Entity<ProductionBatch>(entity =>
        {
            entity.HasKey(e => e.ProductionBatchId);

            entity.ToTable("ProductionBatch", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductionBatch_BatchCount",
                    "[BatchCount] > 0");

                table.HasCheckConstraint(
                    "CK_ProductionBatch_YieldPerBatch",
                    "[YieldPerBatch] > 0");

                table.HasCheckConstraint(
                    "CK_ProductionBatch_ExpectedQuantity",
                    "[ExpectedQuantity] > 0 AND " +
                    "[ExpectedQuantity] = [BatchCount] * [YieldPerBatch]");

                table.HasCheckConstraint(
                    "CK_ProductionBatch_ActualQuantity",
                    "[ActualQuantity] > 0");

                table.HasCheckConstraint(
                    "CK_ProductionBatch_Cost",
                    "[EstimatedTotalCost] >= 0 AND " +
                    "[ActualTotalCost] >= 0 AND " +
                    "[UnitCost] >= 0");

                table.HasCheckConstraint(
                    "CK_ProductionBatch_Status",
                    "[Status] IN ('Completed', 'Reversed')");

                table.HasCheckConstraint(
                    "CK_ProductionBatch_ClientRequestId",
                    "[ClientRequestId] <> " +
                    "'00000000-0000-0000-0000-000000000000'");
            });

            // Unique batch number
            entity.HasIndex(e => e.BatchNumber)
                .IsUnique();

            // Prevent duplicate submissions
            entity.HasIndex(e => e.ClientRequestId)
                .IsUnique();

            entity.HasIndex(e => new
            {
                e.OutputRawItemId,
                e.ProducedAt
            })
            .HasDatabaseName(
                "IX_ProductionBatch_Output_Date");

            entity.Property(e => e.BatchNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.YieldPerBatch)
                .HasPrecision(18, 3);

            entity.Property(e => e.ExpectedQuantity)
                .HasPrecision(18, 3);

            entity.Property(e => e.ActualQuantity)
                .HasPrecision(18, 3);

            entity.Property(e => e.EstimatedTotalCost)
                .HasPrecision(23, 5);

            entity.Property(e => e.ActualTotalCost)
                .HasPrecision(23, 5);

            entity.Property(e => e.UnitCost)
                .HasPrecision(23, 6);

            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("Completed")
                .IsRequired();

            entity.Property(e => e.Notes)
                .HasMaxLength(500);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("SYSDATETIME()");

            entity.HasOne(e => e.ProductionRecipe)
                .WithMany()
                .HasForeignKey(e => e.ProductionRecipeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionBatch_ProductionRecipe");

            entity.HasOne(e => e.OutputRawItem)
                .WithMany()
                .HasForeignKey(e => e.OutputRawItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionBatch_OutputRawItem");
        });
        // ============================================
        // Production Batch Ingredients
        // ============================================

        modelBuilder.Entity<ProductionBatchItem>(entity =>
        {
            entity.HasKey(e => e.ProductionBatchItemId);

            entity.ToTable("ProductionBatchItem", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductionBatchItem_QuantityUsed",
                    "[QuantityUsed] > 0");

                table.HasCheckConstraint(
                    "CK_ProductionBatchItem_UnitCost",
                    "[UnitCost] >= 0");

                table.HasCheckConstraint(
                    "CK_ProductionBatchItem_TotalCost",
                    "[TotalCost] >= 0");
            });

            entity.Property(e => e.QuantityUsed)
                .HasPrecision(18, 3);

            entity.Property(e => e.UnitCost)
                .HasPrecision(18, 2);

            entity.Property(e => e.TotalCost)
                .HasPrecision(23, 5);

            entity.HasIndex(e => new
            {
                e.ProductionBatchId,
                e.SupplierDeliveryItemId
            })
            .IsUnique()
            .HasDatabaseName(
                "UX_ProductionBatchItem_SourceBatch");

            entity.HasIndex(e => e.RawItemId);

            entity.HasOne(e => e.ProductionBatch)
                .WithMany(p => p.ProductionBatchItems)
                .HasForeignKey(e => e.ProductionBatchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionBatchItem_ProductionBatch");

            entity.HasOne(e => e.RawItem)
                .WithMany()
                .HasForeignKey(e => e.RawItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionBatchItem_RawItem");

            entity.HasOne(e => e.SupplierDeliveryItem)
                .WithMany()
                .HasForeignKey(e => e.SupplierDeliveryItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_ProductionBatchItem_SupplierDeliveryItem");
        });
        // ============================================
        // Finished Product Batch
        // ============================================

        modelBuilder.Entity<FinishedProductBatch>(entity =>
        {
            entity.HasKey(e => e.FinishedProductBatchId);

            entity.ToTable("FinishedProductBatch", table =>
            {
                table.HasCheckConstraint(
                    "CK_FinishedProductBatch_QuantityProduced",
                    "[QuantityProduced] > 0");

                table.HasCheckConstraint(
                    "CK_FinishedProductBatch_QuantityRemaining",
                    "[QuantityRemaining] >= 0 AND " +
                    "[QuantityRemaining] <= [QuantityProduced]");

                table.HasCheckConstraint(
                    "CK_FinishedProductBatch_UnitCost",
                    "[UnitCost] >= 0");
            });

            entity.Property(e => e.QuantityProduced)
                .HasPrecision(18, 3);

            entity.Property(e => e.QuantityRemaining)
                .HasPrecision(18, 3);

            entity.Property(e => e.UnitCost)
                .HasPrecision(23, 6);

            entity.Property(e => e.ExpiryDate)
                .HasColumnType("date");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("SYSDATETIME()");

            // One production batch creates one output batch
            entity.HasIndex(e => e.ProductionBatchId)
                .IsUnique();

            // FEFO stock lookup
            entity.HasIndex(e => new
            {
                e.RawItemId,
                e.ExpiryDate,
                e.FinishedProductBatchId
            })
            .HasDatabaseName(
                "IX_FinishedProductBatch_FEFO");

            entity.HasOne(e => e.ProductionBatch)
                .WithOne(p => p.FinishedProductBatch)
                .HasForeignKey<FinishedProductBatch>(
                    e => e.ProductionBatchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_FinishedProductBatch_ProductionBatch");

            entity.HasOne(e => e.RawItem)
                .WithMany()
                .HasForeignKey(e => e.RawItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_FinishedProductBatch_RawItem");
        });
        // =====================================
        // CUSTOMER LOYALTY TRANSACTION
        // =====================================

        modelBuilder.Entity<CustomerLoyaltyTransaction>(
            entity =>
            {
                entity.ToTable("CustomerLoyaltyTransaction");

                entity.HasKey(e => e.LoyaltyTransactionId);

                entity.Property(e => e.TransactionType)
            .HasMaxLength(30)
            .IsRequired();

                entity.Property(e => e.Notes)
            .HasMaxLength(500);

                entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("SYSDATETIME()");

                entity.HasIndex(e => e.UserId);
            });

        // =====================================
        // CUSTOMER LOYALTY BALANCE VIEW
        // =====================================

        modelBuilder.Entity<CustomerLoyaltyBalance>(
            entity =>
            {
                entity.HasNoKey();

                entity.ToView("CustomerLoyaltyBalance");
            });
        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
