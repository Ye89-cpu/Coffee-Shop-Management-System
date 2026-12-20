
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class RawItemFormViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a category.")]
        public int RawItemTypeId { get; set; }

        [Required(ErrorMessage = "Raw item name is required.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "999999999999999.999")]
        [Display(Name = "Reorder Level")]
        public decimal ReorderLevel { get; set; }
    }

    public class RawItemCreateViewModel : RawItemFormViewModel
    {
        [Required(ErrorMessage = "Base unit is required.")]
        [StringLength(30)]
        [Display(Name = "Base Unit")]
        public string BaseUnit { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        [Display(Name = "Initial Unit Cost")]
        public decimal UnitCost { get; set; }
        [Display(Name = "Finished Product")]
        public bool IsFinishedProduct { get; set; }
    }

    public class RawItemEditViewModel : RawItemFormViewModel
    {
        public int RawItemId { get; set; }
    }
}
