-- Set the actual test order ID. Run once per stage on a stable order.
-- No DML. Latte mode assumes ONLY 2 Large + Extra Milk and the sample recipe.
DECLARE @OrderId int = NULL;
DECLARE @LatteTest bit = 1; -- 0 for general checks on a different unrefunded QR order
IF @OrderId IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.Orders WHERE OrderId=@OrderId)
    THROW 51100, 'Set @OrderId to an existing test order ID first.', 1;
DECLARE @State nvarchar(50), @Total decimal(18,2);
SELECT @State=Status,@Total=TotalAmount FROM dbo.Orders WHERE OrderId=@OrderId;
SELECT @OrderId AS OrderId,@State AS OrderStatus,@Total AS TotalMMK,DB_NAME() AS BusinessDatabase;
SELECT OrderItemId,MenuId,OptionSummary,UnitPrice,Quantity,Subtotal
FROM dbo.OrderItems WHERE OrderId=@OrderId;
SELECT i.OrderItemId,r.Name,r.BaseUnit,s.SupplierDeliveryItemId,s.FinishedProductBatchId,
       s.QuantityReserved,s.Status,s.ExpiresAt,s.ConsumedAt,s.ReleasedAt
FROM dbo.OrderItems i JOIN dbo.OrderIngredientReservation s ON s.OrderItemId=i.OrderItemId
JOIN dbo.RawItem r ON r.RawItemId=s.RawItemId WHERE i.OrderId=@OrderId;
SELECT t.OrderItemId,t.RawItemId,t.SupplierDeliveryItemId,t.FinishedProductBatchId,t.QuantityChange,
       t.UnitCost,t.TotalQuantityBefore,t.TotalQuantityAfter,t.BatchQuantityBefore,t.BatchQuantityAfter
FROM dbo.InventoryTransaction t WHERE t.OrderId=@OrderId AND t.TransactionType='OrderConsumption';
;WITH Lines AS (
    SELECT * FROM dbo.OrderItems WHERE OrderId=@OrderId
), Holds AS (
    SELECT s.* FROM dbo.OrderIngredientReservation s JOIN Lines i ON i.OrderItemId=s.OrderItemId
), Moves AS (
    SELECT * FROM dbo.InventoryTransaction WHERE OrderId=@OrderId AND TransactionType='OrderConsumption'
), Targets AS (
    SELECT * FROM (VALUES (1,0.048,'kg'),(2,0.500,'L'),(4,0.020,'kg'),(5,0.240,'kg')) v(RawItemId,Amount,Unit)
), Actual AS (
    SELECT h.RawItemId,SUM(h.QuantityReserved) AS Amount,r.BaseUnit
    FROM Holds h JOIN dbo.RawItem r ON r.RawItemId=h.RawItemId GROUP BY h.RawItemId,r.BaseUnit
), Checks AS (
    SELECT 'Order status' AS TestName, CASE WHEN @State IN ('Pending','Confirmed','Completed','Cancelled') THEN 1 ELSE 0 END AS OK
    UNION ALL SELECT 'Total equals sum of lines',CASE WHEN @Total>0 AND @Total=(SELECT SUM(Subtotal) FROM Lines)
      AND NOT EXISTS(SELECT 1 FROM Lines WHERE Quantity<=0 OR UnitPrice<=0 OR Subtotal IS NULL OR Subtotal<>Quantity*UnitPrice) THEN 1 ELSE 0 END
    UNION ALL SELECT 'Each line has stock reservations',CASE WHEN EXISTS(SELECT 1 FROM Lines)
      AND NOT EXISTS(SELECT 1 FROM Lines i WHERE NOT EXISTS(SELECT 1 FROM Holds h WHERE h.OrderItemId=i.OrderItemId)) THEN 1 ELSE 0 END
    UNION ALL SELECT 'Reservation stage and source',CASE WHEN NOT EXISTS(
      SELECT 1 FROM Holds h WHERE h.QuantityReserved<=0
       OR (h.SupplierDeliveryItemId IS NULL AND h.FinishedProductBatchId IS NULL)
       OR (h.SupplierDeliveryItemId IS NOT NULL AND h.FinishedProductBatchId IS NOT NULL)
       OR (@State='Pending' AND (h.Status<>'Reserved' OR h.ExpiresAt IS NULL OR h.ExpiresAt<=SYSDATETIME()))
       OR (@State='Cancelled' AND (h.Status NOT IN ('Expired','Released') OR h.ReleasedAt IS NULL))
       OR (@State IN ('Confirmed','Completed') AND (h.Status<>'Consumed' OR h.ConsumedAt IS NULL))
    ) THEN 1 ELSE 0 END
    UNION ALL SELECT 'Exact one-to-one consumption per held batch',CASE
      WHEN @State IN ('Pending','Cancelled') THEN CASE WHEN EXISTS(SELECT 1 FROM Moves) THEN 0 ELSE 1 END
      WHEN (SELECT COUNT(*) FROM Holds)=(SELECT COUNT(*) FROM Moves)
       AND NOT EXISTS(SELECT 1 FROM Holds h WHERE 1<>(SELECT COUNT(*) FROM Moves t
         WHERE h.OrderItemId=t.OrderItemId AND h.RawItemId=t.RawItemId
         AND (h.SupplierDeliveryItemId=t.SupplierDeliveryItemId OR (h.SupplierDeliveryItemId IS NULL AND t.SupplierDeliveryItemId IS NULL))
         AND (h.FinishedProductBatchId=t.FinishedProductBatchId OR (h.FinishedProductBatchId IS NULL AND t.FinishedProductBatchId IS NULL))
         AND t.QuantityChange=-h.QuantityReserved AND t.UnitCost>=0
         AND t.TotalQuantityAfter=t.TotalQuantityBefore+t.QuantityChange
         AND t.BatchQuantityAfter=t.BatchQuantityBefore+t.QuantityChange))
       THEN 1 ELSE 0 END
    UNION ALL SELECT 'Paid once only on completion',CASE WHEN @State='Completed'
      THEN CASE WHEN (SELECT COUNT(*) FROM dbo.Payments WHERE OrderId=@OrderId AND Status='Paid')=1
        AND EXISTS(SELECT 1 FROM dbo.Payments WHERE OrderId=@OrderId AND Status='Paid' AND Amount=@Total) THEN 1 ELSE 0 END
      WHEN NOT EXISTS(SELECT 1 FROM dbo.Payments WHERE OrderId=@OrderId AND Status='Paid') THEN 1 ELSE 0 END
    UNION ALL SELECT 'Latte price and options',CASE WHEN @Total=10000 AND (SELECT COUNT(*) FROM Lines)=1
      AND EXISTS(SELECT 1 FROM Lines WHERE MenuId=1 AND Quantity=2 AND UnitPrice=5000
        AND OptionSummary LIKE N'%Large%' AND OptionSummary LIKE N'%Extra Milk%') THEN 1 ELSE 0 END WHERE @LatteTest=1
    UNION ALL SELECT 'Latte ingredient totals including splits',CASE WHEN NOT EXISTS(
      SELECT 1 FROM Targets e FULL OUTER JOIN Actual a ON e.RawItemId=a.RawItemId
      WHERE e.RawItemId IS NULL OR a.RawItemId IS NULL OR e.Amount<>a.Amount OR e.Unit<>a.BaseUnit
    ) THEN 1 ELSE 0 END WHERE @LatteTest=1
)
SELECT TestName, CASE WHEN OK=1 THEN 'PASS' ELSE 'CHECK' END AS Result FROM Checks ORDER BY OK,TestName;
