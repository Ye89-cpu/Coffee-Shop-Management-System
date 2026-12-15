using System;
using System.Collections.Generic;
using System.Linq;
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.CoffeeShop;
using Coffee_Shop_Management_System.Features.Inventory.Contracts;

namespace Coffee_Shop_Management_System.Services
{
    public class ReportsService
    {
        private readonly CoffeeShopDbContext _context;

        public ReportsService(CoffeeShopDbContext context)
        {
            _context = context;
        }
        
        public IEnumerable<StockBalanceResult> GetStockReport()
        {
            IList<Inventory> inventories = _context.Inventories.ToList();

            IList<RawItem> rawItems = _context.RawItems.ToList();

            IList<StockBalanceResult> results = inventories
                .Join(
                    rawItems,
                    inventory => inventory.RawItemId,
                    rawItem => rawItem.RawItemId,
                    (inventory, rawItem) => new StockBalanceResult
                    {
                        RawItemId = inventory.RawItemId,
                        RawItemName = rawItem.Name,
                        QuantityOnHand = inventory.QuantityOnHand,
                        ReservedQuantity = 0,
                        AvailableQuantity = inventory.QuantityOnHand
                    })
                .ToList();

            return results;
        }
        
        public IEnumerable<InventoryTransaction> GetStockMovementReport()
        {
            IList<InventoryTransaction> transactions =
                _context.InventoryTransactions
                    .OrderByDescending(t => t.CreatedAt)
                    .ToList();

            return transactions;
        }

        public IEnumerable<InventoryTransaction> GetStockMovementReport(
            DateTime startDate,
            DateTime endDate)
        {
            IList<InventoryTransaction> transactions =
                _context.InventoryTransactions
                    .Where(t =>
                        t.CreatedAt >= startDate &&
                        t.CreatedAt < endDate.AddDays(1))
                    .OrderByDescending(t => t.CreatedAt)
                    .ToList();

            return transactions;
        }
    }
}
