//using Coffee_Shop_Management_System.Services.Inventory; // Match the actual namespace of those files
using Coffee_Shop_Management_System.Contracts.Purchasing;
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace Coffee_Shop_Management_System.Services.Purchasing
{
    public class SupplierDeliveryService
    {
        private readonly ApplicationDbContext _context;
        private readonly IInventoryService _inventoryService;
        private readonly IStockMovementService _stockMovementService;
        private readonly RawItemService _rawItemService;

        public SupplierDeliveryService(
            ApplicationDbContext context,
            IInventoryService inventoryService,
            IStockMovementService stockMovementService,
            RawItemService rawItemService)
        {
            _context = context;
            _inventoryService = inventoryService;
            _stockMovementService = stockMovementService;
            _rawItemService = rawItemService;
        }

        public async Task<List<SupplierDelivery>> GetAllAsync() =>
            await _context.SupplierDeliveries
                .Include(d => d.Supplier)
                .Include(d => d.Items)
                    .ThenInclude(i => i.RawItem)
                .AsNoTracking()
                .ToListAsync();

        public async Task<SupplierDelivery> ReceiveDeliveryAsync(ReceiveDeliveryRequest request)
        {
            var delivery = new SupplierDelivery
            {
                SupplierId = request.SupplierId,
                DeliveryDate = request.DeliveryDate,
                ReferenceNumber = request.ReferenceNumber,
                TotalAmount = request.Lines.Sum(l => l.LotQuantity * l.PurchasePrice)
            };

            foreach (var line in request.Lines)
            {
                var deliveryItem = new SupplierDeliveryItem
                {
                    RawItemId = line.RawItemId,
                    LotQuantity = line.LotQuantity,
                    PurchasePrice = line.PurchasePrice,
                    ExpiryDate = line.ExpiryDate
                };
                delivery.Items.Add(deliveryItem);
            }

            _context.SupplierDeliveries.Add(delivery);
            await _context.SaveChangesAsync();

            // Perform stock-in and price check for each received line
            foreach (var item in delivery.Items)
            {
                await _inventoryService.AddStockAsync(item.RawItemId, item.LotQuantity, item.ExpiryDate);
                await _stockMovementService.RecordStockInAsync(item.RawItemId, item.LotQuantity, delivery.Id);
                await _rawItemService.UpdatePriceAsync(item.RawItemId, item.PurchasePrice);
            }

            return delivery;
        }
    }
}