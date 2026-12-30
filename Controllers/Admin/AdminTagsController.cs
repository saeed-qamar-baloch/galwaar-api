using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.Helpers;
using RekhtaBalochi.Models.Entities;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Editor")]
[Route("api/admin/tags")]
public class AdminTagsController : BaseApiController
{
    private readonly ApplicationDbContext _db;

    public AdminTagsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search = null)
    {
        var query = _db.Tags.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t => t.Name.Contains(search));
        var tags = await query.OrderByDescending(t => t.UsageCount).ToListAsync();
        return OkResponse(tags);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTagDto dto)
    {
        var existingSlugs = await _db.Tags.Select(t => t.Slug).ToListAsync();
        var tag = new Tag
        {
            Name = dto.Name,
            NameInBalochi = dto.NameInBalochi,
            Slug = SlugHelper.GenerateUniqueSlug(dto.Name, existingSlugs)
        };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        return OkResponse(tag, "Tag created.");
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateTagDto dto)
    {
        var tag = await _db.Tags.FindAsync(id);
        if (tag == null) return NotFound();
        tag.Name = dto.Name;
        tag.NameInBalochi = dto.NameInBalochi;
        await _db.SaveChangesAsync();
        return OkResponse(tag, "Tag updated.");
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var tag = await _db.Tags.FindAsync(id);
        if (tag == null) return NotFound();
        tag.IsActive = false;
        await _db.SaveChangesAsync();
        return OkResponse<object?>(null, "Tag deleted.");
    }
}
