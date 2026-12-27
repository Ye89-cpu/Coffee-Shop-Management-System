using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CoffeeShopTestDb.Models.Customer;

namespace CoffeeShopTestDb.ViewModels.Customer
{
    // =====================================
    // CUSTOMER CONTACT FORM
    // =====================================

    public class ContactFormViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(150, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [StringLength(30)]
        [RegularExpression(@"^[0-9+\-() ]{7,30}$", ErrorMessage = "Enter a valid phone number.")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Please enter a subject.")]
        [StringLength(200, MinimumLength = 3)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = "General Inquiry";

        [Required(ErrorMessage = "Please enter your message.")]
        [StringLength(3000, MinimumLength = 10)]
        public string Message { get; set; } = string.Empty;

        public static readonly string[] Categories =
        {
            "General Inquiry",
            "Order Inquiry",
            "Feedback",
            "Complaint",
            "Partnership",
            "Other"
        };
    }

    // =====================================
    // ADMIN MESSAGE DASHBOARD
    // =====================================

    public class ContactInboxViewModel
    {
        public int TotalMessages { get; set; }

        public int UnreadMessages { get; set; }

        public int ReadMessages { get; set; }

        public int ResolvedMessages { get; set; }

        public string? Search { get; set; }

        public string? Status { get; set; }

        public string? Category { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; } = 1;

        public List<ContactMessage> Messages { get; set; } = new();
    }
}