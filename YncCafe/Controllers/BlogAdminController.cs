using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Models.Customer;
using CoffeeShopTestDb.ViewModels.Blog;
using CoffeeShopTestDb.Services.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using System.Security.Claims;
using System.Text.RegularExpressions;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class BlogAdminController : Controller
    {
        private readonly CoffeeShopDbContext _context;

        private readonly ILogger<BlogAdminController> _logger;

        public BlogAdminController(
            CoffeeShopDbContext context,
            ILogger<BlogAdminController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // =====================================
        // 1. BLOG DASHBOARD
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            string? category,
            int page = 1)
        {
            const int pageSize = 10;

            var query = _context.BlogPosts
                .AsNoTracking();

            int total = await query.CountAsync();

            int published = await query
                .CountAsync(x => x.IsPublished);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.Title.Contains(search) ||
                    x.Summary.Contains(search));
            }

            if (status == "Published")
            {
                query = query.Where(x => x.IsPublished);
            }

            if (status == "Draft")
            {
                query = query.Where(x => !x.IsPublished);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(x =>
                    x.Category == category);
            }

            int filteredCount = await query.CountAsync();

            int totalPages = Math.Max(
                1,
                (int)Math.Ceiling(
                    filteredCount / (double)pageSize));

            page = Math.Clamp(page, 1, totalPages);

            var posts = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.BlogPostId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new PostCard
                {
                    BlogPostId = x.BlogPostId,
                    Title = x.Title,
                    Slug = x.Slug,
                    Category = x.Category,
                    Summary = x.Summary,
                    AuthorName = x.Author.FullName,
                    HasImage = x.CoverImage != null,
                    IsPublished = x.IsPublished,
                    ViewCount = x.ViewCount,
                    CreatedAt = x.CreatedAt,
                    PublishedAt = x.PublishedAt
                })
                .ToListAsync();

            return View(new PostList
            {
                Posts = posts,
                TotalPosts = total,
                PublishedPosts = published,
                DraftPosts = total - published,
                Search = search,
                Status = status,
                Category = category,
                CurrentPage = page,
                TotalPages = totalPages
            });
        }

        // =====================================
        // 2. CREATE BLOG
        // =====================================

        [HttpGet]
        public IActionResult Create()
        {
            return View("Edit", new BlogEditor());
        }

        // =====================================
        // 3. EDIT BLOG
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _context.BlogPosts
                .AsNoTracking()
                .Where(x => x.BlogPostId == id)
                .Select(x => new BlogEditor
                {
                    BlogPostId = x.BlogPostId,
                    Title = x.Title,
                    Category = x.Category,
                    Summary = x.Summary,
                    Content = x.Content,
                    HasImage = x.CoverImage != null,
                    IsPublished = x.IsPublished
                })
                .FirstOrDefaultAsync();

            if (model == null)
                return NotFound();

            return View(model);
        }

        // =====================================
        // 4. SAVE BLOG
        // =====================================

        [HttpPost]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> Save(
            BlogEditor model,
            string command)
        {
            var authorId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(authorId, out int userId))
                return Unauthorized();

            bool adminExists = await _context.Users
                .AnyAsync(x =>
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Role.IsActive &&
                    x.Role.RoleName == "Admin");

            if (!adminExists)
                return Forbid();

            if (command != "Draft" &&
                command != "Publish")
            {
                return BadRequest("Invalid action.");
            }

            var isNew = model.BlogPostId == 0;

            BlogPost post;

            if (isNew)
            {
                post = new BlogPost
                {
                    AuthorUserId = userId,
                    CreatedAt = DateTime.Now,
                    ViewCount = 0
                };
            }
            else
            {
                var existing = await _context.BlogPosts
                    .FirstOrDefaultAsync(x =>
                        x.BlogPostId == model.BlogPostId);

                if (existing == null)
                    return NotFound();

                post = existing;
            }

            model.HasImage = post.CoverImage != null;

            if (!BlogEditor.Categories.Contains(
                model.Category))
            {
                ModelState.AddModelError(
                    nameof(model.Category),
                    "Please select a valid category.");
            }

            if (model.RemoveImage &&
                model.CoverImage != null)
            {
                ModelState.AddModelError(
                    "",
                    "Choose either remove image or upload a new image.");
            }

            if (!ModelState.IsValid)
            {
                return View("Edit", model);
            }

            // Cover image

            if (model.RemoveImage)
            {
                post.CoverImage = null;
            }
            else if (model.CoverImage != null)
            {
                try
                {
                    var image = await MenuImage.ConvertAsync(
                        model.CoverImage,
                        HttpContext.RequestAborted);

                    if (image.Length > 5 * 1024 * 1024)
                        throw new InvalidDataException();

                    post.CoverImage = image;
                }
                catch (InvalidDataException)
                {
                    ModelState.AddModelError(
                        "",
                        "Upload a valid JPG or PNG image up to 5 MB.");

                    return View("Edit", model);
                }
            }

            post.Title = model.Title.Trim();
            post.Category = model.Category;
            post.Summary = model.Summary.Trim();
            post.Content = model.Content.Trim();

            if (post.Title.Length < 5 ||
                post.Summary.Length < 20 ||
                post.Content.Length < 50)
            {
                ModelState.AddModelError(
                    "",
                    "Please enter sufficient article content.");

                return View("Edit", model);
            }

            if (isNew)
            {
                post.Slug = CreateSlug(post.Title);
            }

            post.UpdatedAt = DateTime.Now;

            bool publish = command == "Publish";

            if (publish && !post.IsPublished)
            {
                post.PublishedAt = DateTime.Now;
            }

            if (!publish)
            {
                post.PublishedAt = null;
            }

            post.IsPublished = publish;

            if (isNew)
            {
                _context.BlogPosts.Add(post);
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Blog save failed.");

                ModelState.AddModelError(
                    "",
                    "Unable to save the article. Please try again.");

                return View("Edit", model);
            }

            TempData["BlogSuccess"] = publish
                ? "Article published successfully."
                : "Article saved as draft.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 5. PUBLISH / UNPUBLISH
        // =====================================

        [HttpPost]
        public async Task<IActionResult> SetPublished(
            int id,
            bool publish)
        {
            var post = await _context.BlogPosts
                .FirstOrDefaultAsync(x =>
                    x.BlogPostId == id);

            if (post == null)
                return NotFound();

            if (post.IsPublished != publish)
            {
                post.IsPublished = publish;

                post.PublishedAt = publish
                    ? DateTime.Now
                    : null;

                post.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();
            }

            TempData["BlogSuccess"] = publish
                ? "Article published successfully."
                : "Article moved to drafts.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 6. DELETE DRAFT
        // =====================================

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            int deleted = await _context.BlogPosts
                .Where(x =>
                    x.BlogPostId == id &&
                    !x.IsPublished)
                .ExecuteDeleteAsync();

            if (deleted == 0)
            {
                TempData["BlogError"] =
                    "Only existing draft articles can be deleted.";
            }
            else
            {
                TempData["BlogSuccess"] =
                    "Draft deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 7. ADMIN COVER IMAGE
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Cover(int id)
        {
            var image = await _context.BlogPosts
                .AsNoTracking()
                .Where(x => x.BlogPostId == id)
                .Select(x => x.CoverImage)
                .FirstOrDefaultAsync();

            if (image == null || image.Length == 0)
                return NotFound();

            return File(image, "image/jpeg");
        }

        // =====================================
        // 8. UNIQUE SLUG
        // =====================================

        private static string CreateSlug(string title)
        {
            string slug = Regex.Replace(
                title.ToLowerInvariant(),
                @"[^a-z0-9]+",
                "-"
            ).Trim('-');

            if (string.IsNullOrWhiteSpace(slug))
                slug = "ync-cafe-story";

            if (slug.Length > 155)
                slug = slug[..155].TrimEnd('-');

            return $"{slug}-{Guid.NewGuid():N}";
        }
    }
}