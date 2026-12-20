namespace CoffeeShopTestDb.Models.Business;

public sealed class MenuPhoto
{
    public int MenuId { get; set; }
    public Menu Menu { get; set; } = null!;
    public byte[] Jpeg { get; set; } = null!;
}
