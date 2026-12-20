using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace CoffeeShopTestDb.Controllers;

[Authorize(Roles="Admin")]
[ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
public sealed class MenuOptionsController(CoffeeShopBusinessDbContext db, UnitConversionService units) : Controller
{
    private Task<Menu?> Load(int id) => db.Menus.AsNoTracking().Include(m=>m.Recipe)
        .ThenInclude(r=>r!.RecipeItems).SingleOrDefaultAsync(m=>m.MenuId==id && m.MenuType==MenuTypes.MadeToOrder);

    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var menu = await Load(id);
        if (menu == null) return NotFound();
        var items = await db.RawItems.AsNoTracking().Where(r=>r.IsActive && !r.IsFinishedProduct)
            .OrderBy(r=>r.Name).ToListAsync();
        var options = await db.MenuOptions.AsNoTracking().Include(o=>o.Parts).ThenInclude(p=>p.RawItem)
            .Where(o=>o.MenuId==id && o.Enabled).OrderByDescending(o=>o.IsSize).ThenBy(o=>o.Price).ToListAsync();
        var standard = new Dictionary<int,decimal>();
        var costs = new Dictionary<int,decimal?>();
        try
        {
            if (menu.Recipe == null || menu.Recipe.YieldQuantity != 1 || menu.Recipe.RecipeItems.Count == 0)
                throw new InvalidOperationException();
            foreach (var part in menu.Recipe.RecipeItems)
                standard.Add(part.RawItemId, await units.ConvertToBaseAsync(part.RawItemId,part.UnitConversionId,part.Quantity));
            foreach (var option in options)
            {
                var need = new Dictionary<int,decimal>(standard);
                var line = new CustomerCartLine { Quantity = 1, SizeId = option.IsSize ? option.MenuOptionId : 0,
                    DisplayedUnitPrice = option.IsSize ? option.Price : menu.SellingPrice + option.Price };
                if (!option.IsSize) line.ExtraIds.Add(option.MenuOptionId);
                try
                {
                    ChoicePlanner.Apply(menu,line,need,new Dictionary<int,MenuOption>{{option.MenuOptionId,option}});
                    var batches = await OrderStockBatch.LoadAsync(db,need.Keys.ToList(),DateTime.Now);
                    decimal cost = 0;
                    foreach (var b in batches)
                    {
                        var take = Math.Min(need[b.RawItemId],b.Free);
                        cost += take*b.UnitCost;
                        need[b.RawItemId] -= take;
                    }
                    costs[option.MenuOptionId] = need.Values.All(v=>v==0) ? cost : null;
                }
                catch (Exception e) when (e is OrderReservationException or InvalidOperationException or OverflowException)
                { costs[option.MenuOptionId] = null; }
            }
        }
        catch (Exception e) when (e is InvalidOperationException or OverflowException)
        { standard.Clear(); }
        await tx.CommitAsync();
        return View(new ChoiceEditor(menu,items,options,standard,costs));
    }

    private IActionResult Back(int id,string message, bool ok=false)
    {
        TempData[ok ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index),new { id });
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(ChoiceInput input)
    {
        int id = input.MenuId;
        if (!ModelState.IsValid || input.Price is not decimal price || price < 0 || price > 9999999999.99m ||
            decimal.Round(price,2)!=price || input.IsSize is not bool size || (size && price==0) ||
            string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Equals("Standard",StringComparison.OrdinalIgnoreCase))
            return Back(id,"Check the name, type and price. Standard is reserved.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var menu = await Load(id);
        if (menu?.Recipe == null || menu.Recipe.YieldQuantity != 1 || menu.Recipe.RecipeItems.Count == 0)
            return Back(id,"Configure a single-serving recipe first.");
        var amounts = input.Amounts.Where(a=>a.Value.HasValue).ToList();
        if (amounts.Count==0) return Back(id,"Enter at least one ingredient amount.");
        var ids = amounts.Select(a=>a.Key).ToList();
        var items = await db.RawItems.Where(r=>ids.Contains(r.RawItemId)).ToDictionaryAsync(r=>r.RawItemId);
        var option = new MenuOption { MenuId=id, Name=input.Name.Trim(), Price=price, IsSize=size, Enabled=true };
        foreach (var a in amounts)
        {
            if (!items.TryGetValue(a.Key,out var raw) || (size && !menu.Recipe.RecipeItems.Any(p=>p.RawItemId==a.Key)))
                return Back(id,"Sizes can change only ingredients in the standard recipe.");
            var part = new MenuOptionPart { RawItem=raw, RawItemId=a.Key, Amount=a.Value!.Value, BaseUnit=raw.BaseUnit };
            if (!ChoicePlanner.ValidPart(part)) return Back(id,"Use positive amounts with up to three decimals and whole pieces.");
            option.Parts.Add(part);
        }
        db.MenuOptions.Add(option);
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return Back(id,"Could not save. Check for a duplicate active name."); }
        return Back(id,"Option saved.",true);
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Disable(int id,int menuId)
    {
        var option = await db.MenuOptions.SingleOrDefaultAsync(o=>o.MenuOptionId==id && o.MenuId==menuId);
        if (option==null) return NotFound();
        option.Enabled=false;
        await db.SaveChangesAsync();
        return Back(menuId,"Option retired. Existing orders keep their selections.",true);
    }
}
