namespace CoffeeShopTestDb.Models.Business;

public sealed class MenuOption
{
    public int MenuOptionId { get; set; }
    public int MenuId { get; set; }
    public string Name { get; set; } = "";
    public bool IsSize { get; set; }
    public decimal Price { get; set; }
    public bool Enabled { get; set; }
    public List<MenuOptionPart> Parts { get; set; } = new();
}

public sealed class MenuOptionPart
{
    public int MenuOptionId { get; set; }
    public int RawItemId { get; set; }
    public decimal Amount { get; set; }
    public string BaseUnit { get; set; } = "";
    public RawItem RawItem { get; set; } = null!;
}

public partial class OrderItem
{
    public string? OptionSummary { get; set; }
}
