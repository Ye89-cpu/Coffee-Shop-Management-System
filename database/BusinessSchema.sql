SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
GO
CREATE TABLE [CafeTable] (
    [CafeTableId] int NOT NULL IDENTITY,
    [TableNumber] nvarchar(20) NOT NULL,
    [QRToken] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK__CafeTabl__4BDCF7018BC1220A] PRIMARY KEY ([CafeTableId])
);
GO


CREATE TABLE [Menu] (
    [MenuId] int NOT NULL IDENTITY,
    [Name] nvarchar(150) NOT NULL,
    [SellingPrice] decimal(18,2) NOT NULL,
    [IsAvailable] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK__Menu__C99ED23062AD6B25] PRIMARY KEY ([MenuId])
);
GO


CREATE TABLE [RawItemType] (
    [RawItemTypeId] int NOT NULL IDENTITY,
    [CreatedByUserId] int NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(300) NULL,
    CONSTRAINT [PK__RawItemT__66B425BD005EDBEC] PRIMARY KEY ([RawItemTypeId])
);
GO


CREATE TABLE [Supplier] (
    [SupplierId] int NOT NULL IDENTITY,
    [Name] nvarchar(150) NOT NULL,
    [Phone] nvarchar(30) NULL,
    [Address] nvarchar(300) NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK__Supplier__4BE666B447EB1506] PRIMARY KEY ([SupplierId])
);
GO


CREATE TABLE [Orders] (
    [OrderId] int NOT NULL IDENTITY,
    [ClientRequestId] uniqueidentifier NULL,
    [CreatedByUserId] int NULL,
    [CafeTableId] int NULL,
    [OrderedAt] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    [Status] nvarchar(30) NOT NULL DEFAULT N'Pending',
    [TotalAmount] decimal(18,2) NOT NULL,
    [OrderSource] nvarchar(20) NOT NULL DEFAULT N'Counter',
    CONSTRAINT [PK__Orders__C3905BCF5296FC8D] PRIMARY KEY ([OrderId]),
    CONSTRAINT [FK_Orders_CafeTable] FOREIGN KEY ([CafeTableId]) REFERENCES [CafeTable] ([CafeTableId])
);
GO


CREATE TABLE [Recipe] (
    [RecipeId] int NOT NULL IDENTITY,
    [MenuId] int NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [YieldQuantity] decimal(18,3) NOT NULL DEFAULT 1.0,
    CONSTRAINT [PK__Recipe__FDD988B05E5C6E26] PRIMARY KEY ([RecipeId]),
    CONSTRAINT [FK_Recipe_Menu] FOREIGN KEY ([MenuId]) REFERENCES [Menu] ([MenuId])
);
GO


CREATE TABLE [RawItem] (
    [RawItemId] int NOT NULL IDENTITY,
    [RawItemTypeId] int NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [BaseUnit] nvarchar(30) NOT NULL,
    [UnitCost] decimal(18,2) NOT NULL,
    [ReorderLevel] decimal(18,3) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK__RawItem__1D8ED89EC36F466A] PRIMARY KEY ([RawItemId]),
    CONSTRAINT [FK_RawItem_Type] FOREIGN KEY ([RawItemTypeId]) REFERENCES [RawItemType] ([RawItemTypeId])
);
GO


CREATE TABLE [SupplierDelivery] (
    [SupplierDeliveryId] int NOT NULL IDENTITY,
    [SupplierId] int NOT NULL,
    [RecordedByUserId] int NOT NULL,
    [DeliveredByName] nvarchar(150) NOT NULL,
    [DeliveredAt] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    [Notes] nvarchar(500) NULL,
    CONSTRAINT [PK__Supplier__44CEA8F3370BD8E8] PRIMARY KEY ([SupplierDeliveryId]),
    CONSTRAINT [FK_Delivery_Supplier] FOREIGN KEY ([SupplierId]) REFERENCES [Supplier] ([SupplierId])
);
GO


CREATE TABLE [OrderItems] (
    [OrderItemId] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [MenuId] int NOT NULL,
    [Quantity] int NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [Subtotal] AS (CONVERT([decimal](18,2),[Quantity]*[UnitPrice])) PERSISTED,
    CONSTRAINT [PK__OrderIte__57ED0681CC4C3DB7] PRIMARY KEY ([OrderItemId]),
    CONSTRAINT [FK_OrderItems_Menu] FOREIGN KEY ([MenuId]) REFERENCES [Menu] ([MenuId]),
    CONSTRAINT [FK_OrderItems_Order] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId])
);
GO


CREATE TABLE [Payments] (
    [PaymentId] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Method] nvarchar(30) NOT NULL,
    [Status] nvarchar(30) NOT NULL DEFAULT N'Pending',
    [PaidAt] datetime2 NULL,
    [CashReceived] decimal(18,2) NULL,
    [ChangeAmount] decimal(18,2) NULL,
    [BankingProvider] nvarchar(50) NULL,
    [TransactionReference] nvarchar(100) NULL,
    [ReceivedByUserId] int NULL,
    CONSTRAINT [PK__Payments__9B556A3805852558] PRIMARY KEY ([PaymentId]),
    CONSTRAINT [FK_Payments_Order] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId])
);
GO


CREATE TABLE [Inventory] (
    [InventoryId] int NOT NULL IDENTITY,
    [RawItemId] int NOT NULL,
    [QuantityOnHand] decimal(18,3) NOT NULL,
    [UpdatedAt] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    CONSTRAINT [PK__Inventor__F5FDE6B3F110AD62] PRIMARY KEY ([InventoryId]),
    CONSTRAINT [FK_Inventory_RawItem] FOREIGN KEY ([RawItemId]) REFERENCES [RawItem] ([RawItemId])
);
GO


CREATE TABLE [PriceChange] (
    [PriceChangeId] int NOT NULL IDENTITY,
    [RawItemId] int NOT NULL,
    [SupplierId] int NULL,
    [ReviewedByUserId] int NULL,
    [OldUnitCost] decimal(18,2) NOT NULL,
    [NewUnitCost] decimal(18,2) NOT NULL,
    [ChangePercent] AS (case when [OldUnitCost]=(0) then NULL else CONVERT([decimal](9,2),(([NewUnitCost]-[OldUnitCost])*(100.0))/nullif([OldUnitCost],(0))) end) PERSISTED,
    [Status] nvarchar(20) NOT NULL DEFAULT N'Pending',
    [RecordedAt] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    CONSTRAINT [PK__PriceCha__C9C66DF97A2CC73C] PRIMARY KEY ([PriceChangeId]),
    CONSTRAINT [FK_PriceChange_RawItem] FOREIGN KEY ([RawItemId]) REFERENCES [RawItem] ([RawItemId]),
    CONSTRAINT [FK_PriceChange_Supplier] FOREIGN KEY ([SupplierId]) REFERENCES [Supplier] ([SupplierId])
);
GO


CREATE TABLE [UnitConversion] (
    [UnitConversionId] int NOT NULL IDENTITY,
    [RawItemId] int NOT NULL,
    [FromUnit] nvarchar(30) NOT NULL,
    [ToUnit] nvarchar(30) NOT NULL,
    [Factor] decimal(18,6) NOT NULL,
    CONSTRAINT [PK__UnitConv__5D64C5BFF383D0FB] PRIMARY KEY ([UnitConversionId]),
    CONSTRAINT [FK_Conversion_RawItem] FOREIGN KEY ([RawItemId]) REFERENCES [RawItem] ([RawItemId])
);
GO


CREATE TABLE [SupplierDeliveryItem] (
    [SupplierDeliveryItemId] int NOT NULL IDENTITY,
    [SupplierDeliveryId] int NOT NULL,
    [RawItemId] int NOT NULL,
    [BatchNumber] nvarchar(100) NULL,
    [QuantityReceived] decimal(18,3) NOT NULL,
    [QuantityRemaining] decimal(18,3) NOT NULL,
    [UnitCost] decimal(18,2) NOT NULL,
    [ExpiryDate] date NULL,
    [LineTotal] AS (CONVERT([decimal](18,2),[QuantityReceived]*[UnitCost])) PERSISTED,
    CONSTRAINT [PK__Supplier__AF2428D51A640097] PRIMARY KEY ([SupplierDeliveryItemId]),
    CONSTRAINT [FK_DeliveryItem_Delivery] FOREIGN KEY ([SupplierDeliveryId]) REFERENCES [SupplierDelivery] ([SupplierDeliveryId]),
    CONSTRAINT [FK_DeliveryItem_RawItem] FOREIGN KEY ([RawItemId]) REFERENCES [RawItem] ([RawItemId])
);
GO


CREATE TABLE [Refunds] (
    [RefundId] int NOT NULL IDENTITY,
    [PaymentId] int NOT NULL,
    [ProcessedByUserId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Reason] nvarchar(500) NOT NULL,
    [Status] nvarchar(20) NOT NULL DEFAULT N'Pending',
    [RequestedAt] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    [RefundedAt] datetime2 NULL,
    [RequestedByUserId] int NULL,
    [ReviewedByUserId] int NULL,
    [ReviewedAt] datetime2 NULL,
    [ReviewNote] nvarchar(500) NULL,
    [PayoutStartedByUserId] int NULL,
    [PayoutStartedAt] datetime2 NULL,
    [PayoutReference] nvarchar(100) NULL,
    [ClientRequestId] uniqueidentifier NULL,
    CONSTRAINT [PK__Refunds__725AB920134F23B2] PRIMARY KEY ([RefundId]),
    CONSTRAINT [FK_Refunds_Payment] FOREIGN KEY ([PaymentId]) REFERENCES [Payments] ([PaymentId])
);
GO


CREATE TABLE [RecipeItem] (
    [RecipeItemId] int NOT NULL IDENTITY,
    [RecipeId] int NOT NULL,
    [RawItemId] int NOT NULL,
    [UnitConversionId] int NULL,
    [Quantity] decimal(18,3) NOT NULL,
    CONSTRAINT [PK__RecipeIt__5C2588ECA24CF35C] PRIMARY KEY ([RecipeItemId]),
    CONSTRAINT [FK_RecipeItem_Conversion] FOREIGN KEY ([UnitConversionId]) REFERENCES [UnitConversion] ([UnitConversionId]),
    CONSTRAINT [FK_RecipeItem_RawItem] FOREIGN KEY ([RawItemId]) REFERENCES [RawItem] ([RawItemId]),
    CONSTRAINT [FK_RecipeItem_Recipe] FOREIGN KEY ([RecipeId]) REFERENCES [Recipe] ([RecipeId])
);
GO


CREATE TABLE [OrderIngredientReservation] (
    [ReservationId] int NOT NULL IDENTITY,
    [OrderItemId] int NOT NULL,
    [RawItemId] int NOT NULL,
    [SupplierDeliveryItemId] int NOT NULL,
    [QuantityReserved] decimal(18,3) NOT NULL,
    [Status] nvarchar(20) NOT NULL DEFAULT N'Reserved',
    [ReservedAt] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    [ExpiresAt] datetime2 NULL,
    [ConsumedAt] datetime2 NULL,
    [ReleasedAt] datetime2 NULL,
    CONSTRAINT [PK__OrderIng__B7EE5F24E5DC2968] PRIMARY KEY ([ReservationId]),
    CONSTRAINT [FK_Reservation_DeliveryItem] FOREIGN KEY ([SupplierDeliveryItemId]) REFERENCES [SupplierDeliveryItem] ([SupplierDeliveryItemId]),
    CONSTRAINT [FK_Reservation_OrderItem] FOREIGN KEY ([OrderItemId]) REFERENCES [OrderItems] ([OrderItemId]),
    CONSTRAINT [FK_Reservation_RawItem] FOREIGN KEY ([RawItemId]) REFERENCES [RawItem] ([RawItemId])
);
GO


CREATE TABLE [InventoryTransaction] (
    [InventoryTransactionId] int NOT NULL IDENTITY,
    [RawItemId] int NOT NULL,
    [SupplierDeliveryItemId] int NULL,
    [OrderId] int NULL,
    [OrderItemId] int NULL,
    [RefundId] int NULL,
    [UserId] int NULL,
    [TransactionType] nvarchar(30) NOT NULL,
    [QuantityChange] decimal(18,3) NOT NULL,
    [TotalQuantityBefore] decimal(18,3) NOT NULL,
    [TotalQuantityAfter] decimal(18,3) NOT NULL,
    [BatchQuantityBefore] decimal(18,3) NULL,
    [BatchQuantityAfter] decimal(18,3) NULL,
    [UnitCost] decimal(18,2) NULL,
    [Notes] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    [SourceConsumptionId] int NULL,
    CONSTRAINT [PK__Inventor__0863F808EE15389F] PRIMARY KEY ([InventoryTransactionId]),
    CONSTRAINT [FK_InventoryTransaction_Batch] FOREIGN KEY ([SupplierDeliveryItemId]) REFERENCES [SupplierDeliveryItem] ([SupplierDeliveryItemId]),
    CONSTRAINT [FK_InventoryTransaction_Order] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId]),
    CONSTRAINT [FK_InventoryTransaction_OrderItem] FOREIGN KEY ([OrderItemId]) REFERENCES [OrderItems] ([OrderItemId]),
    CONSTRAINT [FK_InventoryTransaction_RawItem] FOREIGN KEY ([RawItemId]) REFERENCES [RawItem] ([RawItemId]),
    CONSTRAINT [FK_InventoryTransaction_Refund] FOREIGN KEY ([RefundId]) REFERENCES [Refunds] ([RefundId])
);
GO


CREATE UNIQUE INDEX [UQ__CafeTabl__7CC967E51072A645] ON [CafeTable] ([QRToken]);
GO


CREATE UNIQUE INDEX [UQ__CafeTabl__E8E0DB521C7ACBDE] ON [CafeTable] ([TableNumber]);
GO


CREATE UNIQUE INDEX [UQ__Inventor__1D8ED89F6FFFB17C] ON [Inventory] ([RawItemId]);
GO


CREATE INDEX [IX_InventoryTransaction_OrderId] ON [InventoryTransaction] ([OrderId]);
GO


CREATE INDEX [IX_InventoryTransaction_OrderItemId] ON [InventoryTransaction] ([OrderItemId]);
GO


CREATE INDEX [IX_InventoryTransaction_RawItem_Date] ON [InventoryTransaction] ([RawItemId], [CreatedAt]);
GO


CREATE INDEX [IX_InventoryTransaction_RefundId] ON [InventoryTransaction] ([RefundId]);
GO


CREATE INDEX [IX_InventoryTransaction_SupplierDeliveryItemId] ON [InventoryTransaction] ([SupplierDeliveryItemId]);
GO


CREATE UNIQUE INDEX [UQ__Menu__737584F65CC0B7F0] ON [Menu] ([Name]);
GO


CREATE INDEX [IX_OrderIngredientReservation_RawItemId] ON [OrderIngredientReservation] ([RawItemId]);
GO


CREATE INDEX [IX_Reservation_Batch_Status] ON [OrderIngredientReservation] ([SupplierDeliveryItemId], [Status]);
GO


CREATE INDEX [IX_Reservation_Expiry] ON [OrderIngredientReservation] ([Status], [ExpiresAt]);
GO


CREATE UNIQUE INDEX [UQ_OrderItem_RawItem_Batch] ON [OrderIngredientReservation] ([OrderItemId], [RawItemId], [SupplierDeliveryItemId]);
GO


CREATE INDEX [IX_OrderItems_MenuId] ON [OrderItems] ([MenuId]);
GO


CREATE INDEX [IX_OrderItems_OrderId] ON [OrderItems] ([OrderId]);
GO


CREATE INDEX [IX_Orders_CafeTableId] ON [Orders] ([CafeTableId]);
GO


CREATE INDEX [IX_Orders_OrderedAt] ON [Orders] ([OrderedAt]);
GO


CREATE UNIQUE INDEX [UX_Payments_BankingReference] ON [Payments] ([BankingProvider], [TransactionReference]) WHERE [BankingProvider] IS NOT NULL AND [TransactionReference] IS NOT NULL;
GO


CREATE UNIQUE INDEX [UX_Payments_OrderId] ON [Payments] ([OrderId]);
GO


CREATE INDEX [IX_PriceChange_RawItemId] ON [PriceChange] ([RawItemId]);
GO


CREATE INDEX [IX_PriceChange_Status] ON [PriceChange] ([Status]);
GO


CREATE INDEX [IX_PriceChange_SupplierId] ON [PriceChange] ([SupplierId]);
GO


CREATE UNIQUE INDEX [UQ_RawItem_Name] ON [RawItem] ([RawItemTypeId], [Name]);
GO


CREATE UNIQUE INDEX [UQ__RawItemT__737584F60DE4760E] ON [RawItemType] ([Name]);
GO


CREATE UNIQUE INDEX [UQ__Recipe__C99ED2314D8F85DF] ON [Recipe] ([MenuId]);
GO


CREATE INDEX [IX_RecipeItem_RawItemId] ON [RecipeItem] ([RawItemId]);
GO


CREATE INDEX [IX_RecipeItem_UnitConversionId] ON [RecipeItem] ([UnitConversionId]);
GO


CREATE UNIQUE INDEX [UQ_RecipeItem] ON [RecipeItem] ([RecipeId], [RawItemId]);
GO


CREATE INDEX [IX_Refunds_Payment] ON [Refunds] ([PaymentId]);
GO


CREATE INDEX [IX_SupplierDelivery_SupplierId] ON [SupplierDelivery] ([SupplierId]);
GO


CREATE INDEX [IX_DeliveryItem_Expiry] ON [SupplierDeliveryItem] ([ExpiryDate]);
GO


CREATE INDEX [IX_DeliveryItem_RawItem_Expiry] ON [SupplierDeliveryItem] ([RawItemId], [ExpiryDate]);
GO


CREATE INDEX [IX_SupplierDeliveryItem_SupplierDeliveryId] ON [SupplierDeliveryItem] ([SupplierDeliveryId]);
GO


CREATE UNIQUE INDEX [UQ_Conversion] ON [UnitConversion] ([RawItemId], [FromUnit], [ToUnit]);
GO




-- Fresh databases only. The precision migration expects the trusted cost check.
ALTER TABLE dbo.InventoryTransaction WITH CHECK ADD CONSTRAINT CK_InventoryTransaction_Cost
CHECK (UnitCost IS NULL OR UnitCost >= 0);
ALTER TABLE dbo.InventoryTransaction WITH CHECK ADD CONSTRAINT CK_InventoryTransaction_Quantity
CHECK (QuantityChange <> 0 AND TotalQuantityBefore >= 0 AND TotalQuantityAfter >= 0
    AND TotalQuantityAfter = TotalQuantityBefore + QuantityChange);
ALTER TABLE dbo.InventoryTransaction WITH CHECK ADD CONSTRAINT CK_InventoryTransaction_Batch
CHECK ((BatchQuantityBefore IS NULL AND BatchQuantityAfter IS NULL) OR
    (BatchQuantityBefore IS NOT NULL AND BatchQuantityAfter IS NOT NULL
    AND BatchQuantityBefore >= 0 AND BatchQuantityAfter >= 0
    AND BatchQuantityAfter = BatchQuantityBefore + QuantityChange));
ALTER TABLE dbo.OrderIngredientReservation WITH CHECK ADD CONSTRAINT CK_Reservation_Quantity
CHECK (QuantityReserved > 0);
ALTER TABLE dbo.OrderIngredientReservation WITH CHECK ADD CONSTRAINT CK_Reservation_Status
CHECK (Status IN ('Reserved','Consumed','Released','Expired'));
ALTER TABLE dbo.Menu WITH CHECK ADD CONSTRAINT CK_Menu_Price CHECK (SellingPrice >= 0);
CREATE UNIQUE INDEX UX_Orders_ClientRequestId ON dbo.Orders(ClientRequestId) WHERE ClientRequestId IS NOT NULL;
GO
