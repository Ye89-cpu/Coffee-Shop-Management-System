using Coffee_Shop_Management_System.Models.Purchasing;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Coffee_Shop_Management_System.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<RawItemType> RawItemTypes => Set<RawItemType>();
        public DbSet<RawItem> RawItems => Set<RawItem>();
        public DbSet<SupplierDelivery> SupplierDeliveries => Set<SupplierDelivery>();
        public DbSet<SupplierDeliveryItem> SupplierDeliveryItems => Set<SupplierDeliveryItem>();
    }
}