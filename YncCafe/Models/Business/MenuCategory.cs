namespace CoffeeShopTestDb.Models.Business;

public class MenuCategory
{
    public int MenuCategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public virtual ICollection<Menu> Menus { get; set; }
        = new List<Menu>();
}