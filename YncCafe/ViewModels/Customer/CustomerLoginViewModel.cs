using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerLoginViewModel
    {
        [Required(ErrorMessage = "Gmail is required.")]
        [EmailAddress]
        [StringLength(256)]
        [Display(Name = "Gmail")]
        public string Email { get; set; }
            = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [StringLength(128)]
        public string Password { get; set; }
            = string.Empty;

        [Display(Name = "Remember Me")]
        public bool RememberMe { get; set; }
            = false;

        public string? ReturnUrl { get; set; }
    }
}