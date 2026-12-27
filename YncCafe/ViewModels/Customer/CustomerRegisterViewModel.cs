using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerRegisterViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(150, MinimumLength = 2)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }
            = string.Empty;

        [Required(ErrorMessage = "Age is required.")]
        [Range(1, 120,
            ErrorMessage = "Enter a valid age.")]
        public int? Age { get; set; }

        [Required(ErrorMessage = "Gmail is required.")]
        [EmailAddress]
        [StringLength(256)]
        [RegularExpression(
            @"(?i)^[a-z0-9]+(?:\.[a-z0-9]+)*@gmail\.com$",
            ErrorMessage = "Please enter a valid Gmail address.")]
        [Display(Name = "Gmail")]
        public string Email { get; set; }
            = string.Empty;

        [Required(ErrorMessage = "Select your gender.")]
        [RegularExpression(
            @"^(Male|Female|Other|Prefer not to say)$",
            ErrorMessage = "Invalid gender selection.")]
        public string Gender { get; set; }
            = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [StringLength(128, MinimumLength = 8,
            ErrorMessage = "Password must contain 8 to 128 characters.")]
        [RegularExpression(
            @"^(?=.*[A-Za-z])(?=.*[0-9])(?=.*[^A-Za-z0-9\s])\S+$",
            ErrorMessage = "Include a letter, number and special character.")]
        public string Password { get; set; }
            = string.Empty;

        [Required(ErrorMessage = "Confirm your password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; }
            = string.Empty;

        [Display(Name = "Profile Photo")]
        public IFormFile? ProfilePhoto { get; set; }
    }
}