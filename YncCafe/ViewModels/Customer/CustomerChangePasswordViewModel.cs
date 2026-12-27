using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerChangePasswordViewModel
    {
        [Required(ErrorMessage =
            "Current password is required.")]
        [StringLength(128)]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; }
            = string.Empty;

        [Required(ErrorMessage =
            "New password is required.")]
        [StringLength(128, MinimumLength = 8)]
        [DataType(DataType.Password)]
        [RegularExpression(
            @"^(?=.*[A-Za-z])(?=.*[0-9])(?=.*[^A-Za-z0-9\s])\S+$",
            ErrorMessage =
                "Include a letter, number and special character.")]
        public string NewPassword { get; set; }
            = string.Empty;

        [Required]
        [Compare(nameof(NewPassword),
            ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmNewPassword { get; set; }
            = string.Empty;
    }
}