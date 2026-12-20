using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

namespace CoffeeShopTestDb.Services.Business;

internal sealed record ChoicePlan(decimal Price, string? Summary, Dictionary<int,decimal> Required);

internal static class ChoicePlanner
{
    public static bool ValidPart(MenuOptionPart p) =>
        p.RawItem is { IsActive:true, IsFinishedProduct:false } && p.BaseUnit == p.RawItem.BaseUnit &&
        p.Amount > 0 && p.Amount <= UnitConversionService.MaxQuantity && decimal.Round(p.Amount,3) == p.Amount &&
        (!string.Equals(p.BaseUnit,"pcs",StringComparison.OrdinalIgnoreCase) || p.Amount % 1m == 0);

    // The caller passes the full standard requirement for this order line.
    public static ChoicePlan Apply(Menu menu, CustomerCartLine line, Dictionary<int,decimal> required,
        IReadOnlyDictionary<int,MenuOption> options)
    {
        var price = menu.SellingPrice;
        var labels = new List<string>();
        if (line.SizeId != 0 || line.ExtraIds.Count > 0)
        {
            if (menu.MenuType != MenuTypes.MadeToOrder || line.ExtraIds.Count > 12 ||
                line.ExtraIds.Distinct().Count() != line.ExtraIds.Count)
                throw new OrderReservationException("Invalid choices. Select each extra once, up to 12.");

            void Use(int id, bool size)
            {
                if (!options.TryGetValue(id, out var option) || option.MenuId != menu.MenuId ||
                    !option.Enabled || option.IsSize != size || option.Parts.Count == 0 ||
                    option.Price < 0 || (size && option.Price == 0))
                    throw new OrderReservationException("An option changed. Refresh the menu.");
                price = size ? option.Price : price + option.Price;
                labels.Add($"{option.Name} ({(size ? "" : "+")}{option.Price:N2} MMK)");
                foreach (var part in option.Parts)
                {
                    if (!ValidPart(part) || (size && !required.ContainsKey(part.RawItemId)))
                        throw new OrderReservationException("This option needs recipe review.");
                    var amount = part.Amount * line.Quantity;
                    if (!size) amount += required.GetValueOrDefault(part.RawItemId);
                    if (amount > UnitConversionService.MaxQuantity)
                        throw new OrderReservationException("Ingredient quantity exceeds the limit.");
                    required[part.RawItemId] = amount;
                }
            }
            if (line.SizeId != 0) Use(line.SizeId,true);
            else labels.Add($"Standard ({price:N2} MMK)");
            foreach (var id in line.ExtraIds.Order()) Use(id,false);
        }
        if (price != line.DisplayedUnitPrice || price <= 0)
            throw new OrderReservationException("Price changed. Review the current menu and try again.");
        return new(price, labels.Count == 0 ? null : string.Join(" · ",labels), required);
    }
}
