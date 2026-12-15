//using Coffee_Shop_Management_System.Services.Inventory; // Match the actual namespace of those files
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace Coffee_Shop_Management_System.Services.Purchasing
{
    public class RawItemService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPriceChangeService _priceChangeService;

        public RawItemService(ApplicationDbContext context, IPriceChangeService priceChangeService)
        {
            _context = context;
            _priceChangeService = priceChangeService;
        }

        public async Task<List<RawItem>> GetAllAsync() =>
            await _context.RawItems.Include(r => r.RawItemType).AsNoTracking().ToListAsync();

        public async Task<RawItem?> GetByIdAsync(int id) =>
            await _context.RawItems.Include(r => r.RawItemType).FirstOrDefaultAsync(r => r.Id == id);

        public async Task<RawItem> CreateAsync(RawItem item)
        {
            _context.RawItems.Add(item);
            await _context.SaveChangesAsync();
            return item;
        }

        public async Task UpdatePriceAsync(int rawItemId, decimal newPrice)
        {
            var item = await _context.RawItems.FindAsync(rawItemId)
                ?? throw new KeyNotFoundException($"RawItem {rawItemId} not found.");

            if (item.CurrentPrice != newPrice)
            {
                var oldPrice = item.CurrentPrice;
                item.CurrentPrice = newPrice;
                await _context.SaveChangesAsync();

                // Notify Inventory's PriceChangeService
                await _priceChangeService.RecordPriceChangeAsync(rawItemId, oldPrice, newPrice);
            }
        }
    }
}