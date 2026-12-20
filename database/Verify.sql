-- Read only. Select the business database in SSMS.
SELECT DB_NAME() AS CurrentDatabase;
SELECT MigrationId FROM dbo.__EFMigrationsHistory_Business ORDER BY MigrationId;
SELECT RoleName, IsActive FROM dbo.Roles;
SELECT name, is_disabled, is_not_trusted FROM sys.check_constraints
WHERE parent_object_id IN (OBJECT_ID('dbo.InventoryTransaction'),OBJECT_ID('dbo.OrderIngredientReservation'),
OBJECT_ID('dbo.MenuOption'),OBJECT_ID('dbo.MenuOptionPart'));
SELECT name, precision, scale FROM sys.columns WHERE object_id=OBJECT_ID('dbo.InventoryTransaction') AND name='UnitCost';
SELECT COUNT(*) AS InvalidSources FROM dbo.OrderIngredientReservation
WHERE (SupplierDeliveryItemId IS NULL AND FinishedProductBatchId IS NULL)
OR (SupplierDeliveryItemId IS NOT NULL AND FinishedProductBatchId IS NOT NULL);
SELECT (SELECT COUNT(*) FROM dbo.Menu) AS Menus, (SELECT COUNT(*) FROM dbo.MenuPhoto) AS Photos,
       (SELECT COUNT(*) FROM dbo.MenuOption WHERE Enabled=1) AS ActiveOptions,
       (SELECT COUNT(*) FROM dbo.Orders) AS Orders;
