
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class CafeTableFormViewModel
    {
        public int CafeTableId { get; set; }

        [Required(ErrorMessage = "Table number is required.")]
        [StringLength(20)]
        [Display(Name = "Table Number")]
        public string TableNumber { get; set; } = string.Empty;
    }
}
