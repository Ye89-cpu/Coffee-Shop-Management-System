
namespace CoffeeShopTestDb.ViewModels.Business
{
    public class MenuAvailabilityViewModel
    {
        public List<MenuAvailabilityRowViewModel> Menus
        { get; set; } = new();

        public List<string> Errors
        { get; set; } = new();

        public bool HasSelection { get; set; }

        public bool CanOrder =>
            HasSelection && Errors.Count == 0;
    }

    public class MenuAvailabilityRowViewModel
    {
        public int MenuId { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal SellingPrice { get; set; }

        public int AvailableCups { get; set; }

        public string Status { get; set; } = string.Empty;

        public string LimitingIngredient
        { get; set; } = string.Empty;
    }

    public class MenuOrderLineInput
    {
        public int MenuId { get; set; }

        public int Quantity { get; set; }
    }

    public class MenuAvailabilityRequest
    {
        public List<MenuOrderLineInput> Lines
        { get; set; } = new();
    }
}
