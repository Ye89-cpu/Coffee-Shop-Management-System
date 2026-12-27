using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Customer
{
    // =====================================
    // CREATE REVIEW
    // =====================================

    public class CreateReviewViewModel
    {
        [Range(1, int.MaxValue)]
        public int OrderId { get; set; }

        [Range(1, 5,
            ErrorMessage = "Please select a star rating.")]
        public int Rating { get; set; }

        [Required]
        [StringLength(
            2000,
            MinimumLength = 10,
            ErrorMessage =
                "Review must contain 10 to 2000 characters.")]
        public string ReviewText { get; set; }
            = string.Empty;

        public bool ShowProfile { get; set; }
    }

    // =====================================
    // CUSTOMER ORDER FOR REVIEW
    // =====================================

    public class ReviewOrderViewModel
    {
        public int OrderId { get; set; }

        public DateTime OrderedAt { get; set; }

        public decimal TotalAmount { get; set; }

        public List<string> MenuNames { get; set; }
            = new();

        public bool HasReview { get; set; }

        public int? ReviewId { get; set; }

        public int Rating { get; set; }

        public string? ReviewText { get; set; }

        public string? Status { get; set; }

        public string? AdminReply { get; set; }

        public DateTime? ReviewedAt { get; set; }
    }

    // =====================================
    // REVIEW DISPLAY
    // =====================================

    public class ReviewCardViewModel
    {
        public int ReviewId { get; set; }

        public int OrderId { get; set; }

        public int CustomerUserId { get; set; }

        public string FullName { get; set; }
            = string.Empty;

        public int Rating { get; set; }

        public string ReviewText { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = string.Empty;

        public string? AdminReply { get; set; }

        public bool ShowProfile { get; set; }

        public bool HasPhoto { get; set; }

        public DateTime CreatedAt { get; set; }

        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }

    // =====================================
    // ADMIN DASHBOARD
    // =====================================

    public class ReviewDashboardViewModel
    {
        public int TotalReviews { get; set; }

        public int PendingReviews { get; set; }

        public int ApprovedReviews { get; set; }

        public int RejectedReviews { get; set; }

        public int HiddenReviews { get; set; }

        public double AverageRating { get; set; }

        public string? Search { get; set; }

        public string? Status { get; set; }

        public int? Rating { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; } = 1;

        public List<ReviewCardViewModel> Reviews
        { get; set; } = new();
    }

    // =====================================
    // ADMIN MODERATION
    // =====================================

    public class ReviewModerationViewModel
    {
        [Range(1, int.MaxValue)]
        public int ReviewId { get; set; }

        [Required]
        public string Status { get; set; }
            = string.Empty;

        [StringLength(2000)]
        public string? AdminReply { get; set; }

        [Required]
        public string Version { get; set; }
            = string.Empty;
    }
}