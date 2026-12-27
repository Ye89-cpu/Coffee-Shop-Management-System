using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CoffeeShopTestDb.ViewModels.Blog
{
    public class BlogFormViewModel
    {
        public int BlogPostId { get; set; }

        [Required(ErrorMessage =
            "Please enter a blog title.")]
        [StringLength(200, MinimumLength = 5)]
        public string Title { get; set; }
            = string.Empty;

        [Required(ErrorMessage =
            "Please enter a short description.")]
        [StringLength(500, MinimumLength = 20)]
        public string Summary { get; set; }
            = string.Empty;

        [Required(ErrorMessage =
            "Please enter article content.")]
        [StringLength(50000, MinimumLength = 50)]
        public string Content { get; set; }
            = string.Empty;

        [Required(ErrorMessage =
            "Please select a category.")]
        [StringLength(100)]
        public string Category { get; set; }
            = string.Empty;

        public IFormFile? CoverImage { get; set; }

        public bool HasExistingImage { get; set; }

        public bool RemoveImage { get; set; }

        public bool IsPublished { get; set; }

        public static readonly string[] Categories =
        {
            "Coffee Knowledge",
            "Brewing Guide",
            "Bakery & Desserts",
            "Cafe Lifestyle",
            "Behind the Scenes",
            "News & Promotions"
        };
    }
}