namespace CoffeeShopTestDb.ViewModels.Blog
{
    public class CustomerBlogViewModel
    {
        public BlogCardViewModel? FeaturedPost
        { get; set; }

        public List<BlogCardViewModel> Posts
        { get; set; } = new();

        public string? Search { get; set; }

        public string? Category { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; } = 1;

        public int TotalPosts { get; set; }

        public string[] Categories =>
            BlogFormViewModel.Categories;
    }
}