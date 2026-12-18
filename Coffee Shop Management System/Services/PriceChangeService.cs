
using System;
using System.Collections.Generic;
using System.Linq;
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.CoffeeShop;

namespace Coffee_Shop_Management_System.Services
{
    public class PriceChangeService
    {
        private readonly CoffeeShopDbContext _context;

        public PriceChangeService(CoffeeShopDbContext context)
        {
            _context = context;
        }

        public IEnumerable<PriceChange> GetAll()
        {
            IList<PriceChange> priceChanges = _context.PriceChanges
                .OrderByDescending(p => p.RecordedAt)
                .ToList();

            return priceChanges;
        }
        
        public bool CheckPriceChange(
            int rawItemId,
            decimal oldUnitCost,
            decimal newUnitCost,
            int? supplierId = null)
        {
            if (oldUnitCost <= 0 || newUnitCost <= 0)
            {
                return false;
            }

            decimal changePercent =
                ((newUnitCost - oldUnitCost) / oldUnitCost) * 100;

            if (Math.Abs(changePercent) < 5)
            {
                return false;
            }

            PriceChange priceChange = new PriceChange
            {
                RawItemId = rawItemId,
                SupplierId = supplierId,
                OldUnitCost = oldUnitCost,
                NewUnitCost = newUnitCost,
                Status = "Pending",
                RecordedAt = DateTime.Now
            };

            _context.PriceChanges.Add(priceChange);

            return _context.SaveChanges() > 0;
        }
    }
}
