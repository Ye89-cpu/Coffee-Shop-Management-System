
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class FefoAllocationViewModel
    {
        public int RawItemId { get; set; }

        public string RawItemName { get; set; } = string.Empty;

        public string BaseUnit { get; set; } = string.Empty;

        public decimal RequiredQuantity { get; set; }

        public decimal AvailableQuantity { get; set; }

        public bool IsSufficient { get; set; }

        public string Message { get; set; } = string.Empty;

        public List<FefoBatchAllocationViewModel> Allocations
        { get; set; } = new();
    }

    public class FefoBatchAllocationViewModel
    {
        public int SupplierDeliveryItemId { get; set; }

        public string BatchNumber { get; set; } = string.Empty;

        public DateOnly? ExpiryDate { get; set; }

        public decimal QuantityBefore { get; set; }

        public decimal ReservedQuantity { get; set; }

        public decimal AllocatedQuantity { get; set; }

        public decimal UnitCost { get; set; }

        public decimal QuantityAfter =>
            QuantityBefore - AllocatedQuantity;

        public decimal AllocationCost =>
            AllocatedQuantity * UnitCost;
    }

    public class FefoPreviewViewModel
    {
        public int? RawItemId { get; set; }

        public decimal? Quantity { get; set; }

        public List<SelectListItem> RawItemOptions
        { get; set; } = new();

        public FefoAllocationViewModel? Result { get; set; }
    }
}
