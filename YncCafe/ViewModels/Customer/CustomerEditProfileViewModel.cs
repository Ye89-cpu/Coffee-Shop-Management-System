using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerEditProfileViewModel
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }
            = string.Empty;

        [Required]
        [Range(1, 120)]
        public int? Age { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(256)]
        [RegularExpression(
            @"(?i)^[a-z0-9]+(?:\.[a-z0-9]+)*@gmail\.com$",
            ErrorMessage = "Enter a valid Gmail address.")]
        public string Email { get; set; }
            = string.Empty;

        [Required]
        [RegularExpression(
            @"^(Male|Female|Other|Prefer not to say)$")]
        public string Gender { get; set; }
            = string.Empty;

        public IFormFile? ProfilePhoto { get; set; }

        public bool RemovePhoto { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Current Password")]
        public string CurrentPassword { get; set; }
            = string.Empty;

        [DataType(DataType.Password)]
        [StringLength(128, MinimumLength = 8)]
        [RegularExpression(
            @"^(?=.*[A-Za-z])(?=.*[0-9])(?=.*[^A-Za-z0-9\s])\S+$",
            ErrorMessage = "Include a letter, number and special character.")]
        [Display(Name = "New Password")]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword),
            ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm New Password")]
        public string? ConfirmNewPassword { get; set; }
    }
}