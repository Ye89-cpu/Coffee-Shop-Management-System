using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class ProductionFormViewModel
    {
        public Guid ClientRequestId { get; set; }

        [Required(ErrorMessage = "Please select a production recipe.")]
        [Range(1, int.MaxValue)]
        [Display(Name = "Production Recipe")]
        public int? ProductionRecipeId { get; set; }

        [Required]
        [Range(1, int.MaxValue,
            ErrorMessage = "Batch count must be at least 1.")]
        [Display(Name = "Number of Batches")]
        public int? BatchCount { get; set; } = 1;

        [Range(
            typeof(decimal),
            "0.001",
            "999999999999999.999",
            ErrorMessage = "Enter a valid actual quantity.")]
        [Display(Name = "Actual Output Quantity")]
        public decimal? ActualQuantity { get; set; }

        [Required(ErrorMessage = "Please select an expiry date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Expiry Date")]
        public DateOnly? ExpiryDate { get; set; }

        [StringLength(500)]
        [Display(Name = "Production Notes")]
        public string? Notes { get; set; }

        // Dropdown options

        [BindNever]
        [ValidateNever]
        public List<SelectListItem> RecipeOptions
        { get; set; } = new();

        // Server-calculated production preview

        [BindNever]
        [ValidateNever]
        public ProductionPreviewViewModel? Preview
        { get; set; }

        // Protected confirmation data

        [BindNever]
        [ValidateNever]
        public string? ConfirmationToken { get; set; }
    }
}