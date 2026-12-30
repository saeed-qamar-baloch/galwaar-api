using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.Helpers;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("api/admin/categories")]
public class AdminCategoriesController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly IAdminService _adminService;

    public AdminCategoriesController(ApplicationDbContext db, IAdminService adminService)
    {
        _db = db;
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var categories = await _db.Categories.OrderBy(c => c.SortOrder).ToListAsync();
        return OkResponse(categories);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();
        return OkResponse(category);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCategoryDto dto)
    {
        var existingSlugs = await _db.Categories.Select(c => c.Slug).ToListAsync();
        var category = new Category
        {
            Name = dto.Name,
            NameInBalochi = dto.NameInBalochi,
            NameInUrdu = dto.NameInUrdu,
            Description = dto.Description,
            DescriptionInBalochi = dto.DescriptionInBalochi,
            Icon = dto.Icon,
            Color = dto.Color,
            IsActive = dto.IsActive,
            SortOrder = dto.SortOrder,
            Slug = SlugHelper.GenerateUniqueSlug(dto.Name, existingSlugs)
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Create, "Category",
            category.Id.ToString(), $"Created: {category.Name}");
        return OkResponse(category, "Category created.");
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryDto dto)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        if (!string.Equals(category.Name, dto.Name, StringComparison.OrdinalIgnoreCase))
        {
            var existingSlugs = await _db.Categories.Where(c => c.Id != id).Select(c => c.Slug).ToListAsync();
            category.Slug = SlugHelper.GenerateUniqueSlug(dto.Name, existingSlugs);
        }

        category.Name = dto.Name;
        category.NameInBalochi = dto.NameInBalochi;
        category.NameInUrdu = dto.NameInUrdu;
        category.Description = dto.Description;
        category.DescriptionInBalochi = dto.DescriptionInBalochi;
        category.Icon = dto.Icon;
        category.Color = dto.Color;
        category.IsActive = dto.IsActive;
        category.SortOrder = dto.SortOrder;

        await _db.SaveChangesAsync();
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Update, "Category",
            id.ToString(), $"Updated: {category.Name}");
        return OkResponse(category, "Category updated.");
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        category.IsActive = false;
        await _db.SaveChangesAsync();
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Delete, "Category", id.ToString(), null);
        return OkResponse<object?>(null, "Category deleted.");
    }
}
