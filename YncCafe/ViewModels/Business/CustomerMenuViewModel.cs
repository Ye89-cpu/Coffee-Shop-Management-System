
using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class CustomerMenuViewModel
    {
        public int CafeTableId { get; set; }

        public string TableNumber { get; set; }
            = string.Empty;

        public string Token { get; set; }
            = string.Empty;

        public Guid RequestId { get; set; }

        public Dictionary<int, int> SelectedQuantities
        { get; set; } = new();

        public List<CustomerMenuItemViewModel> Menus
        { get; set; } = new();
    }

    public class CustomerMenuItemViewModel
    {
        public int MenuId { get; set; }

        public string Name { get; set; }
            = string.Empty;

        public decimal SellingPrice { get; set; }

        public string? Description { get; set; }
        public string Category { get; set; } = "";
        public int CategoryId { get; set; }
        public bool HasPhoto { get; set; }
        public List<ChoiceCard> Choices { get; set; } = new();
        public int AvailableCups { get; set; }
    }
}
