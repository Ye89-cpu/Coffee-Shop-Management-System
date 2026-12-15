using System;
using System.Collections.Generic;
using System.Linq;
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.CoffeeShop;

namespace Coffee_Shop_Management_System.Services
{
    public class FefoStockService
    {
        private readonly CoffeeShopDbContext _context;
        public FefoStockService(CoffeeShopDbContext context)
        {
            _context = context;
        }
        public IEnumerable<SupplierDeliveryItem> GetAvailableStock(int rawItemId)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            IList<SupplierDeliveryItem> batches = _context.SupplierDeliveryItems
                .Where(b =>
                    b.RawItemId == rawItemId &&
                    b.QuantityRemaining > 0 &&
                    (b.ExpiryDate == null || b.ExpiryDate >= today))
                .OrderBy(b => b.ExpiryDate == null)
                .ThenBy(b => b.ExpiryDate)
                .ToList();

            return batches;
        }

        public decimal GetReservedQuantity(int supplierDeliveryItemId)
        {
            decimal reservedQuantity = _context.OrderIngredientReservations
                .Where(r =>
                    r.SupplierDeliveryItemId == supplierDeliveryItemId &&
                    r.Status == "Reserved" &&
                    (r.ExpiresAt == null || r.ExpiresAt > DateTime.Now))
                .Select(r => (decimal?)r.QuantityReserved)
                .Sum() ?? 0;

            return reservedQuantity;
        }
        public decimal GetAvailableQuantity(int supplierDeliveryItemId)
        {
            SupplierDeliveryItem? batch = _context.SupplierDeliveryItems
                .FirstOrDefault(b =>
                    b.SupplierDeliveryItemId == supplierDeliveryItemId);

            if (batch == null)
            {
                return 0;
            }

            if (batch.ExpiryDate.HasValue &&
                batch.ExpiryDate.Value < DateOnly.FromDateTime(DateTime.Today))
            {
                return 0;
            }

            decimal reservedQuantity =
                GetReservedQuantity(supplierDeliveryItemId);

            decimal availableQuantity =
                batch.QuantityRemaining - reservedQuantity;

            return availableQuantity > 0 ? availableQuantity : 0;
        }
    }
}
