
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class UnitConversionFormViewModel
    {
        public int UnitConversionId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a raw item.")]
        public int RawItemId { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "From Unit")]
        public string FromUnit { get; set; } = string.Empty;

        [Range(typeof(decimal),
            "0.000001", "999999999999.999999")]
        [Display(Name = "Conversion Factor")]
        public decimal Factor { get; set; }
    }
}
