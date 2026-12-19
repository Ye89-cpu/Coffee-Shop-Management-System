
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CoffeeShopTestDb.ViewModels
{
    public class SupplierDeliveryCreateViewModel
    {
        [Range(1, int.MaxValue)]
        public int SupplierId { get; set; }

        [Required]
        [StringLength(150)]
        public string DeliveredByName { get; set; } = string.Empty;

        [Required]
        public DateTime DeliveredAt { get; set; } = DateTime.Today;

        [StringLength(500)]
        public string? Notes { get; set; }

        [MinLength(1)]
        public List<SupplierDeliveryItemInputViewModel> Items
        { get; set; } = new()
        {
            new SupplierDeliveryItemInputViewModel()
        };

        // Dropdown data
        public List<SelectListItem> SupplierOptions
        { get; set; } = new();

        public List<SelectListItem> RawItemOptions
        { get; set; } = new();
    }

    public class SupplierDeliveryItemInputViewModel
    {
        [Range(1, int.MaxValue)]
        public int RawItemId { get; set; }

        [StringLength(100)]
        public string? BatchNumber { get; set; }

        [Range(typeof(decimal), "0.001",
            "999999999999999.999")]
        public decimal QuantityReceived { get; set; }

        [Range(typeof(decimal), "0",
            "9999999999999999.99")]
        public decimal UnitCost { get; set; }

        public DateTime? ExpiryDate { get; set; }
    }
}
