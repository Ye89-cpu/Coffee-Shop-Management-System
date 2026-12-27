namespace CoffeeShopTestDb.ViewModels.Blog
{
    public class BlogCardViewModel
    {
        public int BlogPostId { get; set; }

        public string Title { get; set; }
            = string.Empty;

        public string Summary { get; set; }
            = string.Empty;

        public string Category { get; set; }
            = string.Empty;

        public string AuthorName { get; set; }
            = string.Empty;

        public bool HasImage { get; set; }

        public bool IsPublished { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? PublishedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public int ReadingMinutes { get; set; }

        public string Status =>
            IsPublished ? "Published" : "Draft";
    }
}