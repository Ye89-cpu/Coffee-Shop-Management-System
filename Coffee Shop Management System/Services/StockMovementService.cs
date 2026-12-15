using System;
using System.Collections.Generic;
using System.Linq;
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.CoffeeShop;

namespace Coffee_Shop_Management_System.Services
{
    public class StockMovementService
    {
        private readonly CoffeeShopDbContext _context;

        public StockMovementService(CoffeeShopDbContext context)
        {
            _context = context;
        }

        public IEnumerable<InventoryTransaction> GetAll()
        {
            IList<InventoryTransaction> transactions =
                _context.InventoryTransactions
                    .OrderByDescending(t => t.CreatedAt)
                    .ToList();

            return transactions;
        }
        public IEnumerable<InventoryTransaction> GetByRawItem(int rawItemId)
        {
            IList<InventoryTransaction> transactions =
                _context.InventoryTransactions
                    .Where(t => t.RawItemId == rawItemId)
                    .OrderByDescending(t => t.CreatedAt)
                    .ToList();

            return transactions;
        }
    }
}
