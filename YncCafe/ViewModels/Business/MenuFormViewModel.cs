
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class MenuFormViewModel
    {
        public int MenuId { get; set; }

        [Required(ErrorMessage = "Menu name is required.")]
        [StringLength(150)]
        [Display(Name = "Menu Name")]
        public string Name { get; set; } = string.Empty;

        [Range(typeof(decimal),
            "0", "9999999999999999.99")]
        [Display(Name = "Selling Price")]
        public decimal SellingPrice { get; set; }
    }
}
