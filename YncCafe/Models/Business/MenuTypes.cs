namespace CoffeeShopTestDb.Models.Business
{
    public static class MenuTypes
    {
        public const string MadeToOrder =
            "MadeToOrder";

        public const string FinishedProduct =
            "FinishedProduct";

        public const string PurchasedProduct =
            "PurchasedProduct";

        public static bool IsValid(string? menuType)
        {
            return menuType == MadeToOrder ||
                   menuType == FinishedProduct ||
                   menuType == PurchasedProduct;
        }

        public static bool RequiresRecipe(string? menuType)
        {
            return menuType == MadeToOrder;
        }

        public static bool RequiresLinkedItem(string? menuType)
        {
            return menuType == FinishedProduct ||
                   menuType == PurchasedProduct;
        }

        public static string GetDisplayName(string? menuType)
        {
            return menuType switch
            {
                MadeToOrder => "Made to Order",

                FinishedProduct => "Finished Product",

                PurchasedProduct => "Purchased Product",

                _ => "Unknown"
            };
        }
    }
}