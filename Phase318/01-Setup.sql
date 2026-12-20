-- Run in SSMS on the business database. Read only.
SELECT DB_NAME() AS CurrentDatabase, MigrationId FROM dbo.__EFMigrationsHistory_Business
WHERE MigrationId IN ('20261221010000_PreserveInventoryUnitCost','20261221020000_AddMenuPhotos','20261221030000_AddMenuChoices');
SELECT m.MenuId,m.Name,m.IsAvailable,m.SellingPrice,o.Name AS Choice,o.IsSize,o.Price,
       r.Name AS Ingredient,p.Amount,p.BaseUnit,
       CASE WHEN o.MenuOptionId IS NULL THEN 'No active choice'
            WHEN p.RawItemId IS NULL OR r.IsActive=0 OR r.IsFinishedProduct=1 OR r.BaseUnit<>p.BaseUnit
              OR (p.BaseUnit='pcs' AND p.Amount%1<>0) THEN 'Review'
            ELSE 'Part OK' END AS PartCheck
FROM dbo.Menu m LEFT JOIN dbo.MenuOption o ON o.MenuId=m.MenuId AND o.Enabled=1
LEFT JOIN dbo.MenuOptionPart p ON p.MenuOptionId=o.MenuOptionId
LEFT JOIN dbo.RawItem r ON r.RawItemId=p.RawItemId
WHERE m.MenuId=1 OR o.MenuOptionId IS NOT NULL ORDER BY m.MenuId,o.MenuOptionId,p.RawItemId;
SELECT TOP (15) o.OrderId,o.OrderedAt,o.Status,o.TotalAmount,i.MenuId,i.OptionSummary,i.Quantity,i.UnitPrice
FROM dbo.Orders o JOIN dbo.OrderItems i ON o.OrderId=i.OrderId
WHERE i.OptionSummary IS NOT NULL ORDER BY o.OrderId DESC,i.OrderItemId;
