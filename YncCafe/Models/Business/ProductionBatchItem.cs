namespace CoffeeShopTestDb.Models.Business
{
    public class ProductionBatchItem
    {
        public int ProductionBatchItemId { get; set; }

        public int ProductionBatchId { get; set; }

        public int RawItemId { get; set; }

        // Actual supplier stock batch consumed
        public int SupplierDeliveryItemId { get; set; }

        // Quantity consumed in inventory base unit
        public decimal QuantityUsed { get; set; }

        // Cost from the actual stock batch
        public decimal UnitCost { get; set; }

        public decimal TotalCost { get; set; }

        // Navigation properties

        public virtual ProductionBatch ProductionBatch
        { get; set; } = null!;

        public virtual RawItem RawItem
        { get; set; } = null!;

        public virtual SupplierDeliveryItem SupplierDeliveryItem
        { get; set; } = null!;
    }
}