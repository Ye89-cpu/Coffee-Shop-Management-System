using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business;

public class MenuCategoryFormViewModel
{
    public int MenuCategoryId { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }
}