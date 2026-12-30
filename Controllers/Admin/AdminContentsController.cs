using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.DTOs.Content;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Editor")]
[Route("api/admin/contents")]
public class AdminContentsController : BaseApiController
{
    private readonly IContentService _contentService;
    private readonly IAdminService _adminService;
    private readonly ApplicationDbContext _db;

    public AdminContentsController(IContentService contentService, IAdminService adminService, ApplicationDbContext db)
    {
        _contentService = contentService;
        _adminService = adminService;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetContents([FromQuery] AdminContentFilterParams filter)
    {
        // Admin sees ALL content (no published-only restriction)
        var query = _db.Contents
            .Include(c => c.Poet)
            .Include(c => c.Category)
            .Where(c => c.IsActive);

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.ToLower();
            query = query.Where(c => c.Title.ToLower().Contains(term) || c.Poet.Name.ToLower().Contains(term));
        }
        if (filter.ContentType.HasValue) query = query.Where(c => c.ContentType == filter.ContentType.Value);
        if (filter.PoetId.HasValue) query = query.Where(c => c.PoetId == filter.PoetId.Value);
        if (filter.IsPublished.HasValue) query = query.Where(c => c.IsPublished == filter.IsPublished.Value);
        if (filter.IsApproved.HasValue) query = query.Where(c => c.IsApproved == filter.IsApproved.Value);
        if (filter.IsFeatured.HasValue) query = query.Where(c => c.IsFeatured == filter.IsFeatured.Value);

        query = filter.SortBy?.ToLower() switch
        {
            "views" => filter.SortDescending ? query.OrderByDescending(c => c.ViewCount) : query.OrderBy(c => c.ViewCount),
            "title" => filter.SortDescending ? query.OrderByDescending(c => c.Title) : query.OrderBy(c => c.Title),
            "publishedat" => filter.SortDescending ? query.OrderByDescending(c => c.PublishedAt) : query.OrderBy(c => c.PublishedAt),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(c => new
            {
                c.Id, c.Title, c.TitleInBalochi, c.Slug, c.ContentType,
                c.IsPublished, c.IsApproved, c.IsFeatured, c.IsActive,
                c.ViewCount, c.LikeCount, c.CommentCount, c.PublishedAt, c.CreatedAt,
                Poet = new { c.Poet.Id, c.Poet.Name, c.Poet.Slug },
                Category = c.Category == null ? null : new { c.Category.Id, c.Category.Name, c.Category.Slug }
            })
            .ToListAsync();

        return OkResponse(new { data = items, total, pageNumber = filter.PageNumber, pageSize = filter.PageSize,
            totalPages = (int)Math.Ceiling((double)total / filter.PageSize) });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var content = await _db.Contents
            .Include(c => c.Poet)
            .Include(c => c.Category)
            .Include(c => c.ContentTags).ThenInclude(ct => ct.Tag)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (content == null) return NotFound(new { message = "Content not found." });

        return OkResponse(new
        {
            content.Id,
            content.Title,
            content.TitleInBalochi,
            content.Slug,
            content.Body,
            content.BodyTransliteration,
            content.BodyTranslation,
            content.ContentType,
            content.IsPublished,
            content.IsApproved,
            content.IsFeatured,
            content.IsActive,
            content.FeaturedImage,
            content.ViewCount,
            content.LikeCount,
            PoetId   = content.PoetId,
            PoetName = content.Poet?.Name,
            CategoryId   = content.CategoryId,
            CategoryName = content.Category?.Name,
            Tags = content.ContentTags.Select(ct => new { ct.Tag.Id, ct.Tag.Name, ct.Tag.Slug }),
        });
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var result = await _contentService.GetContentBySlugAsync(slug, ignorePublishedFilter: true);
        return OkResponse(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContentDto dto)
    {
        var result = await _contentService.CreateContentAsync(dto, CurrentUserId!);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Create, "Content",
            result.Id.ToString(), $"Created: {result.Title}",
            HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse(result, "Content created.");
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateContentDto dto)
    {
        var result = await _contentService.UpdateContentAsync(id, dto);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Update, "Content",
            id.ToString(), $"Updated: {result.Title}",
            HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse(result, "Content updated.");
    }

    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id)
    {
        await _contentService.PublishContentAsync(id);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Publish,
            "Content", id.ToString(), null, HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse<object?>(null, "Content published.");
    }

    [HttpPost("{id:int}/unpublish")]
    public async Task<IActionResult> Unpublish(int id)
    {
        await _contentService.UnpublishContentAsync(id);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Unpublish,
            "Content", id.ToString(), null, HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse<object?>(null, "Content unpublished.");
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        await _contentService.ApproveContentAsync(id);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Approve,
            "Content", id.ToString(), null, HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse<object?>(null, "Content approved.");
    }

    // ── Tag assignment ────────────────────────────────────────────────────────

    [HttpGet("{id:int}/tags")]
    public async Task<IActionResult> GetTags(int id)
    {
        var tags = await _db.ContentTags
            .Where(ct => ct.ContentId == id)
            .Select(ct => new { ct.Tag.Id, ct.Tag.Name, ct.Tag.NameInBalochi, ct.Tag.Slug })
            .ToListAsync();
        return OkResponse(tags);
    }

    [HttpPut("{id:int}/tags")]
    public async Task<IActionResult> SetTags(int id, [FromBody] int[] tagIds)
    {
        var content = await _db.Contents.FindAsync(id);
        if (content == null) return NotFound();

        // Remove existing assignments
        var existing = await _db.ContentTags.Where(ct => ct.ContentId == id).ToListAsync();
        _db.ContentTags.RemoveRange(existing);

        // Add new ones
        var newLinks = tagIds.Distinct().Select(tid => new RekhtaBalochi.Models.Entities.ContentTag
        {
            ContentId = id,
            TagId     = tid
        });
        _db.ContentTags.AddRange(newLinks);

        // Recalculate UsageCount for all affected tags
        var allAffectedTagIds = existing.Select(e => e.TagId)
            .Union(tagIds)
            .Distinct()
            .ToList();

        await _db.SaveChangesAsync();

        foreach (var tid in allAffectedTagIds)
        {
            var count = await _db.ContentTags.CountAsync(ct => ct.TagId == tid);
            var tag = await _db.Tags.FindAsync(tid);
            if (tag != null) { tag.UsageCount = count; }
        }
        await _db.SaveChangesAsync();

        return OkResponse<object?>(null, "Tags updated.");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _contentService.DeleteContentAsync(id);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Delete,
            "Content", id.ToString(), null, HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse<object?>(null, "Content deleted.");
    }
}
