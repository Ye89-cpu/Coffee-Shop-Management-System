using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Data.Business;

public partial class CoffeeShopBusinessDbContext
{
    public DbSet<MenuOption> MenuOptions => Set<MenuOption>();

    private static void ConfigureChoices(ModelBuilder model)
    {
        var option = model.Entity<MenuOption>();
        option.ToTable("MenuOption", t => t.HasCheckConstraint("CK_MenuOption_Price",
            "[Price] >= 0 AND ([IsSize] = 0 OR [Price] > 0)"));
        option.Property(x => x.Price).HasPrecision(12,2);
        option.Property(x => x.Name).HasMaxLength(60);
        option.HasIndex(x => new { x.MenuId, x.IsSize, x.Name }).IsUnique().HasFilter("[Enabled] = 1");
        option.HasOne<Menu>().WithMany().HasForeignKey(x => x.MenuId).OnDelete(DeleteBehavior.Restrict);
        option.HasMany(x => x.Parts).WithOne().HasForeignKey(x => x.MenuOptionId);
        var part = model.Entity<MenuOptionPart>();
        part.ToTable("MenuOptionPart", t => t.HasCheckConstraint("CK_MenuOptionPart_Amount", "[Amount] > 0"));
        part.HasKey(x => new { x.MenuOptionId, x.RawItemId });
        part.Property(x => x.Amount).HasPrecision(18,3);
        part.Property(x => x.BaseUnit).HasMaxLength(100);
        part.HasOne(x => x.RawItem).WithMany().HasForeignKey(x => x.RawItemId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<OrderItem>().Property(x => x.OptionSummary).HasMaxLength(2000);
    }
}
