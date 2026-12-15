using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace Coffee_Shop_Management_System.Services.Purchasing
{
    public class SupplierService
    {
        private readonly ApplicationDbContext _context;

        public SupplierService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Supplier>> GetAllAsync() =>
            await _context.Suppliers.AsNoTracking().ToListAsync();

        public async Task<Supplier?> GetByIdAsync(int id) =>
            await _context.Suppliers.FindAsync(id);

        public async Task<Supplier> CreateAsync(Supplier supplier)
        {
            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();
            return supplier;
        }

        public async Task UpdateAsync(Supplier supplier)
        {
            _context.Suppliers.Update(supplier);
            await _context.SaveChangesAsync();
        }
    }
}