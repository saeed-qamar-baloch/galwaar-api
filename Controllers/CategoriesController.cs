using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.Content;

namespace RekhtaBalochi.Controllers;

public class CategoriesController : BaseApiController
{
    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db) => _db = db;

    /// <summary>Get all active categories.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var categories = await _db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new
            {
                c.Id, c.Name, c.NameInBalochi, c.NameInUrdu,
                c.Slug, c.Description, c.Icon, c.Color, c.ContentCount
            })
            .ToListAsync();

        return OkResponse(categories);
    }

    /// <summary>Get a category by slug with its published content.</summary>
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(
        string slug,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = "publishedAt")
    {
        var category = await _db.Categories
            .FirstOrDefaultAsync(c => c.Slug == slug && c.IsActive);

        if (category == null) return NotFound(new { message = "Category not found." });

        var query = _db.Contents
            .Include(c => c.Poet)
            .Where(c => c.CategoryId == category.Id && c.IsActive && c.IsPublished);

        query = sortBy?.ToLower() switch
        {
            "views" => query.OrderByDescending(c => c.ViewCount),
            "likes" => query.OrderByDescending(c => c.LikeCount),
            "title" => query.OrderBy(c => c.Title),
            _ => query.OrderByDescending(c => c.PublishedAt)
        };

        var total = await query.CountAsync();
        var contents = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id, c.Title, c.TitleInBalochi, c.Slug,
                BodyPreview = c.Body.Length > 200 ? c.Body.Substring(0, 200) : c.Body,
                c.ContentType, c.FeaturedImage, c.ViewCount, c.LikeCount, c.PublishedAt,
                Poet = new { c.Poet.Id, c.Poet.Name, c.Poet.Slug, c.Poet.ProfilePicture }
            })
            .ToListAsync();

        return OkResponse(new
        {
            Category = new
            {
                category.Id, category.Name, category.NameInBalochi,
                category.Slug, category.Description, category.Icon, category.Color
            },
            Contents = new { data = contents, total, page, pageSize }
        });
    }
}
