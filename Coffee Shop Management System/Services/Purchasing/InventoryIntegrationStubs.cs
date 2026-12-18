namespace Coffee_Shop_Management_System.Services.Purchasing
{
    public interface IInventoryService
    {
        Task AddStockAsync(int rawItemId, decimal quantity, DateTime? expiryDate);
    }

    public interface IStockMovementService
    {
        Task RecordStockInAsync(int rawItemId, decimal quantity, int deliveryId);
    }

    public interface IPriceChangeService
    {
        Task RecordPriceChangeAsync(int rawItemId, decimal oldPrice, decimal newPrice);
    }

    // Temporary stubs until Inventory module is merged
    public class StubInventoryService : IInventoryService
    {
        public Task AddStockAsync(int rawItemId, decimal quantity, DateTime? expiryDate)
            => Task.CompletedTask;
    }

    public class StubStockMovementService : IStockMovementService
    {
        public Task RecordStockInAsync(int rawItemId, decimal quantity, int deliveryId)
            => Task.CompletedTask;
    }

    public class StubPriceChangeService : IPriceChangeService
    {
        public Task RecordPriceChangeAsync(int rawItemId, decimal oldPrice, decimal newPrice)
            => Task.CompletedTask;
    }
}