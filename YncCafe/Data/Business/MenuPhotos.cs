using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Data.Business;

public partial class CoffeeShopBusinessDbContext
{
    public DbSet<MenuPhoto> MenuPhotos => Set<MenuPhoto>();

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        ConfigureChoices(modelBuilder);
        var photo = modelBuilder.Entity<MenuPhoto>();
        photo.ToTable("MenuPhoto");
        photo.HasKey(p => p.MenuId);
        photo.Property(p => p.MenuId).ValueGeneratedNever();
        photo.Property(p => p.Jpeg).IsRequired();
        photo.HasOne(p => p.Menu).WithOne()
            .HasForeignKey<MenuPhoto>(p => p.MenuId).OnDelete(DeleteBehavior.Cascade);
    }
}
