using CoffeeShopTestDb.Models.Business;
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business;

public sealed record ChoiceCard(int Id, string Name, decimal Price, bool IsSize);
public sealed record ChoiceEditor(Menu Menu, List<RawItem> Items, List<MenuOption> Options,
    Dictionary<int,decimal> Standard, Dictionary<int,decimal?> Costs);
public sealed class ChoiceInput
{
    public int MenuId { get; set; }
    [Required,StringLength(60)] public string Name { get; set; } = "";
    [Required] public decimal? Price { get; set; }
    [Required] public bool? IsSize { get; set; }
    public Dictionary<int, decimal?> Amounts { get; set; } = new();
}
