namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class FavouriteMenuItemVM
    {
        public int FavouriteId { get; set; }

        public int MenuId { get; set; }

        public string Name { get; set; }
            = string.Empty;

        public string? Description { get; set; }

        public decimal SellingPrice { get; set; }

        public bool IsAvailable { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class CustomerFavouriteIndexVM
    {
        public int TotalFavourites { get; set; }

        public List<FavouriteMenuItemVM> Items
        { get; set; } = new();
    }
}