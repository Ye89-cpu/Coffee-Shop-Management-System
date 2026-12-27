using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.ViewModels.Blog
{
    // =====================================
    // 1. CREATE AND EDIT BLOG
    // =====================================

    public class BlogEditor
    {
        public int BlogPostId { get; set; }

        [Required]
        [StringLength(200, MinimumLength = 5)]
        public string Title { get; set; }
            = string.Empty;

        [Required]
        [StringLength(500, MinimumLength = 20)]
        public string Summary { get; set; }
            = string.Empty;

        [Required]
        [StringLength(50000, MinimumLength = 50)]
        public string Content { get; set; }
            = string.Empty;

        [Required]
        [StringLength(100)]
        public string Category { get; set; }
            = string.Empty;

        public IFormFile? CoverImage { get; set; }

        public bool HasImage { get; set; }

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

    // =====================================
    // 2. BLOG CARD
    // =====================================

    public class PostCard
    {
        public int BlogPostId { get; set; }

        public string Title { get; set; }
            = string.Empty;

        public string Slug { get; set; }
            = string.Empty;

        public string Summary { get; set; }
            = string.Empty;

        public string Category { get; set; }
            = string.Empty;

        public string AuthorName { get; set; }
            = string.Empty;

        public bool HasImage { get; set; }

        public bool IsPublished { get; set; }

        public int ViewCount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? PublishedAt { get; set; }
    }

    // =====================================
    // 3. BLOG LIST AND DASHBOARD
    // =====================================

    public class PostList
    {
        public List<PostCard> Posts { get; set; }
            = new List<PostCard>();

        public int TotalPosts { get; set; }

        public int PublishedPosts { get; set; }

        public int DraftPosts { get; set; }

        public string? Search { get; set; }

        public string? Category { get; set; }

        public string? Status { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; } = 1;
    }

    // =====================================
    // 4. ARTICLE DETAILS
    // =====================================

    public class ArticlePage
    {
        public int BlogPostId { get; set; }

        public string Title { get; set; }
            = string.Empty;

        public string Summary { get; set; }
            = string.Empty;

        public string Content { get; set; }
            = string.Empty;

        public string Category { get; set; }
            = string.Empty;

        public string AuthorName { get; set; }
            = string.Empty;

        public bool HasImage { get; set; }

        public int ViewCount { get; set; }

        public DateTime? PublishedAt { get; set; }

        public List<PostCard> RelatedPosts { get; set; }
            = new List<PostCard>();

        public int ReadingMinutes =>
            Math.Max(
                1,
                (int)Math.Ceiling(
                    Content.Split(
                        (char[]?)null,
                        StringSplitOptions.RemoveEmptyEntries
                    ).Length / 200.0
                )
            );
    }
}