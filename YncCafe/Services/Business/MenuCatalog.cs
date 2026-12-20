using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business;

internal static class MenuCatalog
{
    public static async Task<List<CustomerMenuItemViewModel>> CardsAsync(
        CoffeeShopBusinessDbContext db, MenuAvailabilityViewModel stock)
    {
        var details = await db.Menus.AsNoTracking()
            .Where(m => m.IsAvailable && m.SellingPrice > 0)
            .Select(m => new {
                m.MenuId, m.Description, m.MenuCategoryId,
                Category = m.MenuCategory == null ? "Other" : m.MenuCategory.Name,
                HasPhoto = db.MenuPhotos.Any(p => p.MenuId == m.MenuId)
            }).ToDictionaryAsync(m => m.MenuId);

        var active = await db.MenuOptions.AsNoTracking()
            .Where(o => o.Enabled && db.Menus.Any(m => m.MenuId == o.MenuId && m.IsAvailable &&
                m.MenuType == CoffeeShopTestDb.Models.Business.MenuTypes.MadeToOrder))
            .OrderBy(o => o.Price).ThenBy(o => o.Name).ToListAsync();
        var choices = active.ToLookup(o => o.MenuId,
            o => new ChoiceCard(o.MenuOptionId,o.Name,o.Price,o.IsSize));

        return stock.Menus
            .Where(m => m.IsPublished && (m.Status == "Available" || m.Status == "Out of Stock")
                && details.ContainsKey(m.MenuId))
            .Select(m => new CustomerMenuItemViewModel {
                MenuId = m.MenuId, Name = m.Name, SellingPrice = m.SellingPrice,
                AvailableCups = m.AvailableCups, Description = details[m.MenuId].Description,
                Category = details[m.MenuId].Category, CategoryId = details[m.MenuId].MenuCategoryId ?? 0,
                HasPhoto = details[m.MenuId].HasPhoto, Choices = choices[m.MenuId].ToList()
            }).ToList();
    }
}
