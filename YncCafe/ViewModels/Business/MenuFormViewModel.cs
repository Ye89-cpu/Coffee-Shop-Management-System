using CoffeeShopTestDb.Models.Business;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class MenuFormViewModel
    {
        // ==========================================
        // Menu stock configuration
        // ==========================================

        [Required(ErrorMessage = "Select a menu type.")]
        [Display(Name = "Menu Type")]
        public string MenuType { get; set; }
            = MenuTypes.MadeToOrder;

        [Display(Name = "Linked Inventory Item")]
        public int? LinkedRawItemId { get; set; }

        [Display(Name = "Quantity Per Sale")]
        [Range(
            typeof(decimal),
            "0.001",
            "999999999999999.999",
            ErrorMessage = "Enter a valid quantity.")]
        public decimal? QuantityPerSale { get; set; }

        // ==========================================
        // Dropdown options
        // ==========================================

        [BindNever]
        [ValidateNever]
        public List<SelectListItem> MenuTypeOptions
        { get; set; } = new();

        [BindNever]
        [ValidateNever]
        public List<SelectListItem> LinkedItemOptions
        { get; set; } = new();

        // ==========================================
        // Menu configuration helpers
        // ==========================================

        public bool RequiresRecipe =>
            MenuTypes.RequiresRecipe(MenuType);

        public bool RequiresLinkedItem =>
            MenuTypes.RequiresLinkedItem(MenuType);
        public int MenuId { get; set; }

        [Required(ErrorMessage = "Menu name is required.")]
        [StringLength(150)]
        [Display(Name = "Menu Name")]
        public string Name { get; set; } = string.Empty;

        [Range(typeof(decimal),
            "0", "9999999999999999.99")]
        [Display(Name = "Selling Price")]
        public decimal SellingPrice { get; set; }
        [Required(ErrorMessage = "Please select a category.")]
        [Range(1, int.MaxValue)]
        [Display(Name = "Menu Category")]
        public int? MenuCategoryId { get; set; }

        public Microsoft.AspNetCore.Http.IFormFile? Photo { get; set; }
        public bool RemovePhoto { get; set; }
        [BindNever]
        public bool HasPhoto { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }
    }
}
