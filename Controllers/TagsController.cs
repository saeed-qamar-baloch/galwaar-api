using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Data;

namespace RekhtaBalochi.Controllers;

public class TagsController : BaseApiController
{
    private readonly ApplicationDbContext _db;

    public TagsController(ApplicationDbContext db) => _db = db;

    /// <summary>Get all active tags sorted by usage.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? top = null)
    {
        var query = _db.Tags
            .Where(t => t.IsActive)
            .OrderByDescending(t => t.UsageCount)
            .ThenBy(t => t.Name)
            .Select(t => new { t.Id, t.Name, t.NameInBalochi, t.Slug, t.UsageCount });

        var tags = top.HasValue
            ? await query.Take(top.Value).ToListAsync()
            : await query.ToListAsync();

        return OkResponse(tags);
    }

    /// <summary>Get published content by tag slug.</summary>
    [HttpGet("{slug}/contents")]
    public async Task<IActionResult> GetContents(
        string slug,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Slug == slug && t.IsActive);
        if (tag == null) return NotFound(new { message = "Tag not found." });

        var query = _db.ContentTags
            .Include(ct => ct.Content).ThenInclude(c => c.Poet)
            .Include(ct => ct.Content).ThenInclude(c => c.Category)
            .Where(ct => ct.TagId == tag.Id
                      && ct.Content.IsActive
                      && ct.Content.IsPublished)
            .OrderByDescending(ct => ct.Content.PublishedAt);

        var total = await query.CountAsync();
        var contents = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ct => new
            {
                ct.Content.Id, ct.Content.Title, ct.Content.TitleInBalochi, ct.Content.Slug,
                BodyPreview = ct.Content.Body.Length > 200 ? ct.Content.Body.Substring(0, 200) : ct.Content.Body,
                ct.Content.ContentType, ct.Content.FeaturedImage,
                ct.Content.ViewCount, ct.Content.LikeCount, ct.Content.PublishedAt,
                Poet = new { ct.Content.Poet.Id, ct.Content.Poet.Name, ct.Content.Poet.Slug }
            })
            .ToListAsync();

        return OkResponse(new
        {
            Tag = new { tag.Id, tag.Name, tag.NameInBalochi, tag.Slug, tag.UsageCount },
            Contents = new { data = contents, total, page, pageSize }
        });
    }
}
